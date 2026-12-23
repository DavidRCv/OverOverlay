using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace OverOverlay;

public partial class ControlWindow
{
    private Preferences options = Preferences.Default;
    private readonly Dictionary<string, Adjustments> profiles;
    private readonly Dictionary<string, ToggleBinding> switches = new(StringComparer.OrdinalIgnoreCase);
    private readonly DispatcherTimer holdTimer = new() { Interval = TimeSpan.FromMilliseconds(28) };
    private readonly DispatcherTimer writeTimer = new() { Interval = TimeSpan.FromMilliseconds(320) };
    private Adjustments current = new();
    private bool initializing = true, syncing, switchingKey, quitting, zoomed;
    private int background;
    private FrameworkElement? settingsOrigin;
    private string L(string english, string spanish) => options.Spanish ? spanish : english;

    private void Configure()
    {
        initializing = true;
        Words.Set(this, options.Spanish);
        Appearance.Apply(this, options, menu);
        LanguageChoice.ItemsSource = new[] { "English", "Español" };
        LanguageChoice.SelectedIndex = options.Spanish ? 1 : 0;
        ThemeChoice.ItemsSource = new[] { L("Dark", "Oscuro"), L("Light", "Claro") };
        ThemeChoice.SelectedIndex = options.Light ? 1 : 0;
        Behavior.ItemsSource = new[] { L("On press", "Al pulsar"), L("Hold", "Mantener pulsado") };
        Behavior.SelectedIndex = options.Hold ? 1 : 0;
        SystemAccent.IsChecked = options.WindowsAccent;
        MinimizeTray.IsChecked = options.MinimizeToTray;
        CloseTray.IsChecked = options.CloseToTray;
        Mask.ItemsSource = options.Spanish
            ? new[] { "Original", "Sólido", "Horizontal", "Vertical", "Diagonal", "Radial" }
            : new[] { "Original", "Solid", "Horizontal", "Vertical", "Diagonal", "Radial" };
        Mask.SelectedIndex = (int)current.Mask;
        menu.Items[0].Text = L("&Open OverOverlay", "&Abrir OverOverlay");
        menu.Items[3].Text = L("E&xit", "&Salir");
        SceneBackground();
        UpdateState();
        initializing = false;
    }

