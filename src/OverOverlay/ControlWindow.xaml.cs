using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace OverOverlay;

public partial class ControlWindow : Window
{
    private readonly Forms.ContextMenuStrip menu = new();
    private readonly Forms.NotifyIcon tray = new();
    internal readonly Forms.ToolStripMenuItem TrayToggle = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly Library library;
    private readonly Drawing draft = new();
    private OverlayWindow? overlay;
    private readonly Func<MonitorTarget[]> monitors;
    private MonitorTarget? target;
    private Shortcut? requested;
    private ToggleBinding? binding;
    private bool selecting, changingDisplays, listening;
    private Color ink;
    private int remaining;
    private string? problem;
    internal bool Showing => overlay?.IsVisible == true;

    public ControlWindow() : this(new Library(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OverOverlay", "Designs")), true) { }

    internal ControlWindow(Library library, bool starters = false, Func<MonitorTarget[]>? screens = null)
    {
        this.library = library;
        monitors = screens ?? MonitorTarget.Available;
        InitializeComponent();
        foreach (var (name, hex) in Ink.Presets)
        {
            Ink.Parse(hex, out var color);
            var option = new RadioButton
            {
                Style = (Style)FindResource("Ink"), Background = new SolidColorBrush(color),
                Tag = color, ToolTip = $"{name}   #{hex}", GroupName = "Presets"
            };
            AutomationProperties.SetName(option, name);
            Palette.Children.Add(option);
        }
        ((RadioButton)Palette.Children[0]).IsChecked = true;
        DataContext = draft;
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = area.Left + Math.Max(0, (area.Width / 2 - Width) / 2);
        Top = area.Top + Math.Max(0, (area.Height - Height) / 2);
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(SizePreview);
        Loaded += (_, _) => SizePreview();

        menu.Items.Add("&Open editor", null, (_, _) => Restore());
        TrayToggle.Click += (_, _) => SetVisible(!Showing);
        menu.Items.Add(TrayToggle);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("E&xit", null, (_, _) => Close());
        System.Windows.Forms.Integration.WindowsFormsHost.EnableWindowsFormsInterop();
        tray.ContextMenuStrip = menu;
        PreviewKeyDown += (_, e) =>
        {
            if (listening)
            {
                e.Handled = true;
                CaptureShortcut(e.Key == Key.System ? e.SystemKey : e.Key, e.KeyboardDevice.Modifiers);
                return;
            }
            if (e.Key != Key.M || e.KeyboardDevice.Modifiers != ModifierKeys.Control) return;
            e.Handled = true;
            var point = PointToScreen(new Point(22, ActualHeight - 65));
            menu.Show((int)point.X, (int)point.Y);
            menu.Items[0].Select();
        };
        using (var stream = Application.GetResourceStream(
            new Uri("/OverOverlay;component/Assets/OverOverlay.ico", UriKind.Relative)).Stream)
        {
            using var icon = new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
            tray.Icon = (System.Drawing.Icon)icon.Clone();
        }
        tray.DoubleClick += (_, _) => Restore();
        timer.Tick += (_, _) =>
        {
            if (--remaining == 0) SetVisible(true);
            else RefreshControls();
        };
        StateChanged += (_, _) =>
        {
            if (WindowState == WindowState.Minimized) Hide();
        };
        var options = library.ReadOptions();
        requested = options.Toggle;
        ReloadDisplays(options.Monitor, true);
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        try
        {
            var initial = library.Load();
            if (starters && initial == null && library.Unreadable.Count == 0)
            {
                using var starter = Application.GetResourceStream(
                    new Uri("/OverOverlay;component/Assets/Kestrel.png", UriKind.Relative)).Stream;
                initial = library.Seed(starter);
                Remember(initial);
            }
            draft.Reset(initial);
            if (library.Unreadable.Count > 0)
                problem = $"Skipped {library.Unreadable.Count} unreadable PNG(s), including {library.Unreadable[0]}.";
        }
        catch (Exception e) when (Library.FileError(e)) { problem = e.Message; }
        SyncLibrary();
        tray.Visible = true;
    }

    internal void Restore()
    {
        if (!IsVisible) Show();
        WindowState = WindowState.Normal;
        if (ShowActivated) Activate();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        binding = new ToggleBinding((HwndSource)PresentationSource.FromVisual(this), () =>
        {
            if (listening) CaptureShortcut(Key.Escape, ModifierKeys.None);
            else if (Toggle.IsEnabled) SetVisible(!Showing);
        });
        if (!binding.Change(requested)) problem = "Shortcut unavailable. Choose another combination.";
        RefreshControls();
    }

    private void DisplayChanged(object? sender, EventArgs e) =>
        Dispatcher.InvokeAsync(() => ReloadDisplays(target?.Id));

    internal void ReloadDisplays(string? saved, bool startup = false)
    {
        var choices = monitors();
        if (startup && saved == null && choices.Length > 0) saved = choices[0].Id;
        changingDisplays = true;
        Displays.ItemsSource = choices;
        target = MonitorTarget.Resolve(choices, saved);
        Displays.SelectedItem = target;
        changingDisplays = false;
        if (target == null)
        {
            SetVisible(false);
            problem = "Display unavailable. Select a monitor and show the crosshair again.";
            RefreshControls();
        }
        else if (Showing) SetVisible(true);
        else RefreshControls();
    }

    private void ChooseMonitor(object sender, SelectionChangedEventArgs e)
    {
        if (changingDisplays) return;
        var chosen = (Displays.SelectedItem as MonitorTarget)?.Id;
        problem = null;
        ReloadDisplays(chosen);
        if (target != null)
        {
            SaveOptions();
        }
    }

    private void SaveOptions()
    {
        try { library.WriteOptions(new(target?.Id ?? "", requested)); }
        catch (Exception e) when (Library.FileError(e)) { problem = "Could not save preferences. " + e.Message; }
        RefreshControls();
    }

    private void BindClick(object sender, RoutedEventArgs e)
    {
        BindKey.Focus();
        listening = true;
        problem = "Press a key or combination. F3 is the default. Backspace clears. Esc cancels.";
        RefreshControls();
    }

    private void StopBinding(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (listening) CaptureShortcut(Key.Escape, ModifierKeys.None);
    }

    internal void CaptureShortcut(Key key, ModifierKeys modifiers)
    {
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift) return;
        listening = false;
        problem = null;
        if (key != Key.Escape && binding != null)
        {
            var next = key is Key.Back or Key.Delete ? null : new Shortcut(modifiers, key);
            if (binding.Change(next))
            {
                requested = next;
                if (next is { Modifiers: ModifierKeys.None, Key: >= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 })
                    problem = "That key now toggles the overlay instead of typing in other apps.";
                SaveOptions();
            }
            else problem = "Shortcut invalid or already taken. Try another combination.";
        }
        RefreshControls();
    }

    private void SizePreview()
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        Preview.Width = draft.Size / dpi.DpiScaleX;
        Preview.Height = draft.Size / dpi.DpiScaleY;
    }

