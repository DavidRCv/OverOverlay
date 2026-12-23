using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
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
        profiles = library.ReadProfiles();
        options = library.ReadOptions();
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
        draft.PropertyChanged += (_, _) => UpdateState();
        writeTimer.Tick += (_, _) => FlushProfiles();
        holdTimer.Tick += (_, _) =>
        {
            if (binding?.IsDown != true) SetVisible(false);
        };
        var area = SystemParameters.WorkArea;
        Width = Math.Min(Width, area.Width);
        Height = Math.Min(Height, area.Height);
        Left = area.Left + Math.Max(0, (area.Width / 2 - Width) / 2);
        Top = area.Top + Math.Max(0, (area.Height - Height) / 2);
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(() => { SizePreview(); RenderResult(); });
        Loaded += (_, _) => { SizePreview(); RenderResult(); };

        menu.Items.Add("&Open OverOverlay", null, (_, _) => Restore());
        TrayToggle.Click += (_, _) => SetVisible(!Showing);
        menu.Items.Add(TrayToggle);
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("E&xit", null, (_, _) => ExitApplication());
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
            if (WindowState == WindowState.Minimized && options.MinimizeToTray) Hide();
        };
        Configure();
        requested = options.Toggle;
        ReloadDisplays(options.Monitor, true);
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
        SystemParameters.StaticPropertyChanged += AccentChanged;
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
                problem = L($"Skipped {library.Unreadable.Count} unreadable PNG(s).",
                    $"Se omitieron {library.Unreadable.Count} archivos PNG ilegibles.");
        }
        catch (Exception e) when (Library.FileError(e)) { problem = e.Message; }
        SyncLibrary();
        Navigate(draft.Saved == null ? Editor : Home);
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
        Appearance.Apply(this, options, menu);
        binding = new ToggleBinding((HwndSource)PresentationSource.FromVisual(this), Hotkey);
        if (!binding.Change(requested)) problem = L("Shortcut unavailable. Choose another combination.", "Atajo no disponible. Elige otra combinación.");
        foreach (var item in library.Items)
        {
            if (profiles.TryGetValue(item.Name, out var saved) && saved.Switch != null &&
                !DesignBinding(item.Name).Change(saved.Switch))
                problem = L("Shortcut unavailable for ", "Atajo no disponible para ") + item.Name;
        }
        RefreshControls();
    }

    private void AccentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (options.WindowsAccent && e.PropertyName == nameof(SystemParameters.WindowGlassColor))
            Dispatcher.InvokeAsync(() => Appearance.Apply(this, options, menu));
    }

    private void DisplayChanged(object? sender, EventArgs e) =>
        Dispatcher.InvokeAsync(() => ReloadDisplays(target?.Id));

    internal void ReloadDisplays(string? saved, bool startup = false)
    {
        var choices = monitors();
        if (options.Spanish)
        {
            choices = choices.Select(display => display with
            {
                Label = display.Label.Replace("Primary", "Principal").Replace("Display", "Pantalla")
            }).ToArray();
        }
        if (startup && saved == null && choices.Length > 0) saved = choices[0].Id;
        changingDisplays = true;
        Displays.ItemsSource = choices;
        target = MonitorTarget.Resolve(choices, saved);
        Displays.SelectedItem = target;
        changingDisplays = false;
        if (target == null)
        {
            SetVisible(false);
            problem = L("Display unavailable. Select a monitor and show the crosshair again.", "Pantalla no disponible. Selecciona un monitor y vuelve a mostrar la mira.");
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
        options = options with { Monitor = target?.Id ?? "", Toggle = requested };
        try { library.WriteOptions(options); }
        catch (Exception e) when (Library.FileError(e)) { problem = L("Could not save preferences. ", "No se guardaron las preferencias. ") + e.Message; }
        RefreshControls();
    }

    private void BindClick(object sender, RoutedEventArgs e)
    {
        switchingKey = sender == SwitchKey;
        ((Button)sender).Focus();
        listening = true;
        problem = L("Press a key or combination. Backspace clears. Esc cancels.", "Pulsa una tecla o combinación. Retroceso elimina. Esc cancela.");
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
            var designKey = switchingKey && draft.Saved != null;
            var active = designKey ? DesignBinding(draft.Saved!.Name) : binding;
            if (active.Change(next))
            {
                if (designKey)
                {
                    ChangeProfile(current with { Switch = next });
                    FlushProfiles();
                }
                else
                {
                    if (holdTimer.IsEnabled) SetVisible(false);
                    requested = next;
                    SaveOptions();
                }
                if (next is { Modifiers: ModifierKeys.None, Key: >= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 })
                    problem = L("That key now controls the overlay instead of typing in other apps.", "Esa tecla ahora controla la mira en lugar de escribir en otras aplicaciones.");
            }
            else problem = L("Shortcut invalid or already taken. Try another combination.", "Atajo no válido u ocupado. Prueba otra combinación.");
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
        Designs.ItemsSource = library.Items.OrderByDescending(item =>
            profiles.TryGetValue(item.Name, out var adjustment) && adjustment.Favorite).ToList();
        Designs.Items.Refresh();
        Designs.SelectedItem = draft.Saved;
        if (draft.Saved != null) Designs.ScrollIntoView(draft.Saved);
        selecting = false;
        Count.Text = library.Items.Count.ToString();
        SizePreview();
        LoadProfile();
        RefreshControls();
    }

    private void Remember(Design item)
    {
        try { library.Remember(item); }
        catch (Exception e) when (Library.FileError(e))
        {
            problem = L("Could not remember the selection. ", "No se guardó la selección. ") + e.Message;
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
                Navigate(Home);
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
        Navigate(Editor);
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
            Navigate(Home);
        }
        if (skipped > 0) problem = L($"Skipped {skipped}. ", $"Se omitieron {skipped}. ") + reason;
        SyncLibrary();
    }

    private void PresetChanged(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is RadioButton { Tag: Color color }) SetInk(color);
    }

    private void EditInk(object sender, RoutedEventArgs e)
    {
        var picker = new ColorEditor(ink, options) { Owner = this };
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
    private void SaveShowClick(object sender, RoutedEventArgs e)
    {
        if (Save(true)) Navigate(Home);
    }

    private bool Save(bool show)
    {
        if (!draft.HasInk || string.IsNullOrWhiteSpace(draft.Name))
        {
            problem = draft.HasInk ? L("Enter a name to save this design.", "Escribe un nombre para guardar.") :
                L("Draw at least one pixel before saving.", "Dibuja al menos un píxel antes de guardar.");
            if (draft.HasInk) DesignName.Focus();
            RefreshControls();
            return false;
        }
        try
        {
            var item = draft.Save(library);
            LoadProfile();
            SetVisible(show || Showing);
            if (problem != null) problem = L("Saved. ", "Guardado. ") + problem;
            Remember(item);
            SyncLibrary();
            return true;
        }
        catch (Exception e) when (Library.FileError(e))
        {
            problem = L("Save failed. ", "No se pudo guardar. ") + e.Message;
            RefreshControls();
            return false;
        }
    }

    private bool ResolveDraft()
    {
        if (!draft.Dirty) return true;
        if (!IsVisible) Restore();
        return MessageBox.Show(this, L("Save changes before continuing?\nChoose No to discard your edits.",
            "¿Guardar los cambios antes de continuar?\nElige No para descartarlos."),
            L("Unsaved changes", "Cambios sin guardar"), MessageBoxButton.YesNoCancel, MessageBoxImage.Question,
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
        if (!visible) holdTimer.Stop();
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
                overlay.Present(current.Render(draft.Saved.Image), target, current);
            }
            else overlay?.Hide();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            overlay?.Hide();
            problem = L("Unable to show the crosshair. ", "No se pudo mostrar la mira. ") + e.Message;
        }
        RefreshControls();
    }

    private void RefreshControls()
    {
        var prompt = L("Press keys…", "Pulsa teclas…");
        var none = L("Set shortcut", "Asignar atajo");
        BindKey.Content = listening && !switchingKey ? prompt : binding?.Current?.ToString() ?? none;
        HotkeyHint.Text = binding?.Current?.ToString() ?? "";
        SwitchKey.Content = listening && switchingKey ? prompt : current.Switch?.ToString() ?? none;
        SaveShow.IsEnabled = target != null;
        Status.Text = timer.IsEnabled ? L($"Showing in {remaining} s", $"Visible en {remaining} s") :
            Showing ? L("Overlay visible", "Mira visible") : L("Overlay hidden", "Mira oculta");
        Dot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, Showing ? "Accent" : "Muted");
        Toggle.Content = Showing ? L("_Hide crosshair", "_Ocultar mira") : L("_Show crosshair", "_Mostrar mira");
        Toggle.IsEnabled = Delay.IsEnabled = TrayToggle.Enabled = draft.Saved != null && target != null;
        Delay.Content = timer.IsEnabled ? L("_Cancel", "_Cancelar") : L("Show in _10 s", "Mostrar en _10 s");
        Hint.Text = problem ?? "";
        Hint.Visibility = problem == null ? Visibility.Collapsed : Visibility.Visible;
        SavedName.Text = draft.Saved?.Name ?? L("No saved design", "Sin diseño");
        TrayToggle.Text = Showing ? L("&Hide crosshair", "&Ocultar mira") : L("&Show crosshair", "&Mostrar mira");
        TrayToggle.ShortcutKeyDisplayString = binding?.Current?.ToString() ?? "";
        tray.Text = $"OverOverlay — {Status.Text}";
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!quitting && options.CloseToTray)
        {
            e.Cancel = true;
            Hide();
        }
        else if (!ResolveDraft()) e.Cancel = true;
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        SystemEvents.DisplaySettingsChanged -= DisplayChanged;
        SystemParameters.StaticPropertyChanged -= AccentChanged;
        FlushProfiles();
        holdTimer.Stop();
        foreach (var shortcut in switches.Values) shortcut.Dispose();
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
