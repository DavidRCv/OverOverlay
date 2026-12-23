using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OverOverlay;
using Drawing = OverOverlay.Drawing;

internal static partial class Program
{
    private static void Revision(string directory, bool desktop)
    {
        var library = new Library(directory);
        var editor = new ControlWindow(library, true)
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
            ShowActivated = false, ShowInTaskbar = false
        };
        editor.Show();
        Settle();
        if (editor.BindKey.Content.ToString() != "F3" && desktop)
            editor.CaptureShortcut(Key.F8, ModifierKeys.None);
        Check(editor.Displays.SelectedItem is MonitorTarget selected && selected.ToString() == selected.Label,
            "only a friendly monitor label is shown");
        Check(editor.Home.IsVisible && !editor.Editor.IsVisible, "starts at preview");
        var original = Read((BitmapSource)editor.Result.Source);
        editor.Scale.Value = 200;
        editor.Mask.SelectedIndex = (int)Tint.Horizontal;
        editor.Strength.Value = 80;
        editor.ShiftX.Value = 8;
        editor.ShiftY.Value = -6;
        Settle();
        Snapshot(editor, "home.png");
        CheckTheme(editor, "dark");
        editor.Displays.IsDropDownOpen = true;
        Settle();
        Check(editor.Displays.IsDropDownOpen && editor.Displays.ItemContainerGenerator.ContainerFromIndex(0)
            is ComboBoxItem { IsVisible: true }, "custom monitor popup opens with an item");
        editor.Displays.IsDropDownOpen = false;
        var rendered = (BitmapSource)editor.Result.Source;
        Check(rendered.PixelWidth == 62 && Read(rendered).Count(p => p >>> 24 == 204) == 37 * 4,
            "scale and alpha share the display transform");
        Check(Read(rendered)[22 * 62 + 8] == unchecked((int)0xCC4EFFE0) &&
            Read(rendered)[22 * 62 + 52] == unchecked((int)0xCCA886FF), "gradient spans ink bounds");
        Check(Read(((Drawing)editor.DataContext).Saved!.Image).SequenceEqual(original), "effects preserve the saved PNG");
        var exported = Path.Combine(Path.GetDirectoryName(directory)!, "export.png");
        library.Export(rendered, exported);
        BitmapFrame decoded;
        using (var stream = File.OpenRead(exported))
            decoded = BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var reloaded = new FormatConvertedBitmap(decoded, PixelFormats.Bgra32, null, 0);
        Check(Read(reloaded).SequenceEqual(Read(rendered)), "export contains visible effects without offsets");
        if (desktop) CheckShortcuts(editor, library);
        editor.Navigate(editor.Settings);
        editor.ThemeChoice.SelectedIndex = 1;
        Settle();
        Snapshot(editor, "settings.png");
        CheckTheme(editor, "light");
        editor.SystemAccent.IsChecked = true;
        editor.SystemAccent.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        CheckTheme(editor, "system accent");
        editor.SystemAccent.IsChecked = false;
        editor.SystemAccent.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        editor.Navigate(editor.Home);
        Settle();
        Snapshot(editor, "day.png");
        editor.Navigate(editor.Settings);
        editor.LanguageChoice.SelectedIndex = 1;
        Settle();
        Snapshot(editor, "spanish.png");
        Check(editor.ThemeChoice.Text == "Claro", "language and theme update in place");
        editor.Width = editor.MinWidth;
        editor.Height = editor.MinHeight;
        Settle();
        Snapshot(editor, "compact.png");
        editor.CloseTray.IsChecked = true;
        editor.CloseTray.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        editor.Close();
        Check(!editor.IsVisible && library.ReadOptions().CloseToTray, "close to tray keeps editor alive");
        editor.Restore();
        Check(editor.IsVisible, "recover hidden editor");
        editor.CloseTray.IsChecked = false;
        editor.CloseTray.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        editor.MinimizeTray.IsChecked = false;
        editor.MinimizeTray.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        editor.WindowState = WindowState.Minimized;
        Check(editor.IsVisible, "normal minimize stays in taskbar mode");
        editor.Restore();
        editor.Close();
        var reopened = Launch(new Library(directory));
        Check(reopened.Scale.Value == 200 && reopened.ShiftX.Value == 8 && reopened.ShiftY.Value == -6 &&
            reopened.ThemeChoice.SelectedIndex == 1 && reopened.LanguageChoice.SelectedIndex == 1,
            "restore per-design adjustments and preferences");
        reopened.CloseTray.IsChecked = true;
        reopened.CloseTray.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        bool closed = false;
        reopened.Closed += (_, _) => closed = true;
        reopened.TrayToggle.Owner!.Items[3].PerformClick();
        Check(closed, "tray Exit bypasses close-to-tray");
    }


    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    private static void CheckTheme(ControlWindow editor, string label)
    {
        var page = ((SolidColorBrush)editor.Background).Color;
        var foreground = ((SolidColorBrush)editor.Foreground).Color;
        var accent = ((SolidColorBrush)editor.Resources["Accent"]).Color;
        var ratio = Appearance.Contrast(page, foreground);
        var accentRatio = Appearance.Contrast(page, accent);
        Check(ratio >= 4.5 && accentRatio >= 4.5, $"{label} contrast {ratio:F1} / {accentRatio:F1}");
        var handle = new WindowInteropHelper(editor).Handle;
        if (DwmGetWindowAttribute(handle, 35, out int caption, 4) == 0)
            Check(caption == (page.B << 16 | page.G << 8 | page.R), $"{label} native caption");
        else Console.WriteLine("DWM caption readback unavailable.");
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr handle, int message, int id, IntPtr param);

    private static void CheckShortcuts(ControlWindow editor, Library library)
    {
        var handle = new WindowInteropHelper(editor).Handle;
        editor.Navigate(editor.Information);
        editor.SwitchKey.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        editor.CaptureShortcut(Key.F15, ModifierKeys.None);
        Check(library.ReadProfiles()["Kestrel"].Switch?.Key == Key.F15, "bind switch shortcut");
        editor.Designs.SelectedItem = editor.Designs.Items.Cast<Design>().Single(item => item.Name == "Cross");
        // Send only to the test HWND, without injecting keys into other applications.
        SendMessage(handle, 0x312, 4, IntPtr.Zero);
        Settle();
        Check(((Drawing)editor.DataContext).Name == "Kestrel" && !editor.Showing,
            "switch command selects the intended saved design and preserves hidden state");
        editor.Behavior.SelectedIndex = 1;
        Check(library.ReadOptions().Hold, "persist hold mode");
        // The first successfully registered visibility key uses ID 2.
        SendMessage(handle, 0x312, 2, IntPtr.Zero);
        Check(editor.Showing, "hold command shows on press");
        Settle();
        Check(!editor.Showing, "released key hides the overlay");
        editor.Behavior.SelectedIndex = 0;
        editor.Strength.Value = 100;
        editor.TrayToggle.PerformClick();
        Settle();
        var screen = System.Windows.Forms.Screen.PrimaryScreen!.Bounds;
        int x = screen.Left + (screen.Width - 62) / 2 + 8;
        int y = screen.Top + (screen.Height - 62) / 2 - 6;
        using var sample = new System.Drawing.Bitmap(62, 62);
        using (var g = System.Drawing.Graphics.FromImage(sample))
            g.CopyFromScreen(x, y, 0, 0, sample.Size);
        Check(sample.GetPixel(8, 22).ToArgb() == unchecked((int)0xFF4EFFE0) &&
            sample.GetPixel(52, 22).ToArgb() == unchecked((int)0xFFA886FF),
            "gradient endpoints on the desktop at exact scaled and offset coordinates");
        editor.TrayToggle.PerformClick();
        editor.Strength.Value = 80;
    }
}