    private void SyncLibrary()
    {
        selecting = true;
        Designs.ItemsSource = library.Items;
        Designs.Items.Refresh();
        Designs.SelectedItem = draft.Saved;
        if (draft.Saved != null) Designs.ScrollIntoView(draft.Saved);
        selecting = false;
        Count.Text = library.Items.Count.ToString();
        SizePreview();
        RefreshControls();
    }

    private void Remember(Design item)
    {
        try { library.Remember(item); }
        catch (Exception e) when (Library.FileError(e))
        {
            problem = "Could not remember the selection. " + e.Message;
        }
    }

    private void SelectDesign(object sender, SelectionChangedEventArgs e)
    {
        if (selecting || Designs.SelectedItem is not Design selected) return;
        if (ResolveDraft())
        {
            try
            {
                var opened = library.Open(selected);
                SetVisible(false);
                library.Items[library.Items.IndexOf(selected)] = opened;
                draft.Reset(opened);
                Remember(opened);
            }
            catch (Exception error) when (Library.FileError(error)) { problem = error.Message; }
        }
        SyncLibrary();
    }

    private void NewClick(object sender, ExecutedRoutedEventArgs e)
    {
        if (!ResolveDraft()) return;
        SetVisible(false);
        draft.Reset(null);
        SyncLibrary();
        DesignName.Focus();
    }