    private void OptionChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        bool languageChanged = options.Spanish != (LanguageChoice.SelectedIndex == 1);
        bool hold = Behavior.SelectedIndex == 1;
        if (options.Hold != hold) SetVisible(false);
        options = options with
        {
            Light = ThemeChoice.SelectedIndex == 1, Spanish = LanguageChoice.SelectedIndex == 1,
            WindowsAccent = SystemAccent.IsChecked == true, MinimizeToTray = MinimizeTray.IsChecked == true,
            CloseToTray = CloseTray.IsChecked == true, Hold = hold
        };
        Configure();
        if (languageChanged)
        {
            ReloadDisplays(target?.Id);
            if (settingsOrigin == Information) DescribeDesign();
        }
        SaveOptions();
    }

    private void UpdateState()
    {
        EditState.Text = draft.Dirty ? L("Unsaved changes", "Cambios sin guardar") :
            draft.Saved == null ? L("New drawing", "Nuevo dibujo") : L("Saved", "Guardado");
    }

    internal void Navigate(FrameworkElement page)
    {
        foreach (var panel in new[] { Home, Editor, Information, Settings })
            panel.Visibility = panel == page ? Visibility.Visible : Visibility.Collapsed;
        RefreshControls();
    }

    private void OpenEditor(object sender, RoutedEventArgs e)
    {
        Navigate(Editor);
        Board.Focus();
    }

    private void BackClick(object sender, RoutedEventArgs e)
    {
        if (Settings.Visibility == Visibility.Visible && settingsOrigin != null)
        {
            Navigate(settingsOrigin);
            settingsOrigin = null;
            return;
        }
        if (Editor.Visibility == Visibility.Visible && draft.Dirty)
        {
            if (!ResolveDraft()) return;
            draft.Reset(draft.Saved);
            SyncLibrary();
        }
        if (draft.Saved == null && library.Items.Count > 0)
        {
            Designs.SelectedItem = library.Items[0];
            if (draft.Saved == null) return;
        }
        Navigate(draft.Saved == null ? Editor : Home);
    }

    private void SettingsClick(object sender, RoutedEventArgs e)
    {
        if (Settings.Visibility == Visibility.Visible) { BackClick(sender, e); return; }
        settingsOrigin = Editor.IsVisible ? Editor : Information.IsVisible ? Information : Home;
        Navigate(Settings);
    }

    private void InfoClick(object sender, RoutedEventArgs e)
    {
        DescribeDesign();
        Navigate(Information);
    }

    private void DescribeDesign()
    {
        if (draft.Saved is not Design saved) return;
        DetailName.Text = saved.Name;
        var date = library.Modified(saved);
        var modified = date.Year > 1601 ? date.ToString("g") : L("Unavailable", "No disponible");
        Metadata.Text = L($"Source    Local PNG\nCanvas    {draft.Dimensions}\nModified    {modified}",
            $"Origen    PNG local\nLienzo    {draft.Dimensions}\nModificado    {modified}");
    }

    private void SceneClick(object sender, RoutedEventArgs e)
    {
        background = (background + 1) % 3;
        SceneBackground();
    }

    private void SceneBackground()
    {
        Scene.Visibility = background == 0 ? Visibility.Visible : Visibility.Collapsed;
        Stage.Background = background == 2 ? Brushes.WhiteSmoke : Brushes.Black;
        SceneMode.Content = background switch
        {
            1 => L("Dark", "Oscuro"), 2 => L("Light", "Claro"), _ => L("Landscape", "Paisaje")
        };
        SceneMode.ToolTip = L("Change preview background", "Cambiar fondo de vista previa");
        Zoom.ToolTip = L("Magnify preview only", "Ampliar solo la vista previa");
    }

    private void ZoomClick(object sender, RoutedEventArgs e)
    {
        zoomed = !zoomed;
        Zoom.Content = zoomed ? "4×" : "1×";
        RenderResult();
    }

    private void LoadProfile()
    {
        current = draft.Saved != null && profiles.TryGetValue(draft.Saved.Name, out var item) ? item : new();
        syncing = true;
        Scale.Value = current.Scale;
        Strength.Value = current.Opacity;
        ShiftX.Value = current.X;
        ShiftY.Value = current.Y;
        Mask.SelectedIndex = (int)current.Mask;
        syncing = false;
        Star.Content = current.Favorite ? "\uE735" : "\uE734";
        Star.SetResourceReference(ForegroundProperty, current.Favorite ? "Accent" : "Muted");
        RenderResult();
    }

    private void RenderResult()
    {
        if (draft.Saved == null) { Result.Source = null; return; }
        var image = current.Render(draft.Saved.Image);
        Result.Source = image;
        var dpi = VisualTreeHelper.GetDpi(this);
        Result.Width = image.PixelWidth * (zoomed ? 4 : 1) / dpi.DpiScaleX;
        Result.Height = image.PixelHeight * (zoomed ? 4 : 1) / dpi.DpiScaleY;
        Result.RenderTransform = new TranslateTransform(current.X / dpi.DpiScaleX, current.Y / dpi.DpiScaleY);
        ScaleValue.Text = $"{current.Scale}%";
        StrengthValue.Text = $"{current.Opacity}%";
        ShiftXValue.Text = $"{current.X} px";
        ShiftYValue.Text = $"{current.Y} px";
        Stops.Visibility = current.Mask == Tint.Original ? Visibility.Collapsed : Visibility.Visible;
        Last.Visibility = Blend.Visibility = current.Mask == Tint.Solid ? Visibility.Collapsed : Visibility.Visible;
        Ink.Parse(current.Start, out var start);
        Ink.Parse(current.End, out var end);
        foreach (var (button, color) in new[] { (First, start), (Last, end) })
        {
            button.Content = Ink.Hex(color);
            button.Background = new SolidColorBrush(color);
            button.Foreground = Appearance.Contrast(color, Colors.Black) > 4.55 ? Brushes.Black : Brushes.White;
        }
        Blend.Background = new LinearGradientBrush(start, end, 0);
    }

    private void Adjust(object sender, RoutedEventArgs e)
    {
        if (syncing || initializing || draft.Saved == null || Mask.SelectedIndex < 0) return;
        ChangeProfile(current with
        {
            Scale = (int)Scale.Value, Opacity = (int)Strength.Value, X = (int)ShiftX.Value,
            Y = (int)ShiftY.Value, Mask = (Tint)Mask.SelectedIndex
        });
    }

    private void StopClick(object sender, RoutedEventArgs e)
    {
        Ink.Parse(sender == First ? current.Start : current.End, out var color);
        var picker = new ColorEditor(color, options) { Owner = this };
        if (picker.ShowDialog() != true) return;
        var hex = Ink.Hex(picker.Choice);
        ChangeProfile(sender == First ? current with { Start = hex } : current with { End = hex });
    }

    private void ResetClick(object sender, RoutedEventArgs e)
    {
        ChangeProfile(new(Switch: current.Switch, Favorite: current.Favorite));
        LoadProfile();
    }

    private void StarClick(object sender, RoutedEventArgs e)
    {
        ChangeProfile(current with { Favorite = !current.Favorite });
        SyncLibrary();
    }

    private void ChangeProfile(Adjustments next)
    {
        if (draft.Saved == null) return;
        current = next;
        profiles[draft.Saved.Name] = current;
        RenderResult();
        if (Showing) SetVisible(true);
        writeTimer.Stop();
        writeTimer.Start();
    }

    private void FlushProfiles()
    {
        if (!writeTimer.IsEnabled) return;
        writeTimer.Stop();
        try { library.WriteProfiles(profiles); }
        catch (Exception e) when (Library.FileError(e))
        {
            problem = L("Unable to save adjustments. ", "No se guardaron los ajustes. ") + e.Message;
            RefreshControls();
        }
    }

    private void ExportClick(object sender, RoutedEventArgs e)
    {
        if (draft.Saved is not Design saved) return;
        var dialog = new SaveFileDialog
        {
            Filter = "PNG|*.png", DefaultExt = ".png", FileName = saved.Name + "-overlay.png",
            Title = L("Export PNG", "Exportar PNG")
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            library.Export(current.Render(saved.Image), dialog.FileName);
            problem = L("PNG exported.", "PNG exportado.");
        }
        catch (Exception error) when (Library.FileError(error)) { problem = error.Message; }
        RefreshControls();
    }

    private void Hotkey()
    {
        if (listening) { CaptureShortcut(Key.Escape, ModifierKeys.None); return; }
        if (!Toggle.IsEnabled) return;
        if (!options.Hold) { SetVisible(!Showing); return; }
        SetVisible(true);
        if (Showing) holdTimer.Start();
    }

    private ToggleBinding DesignBinding(string name)
    {
        if (switches.TryGetValue(name, out var found)) return found;
        var source = (HwndSource)PresentationSource.FromVisual(this);
        var action = new ToggleBinding(source, () =>
        {
            if (listening || draft.Dirty || !IsEnabled) return;
            var match = library.Items.Find(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (match == null) return;
            bool visible = Showing;
            bool holding = holdTimer.IsEnabled;
            Designs.SelectedItem = match;
            if (draft.Saved?.Name != match.Name) return;
            Navigate(Home);
            if (visible && !Showing) SetVisible(true);
            if (holding && Showing) holdTimer.Start();
        }, 3 + switches.Count * 2);
        switches[name] = action;
        return action;
    }

    private void ExitApplication()
    {
        quitting = true;
        Close();
        quitting = false;
    }
}