    private void ImportClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "PNG designs|*.png", Multiselect = true };
        if (dialog.ShowDialog(this) != true || !ResolveDraft()) return;
        Import(dialog.FileNames);
    }

    internal void Import(string[] files)
    {
        Design? first = null;
        int skipped = 0;
        string? reason = null;
        foreach (string file in files)
        {
            try
            {
                var item = library.Import(file);
                first ??= item;
            }
            catch (Exception e) when (Library.FileError(e)) { skipped++; reason ??= e.Message; }
        }
        if (first != null)
        {
            SetVisible(false);
            draft.Reset(first);
            Remember(first);
        }
        if (skipped > 0) problem = $"Skipped {skipped}. {reason}";
        SyncLibrary();
    }

    private void PresetChanged(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RadioButton { Tag: Color color }) SetInk(color);
    }

    private void EditInk(object sender, RoutedEventArgs e)
    {
        var picker = new ColorEditor(ink) { Owner = this };
        if (picker.ShowDialog() != true) return;
        foreach (RadioButton preset in Palette.Children)
            preset.IsChecked = (Color)preset.Tag == picker.Choice;
        SetInk(picker.Choice);
    }

    private void SetInk(Color color)
    {
        ink = color;
        Pencil.IsChecked = true;
        CurrentInk.Background = new SolidColorBrush(color);
        ColorValue.Text = Ink.Hex(color);
        UpdateTool();
    }

    private void ToolChanged(object sender, RoutedEventArgs e) => UpdateTool();

    private void UpdateTool()
    {
        if (Board == null) return;
        Board.Ink = Erase.IsChecked == true ? 0 : Ink.Pixel(ink, Alpha.Value);
        Percent.Text = $"{Alpha.Value:0}%";
    }

    private void LightClick(object sender, RoutedEventArgs e) =>
        Backdrop.Background = ((CheckBox)sender).IsChecked == true ? Brushes.WhiteSmoke :
            new SolidColorBrush(Color.FromRgb(38, 51, 68));

    private void UndoClick(object sender, ExecutedRoutedEventArgs e) => draft.Undo();
    private void CanUndo(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = draft.CanUndo;
    private void SaveClick(object sender, ExecutedRoutedEventArgs e) => Save(false);
    private void SaveShowClick(object sender, RoutedEventArgs e) => Save(true);

    private bool Save(bool show)
    {
        if (!draft.HasInk || string.IsNullOrWhiteSpace(draft.Name))
        {
            problem = draft.HasInk ? "Enter a name to save this design." : "Draw at least one pixel before saving.";
            if (draft.HasInk) DesignName.Focus();
            RefreshControls();
            return false;
        }
        try
        {
            var item = draft.Save(library);
            SetVisible(show || Showing);
            if (problem != null) problem = "Saved. " + problem;
            Remember(item);
            SyncLibrary();
            return true;
        }
        catch (Exception e) when (Library.FileError(e))
        {
            problem = "Save failed. " + e.Message;
            RefreshControls();
            return false;
        }
    }

    private bool ResolveDraft()
    {
        if (!draft.Dirty) return true;
        if (!IsVisible) Restore();
        return MessageBox.Show(this, "Save changes before continuing?\nChoose No to discard your edits.",
            "Unsaved changes", MessageBoxButton.YesNoCancel, MessageBoxImage.Question,
            MessageBoxResult.Cancel) switch
        {
            MessageBoxResult.Yes => Save(false),
            MessageBoxResult.No => true,
            _ => false
        };
    }

    private void ToggleClick(object sender, RoutedEventArgs e) => SetVisible(!Showing);

    private void DelayClick(object sender, RoutedEventArgs e)
    {
        bool cancel = timer.IsEnabled;
        SetVisible(false);
        if (cancel) return;
        remaining = 10;
        timer.Start();
        RefreshControls();
    }

    private void SetVisible(bool visible)
    {
        timer.Stop();
        problem = null;
        try
        {
            if (visible && draft.Saved != null)
            {
                target = MonitorTarget.Resolve(monitors(), target?.Id);
                if (target == null)
                {
                    ReloadDisplays(null);
                    return;
                }
                overlay ??= new OverlayWindow();
                overlay.Present(draft.Saved.Image, target);
            }
            else overlay?.Hide();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            overlay?.Hide();
            problem = "Unable to show the crosshair. " + e.Message;
        }
        RefreshControls();
    }

    private void RefreshControls()
    {
        BindKey.Content = listening ? "Press keys…" : binding?.Current?.ToString() ?? "Set shortcut";
        SaveShow.IsEnabled = target != null;
        Status.Text = timer.IsEnabled ? $"Showing in {remaining} s" : Showing ? "Overlay visible" : "Overlay hidden";
        Toggle.Content = Showing ? "_Hide crosshair" : "_Show saved";
        Toggle.IsEnabled = Delay.IsEnabled = TrayToggle.Enabled = draft.Saved != null && target != null;
        Delay.Content = timer.IsEnabled ? "_Cancel" : "Show in _10 s";
        Hint.Text = problem ?? (timer.IsEnabled ? "Switch to another window to check typing and focus."
            : "Drag to draw   ·   Right-click to erase   ·   Ctrl+M for tray menu   ·   Minimize to tray");
        Hint.Foreground = problem == null ? (Brush)FindResource("Muted") : Brushes.Orange;
        SavedName.Text = draft.Saved?.Name ?? "No saved design";
        TrayToggle.Text = Showing ? "&Hide crosshair" : "&Show saved";
        TrayToggle.ShortcutKeyDisplayString = binding?.Current?.ToString() ?? "";
        tray.Text = $"OverOverlay — {Status.Text}";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!ResolveDraft()) e.Cancel = true;
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        binding?.Dispose();
        timer.Stop();
        tray.Visible = false;
        tray.Icon?.Dispose();
        tray.Dispose();
        menu.Dispose();
        overlay?.Close();
        base.OnClosed(e);
    }
}
