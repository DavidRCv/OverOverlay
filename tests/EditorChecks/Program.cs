using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using OverOverlay;
using Drawing = OverOverlay.Drawing;
using Screen = System.Windows.Forms.Screen;

internal static partial class Program
{
    private static int checks;
    private static readonly string Output = Path.Combine(Path.GetTempPath(), "OverOverlay-preview");
    private const int Mint = unchecked((int)0xFF46FFBC);
    private const int Amber = unchecked((int)0xFFFFBB48);
    private const int White = -1;

    [STAThread]
    private static void Main(string[] args)
    {
        // Load the extracted application's assembly before the JIT resolves any editor types.
        string? package = Environment.GetEnvironmentVariable("OVEROVERLAY_CHECK_PACKAGE");
        if (!string.IsNullOrWhiteSpace(package))
        {
            var path = Path.GetFullPath(Path.Combine(package, "OverOverlay.dll"));
            AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
            Check(PackageLocation() == path, "loaded the extracted app DLL");
        }
        RunChecks(args);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static string PackageLocation() => typeof(ControlWindow).Assembly.Location;

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static void RunChecks(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        if (args.Length == 2 && args[0] == "--reopen")
        {
            var editor = Launch(new Library(args[1]));
            var draft = (Drawing)editor.DataContext;
            Check(!editor.Showing && editor.Designs.Items.Count == 2 && draft.Name == "Kestrel" &&
                draft.Size == 31 && Read(draft.Preview)[480] == White, "fresh process restores the last choice hidden");
            editor.Close();
            app.Shutdown();
            return;
        }
        string folder = Directory.CreateTempSubdirectory("OverOverlay-check-").FullName;
        try
        {
            bool desktop = args.Contains("--desktop");
            Run(folder, desktop);
            EditorTools(Path.Combine(folder, "tools"), desktop);
            Revision(Path.Combine(folder, "revision"), desktop);
            if (args.Contains("--cycles")) Cycles(folder);
            Console.WriteLine($"{checks} editor checks passed.");
        }
        finally
        {
            Directory.Delete(folder, true);
            app.Shutdown();
        }
    }

    private static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
        checks++;
        Console.WriteLine($"PASS {message}");
    }

    private static void Settle()
    {
        for (int i = 0; i < 6; i++)
        {
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
            Thread.Sleep(22);
        }
    }

    private static ControlWindow Launch(Library library)
    {
        var editor = new ControlWindow(library)
        {
            ShowActivated = false, ShowInTaskbar = false, Left = -10000, Top = -10000
        };
        editor.Show();
        editor.Navigate(editor.Editor);
        Settle();
        return editor;
    }

    private static void Snapshot(Window editor, string filename = "editor.png")
    {
        var panel = (FrameworkElement)editor.Content;
        var render = new RenderTargetBitmap((int)panel.ActualWidth, (int)panel.ActualHeight,
            96, 96, PixelFormats.Pbgra32);
        render.Render(panel);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(render));
        Directory.CreateDirectory(Output);
        using var file = File.Create(Path.Combine(Output, filename));
        encoder.Save(file);
    }

    private static int[] Read(BitmapSource source)
    {
        var pixels = new int[source.PixelWidth * source.PixelHeight];
        source.CopyPixels(pixels, source.PixelWidth * 4, 0);
        return pixels;
    }

    private static void Run(string folder, bool desktop)
    {
        var starters = new Library(Path.Combine(folder, "starters"));
        var first = new ControlWindow(starters, true);
        Check(starters.Items.Count == 4 && ((Drawing)first.DataContext).Name == "Kestrel" &&
            !first.Showing, "new library starts with Kestrel and three patterns");
        first.Close();
        var library = new Library(folder);
        var editor = Launch(library);
        var draft = (Drawing)editor.DataContext;
        Check(!editor.Showing && !editor.TrayToggle.Enabled, "hidden startup with no saved design");
        Check(editor.Board.ActualWidth > 0 && editor.Preview.ActualWidth == 31, "grid and actual-size preview");
        editor.DesignName.Text = "Kestrel";
        editor.DesignName.GetBindingExpression(TextBox.TextProperty)!.UpdateSource();
        Check(draft.Name == "Kestrel", "editor name binding");

        void Stroke(int ink, int x, int y, int endX, int endY)
        {
            Point Cell(int a, int b) => new((a + .5) * editor.Board.ActualWidth / 31,
                (b + .5) * editor.Board.ActualHeight / 31);
            editor.Board.Ink = ink;
            editor.Board.BeginStroke(Cell(x, y));
            editor.Board.DrawAt(Cell(endX, endY), false);
            draft.EndStroke();
        }

        // Kestrel has swept wings, a white aim point and an asymmetric amber tail.
        Stroke(Mint, 4, 11, 9, 16);
        Stroke(Mint, 5, 11, 10, 16);
        Stroke(Mint, 9, 16, 11, 16);
        Stroke(Mint, 26, 11, 21, 16);
        Stroke(Mint, 25, 11, 20, 16);
        Stroke(Mint, 21, 16, 19, 16);
        Stroke(White, 15, 15, 15, 15);
        Stroke(Amber, 15, 19, 15, 23);
        Stroke(Amber, 16, 19, 16, 21);
        Stroke(Amber, 14, 19, 14, 20);
        Settle();
        var expected = Read(draft.Preview);
        Check(expected[15 * 31 + 15] == White && expected[11 * 31 + 4] == Mint &&
            expected[21 * 31 + 16] == Amber && expected[21 * 31 + 14] == 0 &&
            expected.Take(11 * 31).All(p => p == 0), "asymmetric drawing and clear margin");
        Check(Read((BitmapSource)editor.Preview.Source).SequenceEqual(expected), "preview matches draft");
        Check(Read(starters.Items.Single(item => item.Name == "Kestrel").Image).SequenceEqual(expected),
            "bundled Kestrel matches the editor strokes");

        if (desktop) editor.SaveShow.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else ApplicationCommands.Save.Execute(null, editor);
        Settle();
        Check(editor.Showing == desktop && !draft.Dirty && editor.TrayToggle.Enabled, "save and visibility");
        Directory.CreateDirectory(Output);
        var path = Path.Combine(folder, "Kestrel.png");
        Check(File.Exists(path), $"PNG on disk ({string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName))})");
        File.WriteAllBytes(Path.Combine(Output, "Kestrel.png"), File.ReadAllBytes(path));
        editor.Navigate(editor.Editor);
        Settle();
        Snapshot(editor);
        if (desktop) Measure(expected);
        Stroke(White, 2, 2, 28, 28);
        Settle();
        Check(Read((BitmapSource)editor.Preview.Source)[64] == White &&
            Read(draft.Saved!.Image).SequenceEqual(expected), "draft changes leave the saved snapshot alone");
        if (desktop)
        {
            editor.TrayToggle.PerformClick();
            Check(!editor.Showing, "tray hide");
            editor.TrayToggle.PerformClick();
            Settle();
            Check(editor.Showing, "tray show");
            Measure(expected);
        }

        using (var locked = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            ApplicationCommands.Save.Execute(null, editor);
            Check(draft.Dirty && editor.Hint.Text.StartsWith("Save failed") &&
                Read(draft.Saved!.Image).SequenceEqual(expected) && editor.Showing == desktop,
                "failed overwrite keeps draft, snapshot and visibility");
        }
        ApplicationCommands.Undo.Execute(null, editor);
        Check(!draft.Dirty, "whole stroke undo");
        editor.Close();
        Settle();
        editor = Launch(new Library(folder));
        draft = (Drawing)editor.DataContext;
        Check(!editor.Showing && draft.Name == "Kestrel" && draft.Size == 31 &&
            Read(draft.Preview).SequenceEqual(expected), "restart hidden and reopen exact canvas");
        if (desktop)
        {
            editor.TrayToggle.PerformClick();
            Settle();
            Measure(expected);
        }
        editor.Close();
        Settle();

        int[] alpha = [0, 0x402267AB, 0x7F494955, White];
        library.Save(new("Opacity", Design.Bitmap(2, alpha)), false);
        editor = Launch(new Library(folder));
        editor.Designs.SelectedItem = editor.Designs.Items.Cast<Design>().Single(item => item.Name == "Opacity");
        editor.Navigate(editor.Editor);
        Settle();
        Check(editor.Preview.ActualWidth == 2 && Read((BitmapSource)editor.Preview.Source).SequenceEqual(alpha),
            "switch design and resize preview");
        editor.Designs.SelectedItem = editor.Designs.Items.Cast<Design>().Single(item => item.Name == "Kestrel");
        editor.Navigate(editor.Editor);
        Settle();
        Check(editor.Preview.ActualWidth == 31 && Read((BitmapSource)editor.Preview.Source).SequenceEqual(expected),
            "reselect current library entry");
        editor.Close();
        using var child = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = Environment.ProcessPath!, ArgumentList = { "--reopen", folder },
            UseShellExecute = false, CreateNoWindow = true
        })!;
        Check(child.WaitForExit(15000) && child.ExitCode == 0, "fresh process restores the last choice hidden");
        File.WriteAllText(Path.Combine(folder, "selection.json"), "{bad");
        File.WriteAllText(Path.Combine(folder, "invalid.png"), "invalid");
        library.Load();
        Check(library.Items.Count == 2 && library.Unreadable.Count == 1, "corrupt preferences and invalid PNG");
        Check(Read(library.Items.Single(item => item.Name == "Opacity").Image).SequenceEqual(alpha),
            "straight alpha round trip");
        try { library.Import(path); throw new Exception("duplicate accepted"); }
        catch (IOException) { Check(Read(library.Open(library.Items[0]).Image).SequenceEqual(expected), "duplicate refused"); }
    }

    private static void EditorTools(string folder, bool desktop)
    {
        var picker = new ColorEditor(Colors.Red)
        {
            WindowStartupLocation = WindowStartupLocation.Manual, Left = -10000, Top = -10000,
            ShowActivated = false
        };
        picker.Show();
        Settle();
        picker.Hex.Text = "#3DA8F5";
        Check(picker.Red.Text == "61" && picker.Green.Text == "168" && picker.Blue.Text == "245",
            "hex updates RGB");
        picker.Red.Text = "300";
        Check(!picker.Apply.IsEnabled, "invalid channel blocked");
        picker.Red.Text = "16";
        Check(picker.Hex.Text == "#10A8F5" && picker.Apply.IsEnabled, "RGB updates hex");
        picker.Hue.Value = 120;
        Check(picker.Choice == Color.FromRgb(16, 245, 16), "hue preserves saturation and brightness");
        picker.Hex.Text = "#975AFF";
        Settle();
        Snapshot(picker, "color.png");
        picker.Close();

        var library = new Library(folder);
        var primary = MonitorTarget.Available()[0];
        var other = new MonitorTarget("virtual", new(-1600, 0, 1600, 900), "Test display");
        MonitorTarget[] choices = [primary, other];
        var editor = new ControlWindow(library, true, () => choices)
        {
            Left = -10000, Top = -10000, ShowActivated = false, ShowInTaskbar = false
        };
        editor.Show();
        editor.Navigate(editor.Editor);
        Settle();
        var draft = (Drawing)editor.DataContext;
        Check(editor.Palette.Children.Count == 20 && editor.Board.Ink == Mint, "palette defaults");
        ((RadioButton)editor.Palette.Children[3]).IsChecked = true;
        editor.Alpha.Value = 50;
        Check(editor.Board.Ink == unchecked((int)0x80FFBB48), "preset with half opacity");
        var size = editor.Board.ActualWidth;
        editor.Board.BeginStroke(new(0, 0));
        editor.Board.DrawAt(new(size, size), false);
        draft.EndStroke();
        var diagonal = Read(draft.Preview);
        Check(Enumerable.Range(0, 31).All(i => diagonal[i * 32] == editor.Board.Ink), "fast diagonal");
        editor.Erase.IsChecked = true;
        editor.Board.BeginStroke(new(0, 0));
        editor.Board.DrawAt(new(size / 2, size / 2), false);
        draft.EndStroke();
        Check(Read(draft.Preview)[32] == 0 && Read(draft.Preview)[960] != 0, "partial erase");
        draft.Undo();
        Check(Read(draft.Preview).SequenceEqual(diagonal), "undo complete eraser stroke");
        Settle();
        foreach (var background in new[] { Brushes.White, Brushes.Black })
        {
            editor.Backdrop.Background = background;
            Settle();
            var panel = (FrameworkElement)editor.Content;
            var dpi = VisualTreeHelper.GetDpi(editor);
            var image = new RenderTargetBitmap((int)(panel.ActualWidth * dpi.DpiScaleX),
                (int)(panel.ActualHeight * dpi.DpiScaleY), dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            image.Render(panel);
            var offset = editor.Preview.TranslatePoint(new Point(0, 0), panel);
            var pixels = Read(image);
            int sample = pixels[(int)Math.Round(offset.Y * dpi.DpiScaleY) * image.PixelWidth + (int)Math.Round(offset.X * dpi.DpiScaleX)];
            int expected = background == Brushes.White ? 255 : 128;
            Check(Math.Abs(((sample >> 16) & 255) - expected) <= 1 &&
                Math.Abs((sample & 255) - (expected - 92)) <= 1, $"alpha composite on {background}");
        }
        draft.Undo();
        editor.Displays.SelectedIndex = 1;
        Check(library.ReadOptions().Monitor == other.Id, "persist monitor selection");
        editor.Displays.SelectedItem = primary;
        if (desktop)
        {
            editor.TrayToggle.PerformClick();
            Check(editor.Showing, "show on selected display");
        }
        choices = [other];
        editor.ReloadDisplays(primary.Id);
        Check(!editor.Showing && !editor.TrayToggle.Enabled && editor.Displays.SelectedIndex < 0, "display loss hides and blocks show");
        choices = [primary, other];
        editor.ReloadDisplays(null);
        Check(!editor.Toggle.IsEnabled && MonitorTarget.Resolve([primary, primary], primary.Id) == null,
            "returning or ambiguous display cannot silently retarget");
        editor.Displays.SelectedIndex = 0;
        Check(editor.Toggle.IsEnabled && !editor.Showing, "reselection requires explicit show");

        var missing = library.Items.Single(item => item.Name == "Cross");
        File.Delete(Path.Combine(folder, "Cross.png"));
        editor.Designs.SelectedItem = missing;
        Check(draft.Name == "Kestrel" && ReferenceEquals(editor.Designs.SelectedItem, draft.Saved),
            "missing selection leaves previous design intact");
        if (desktop)
        {
            Check(library.ReadOptions().Toggle == new Shortcut(ModifierKeys.None, Key.F3), "F3 is the default preference");
            if (editor.BindKey.Content.ToString() != "F3")
            {
                // Another running instance may own F3. Confirm a real conflict with a separate registration.
                var window = new System.Windows.Interop.WindowInteropHelper(editor);
                using var probe = new ToggleBinding(System.Windows.Interop.HwndSource.FromHwnd(window.Handle), () => { }, 230);
                Check(!probe.Change(Preferences.Default.Toggle), "F3 is already in use by another application");
            }
            else Check(true, "F3 is registered by default");
            editor.CaptureShortcut(Key.F8, ModifierKeys.None);
            Check(library.ReadOptions().Toggle == new Shortcut(ModifierKeys.None, Key.F8), "bind one key");
            var shortcut = new Shortcut(ModifierKeys.Control | ModifierKeys.Shift, Key.F9);
            editor.CaptureShortcut(shortcut.Key, shortcut.Modifiers);
            Check(library.ReadOptions().Toggle == shortcut, "global binding persists");
            var conflict = Launch(new Library(Path.Combine(folder, "other")));
            conflict.CaptureShortcut(Key.F10, shortcut.Modifiers);
            conflict.CaptureShortcut(shortcut.Key, shortcut.Modifiers);
            Check(conflict.BindKey.Content.ToString()!.EndsWith("F10") && conflict.Hint.Text.Contains("taken"),
                "binding conflict preserves old registration");
            conflict.Close();
            editor.CaptureShortcut(Key.Back, ModifierKeys.None);
            Check(library.ReadOptions().Toggle == null, "clear shortcut");
            editor.Close();
            editor = Launch(new Library(folder));
            Check(editor.BindKey.Content.ToString() == "Set shortcut", "explicit unbind survives restart");
        }
        editor.Close();
        File.WriteAllText(Path.Combine(folder, "options.json"), "not json");
        Check(library.ReadOptions() == Preferences.Default, "recover damaged display and shortcut options");
    }

    [DllImport("user32.dll")]
    private static extern int GetGuiResources(IntPtr process, int flags);

    private static void Cycles(string folder)
    {
        var editor = Launch(new Library(folder));
        using var process = Process.GetCurrentProcess();
        void Cycle()
        {
            editor.TrayToggle.PerformClick();
            editor.WindowState = WindowState.Minimized;
            if (!editor.Showing || editor.IsVisible) throw new InvalidOperationException("Minimize failed");
            editor.TrayToggle.PerformClick();
            editor.Restore();
            if (editor.Showing || !editor.IsVisible) throw new InvalidOperationException("Restore failed");
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
        }
        void Sample(int count)
        {
            Settle();
            // Distinguish retained objects from short-lived allocations between cycles.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Settle();
            var start = process.TotalProcessorTime;
            var clock = Stopwatch.StartNew();
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
            timer.Start();
            Dispatcher.PushFrame(frame);
            process.Refresh();
            var cpu = (process.TotalProcessorTime - start).TotalSeconds / clock.Elapsed.TotalSeconds;
            Console.WriteLine($"Cycles {count}: managed {GC.GetTotalMemory(false) / 1048576.0:F1} MiB, idle {cpu:P2} of one core, working set {process.WorkingSet64 / 1048576.0:F1} MiB, " +
                $"private {process.PrivateMemorySize64 / 1048576.0:F1} MiB, handles {process.HandleCount}, " +
                $"USER {GetGuiResources(process.Handle, 1)}, GDI {GetGuiResources(process.Handle, 0)}");
        }
        for (int i = 0; i < 5; i++) Cycle();
        // Keep the first dispatcher and runtime warm-up interval out of the baseline.
        Sample(-1);
        Sample(0);
        for (int i = 1; i <= 200; i++)
        {
            Cycle();
            if (i % 50 == 0) Sample(i);
        }
        Check(!editor.Showing && editor.IsVisible, "four batches of 50 show, minimize, hide and restore cycles");
        editor.Close();
    }

    private static void Measure(int[] expected)
    {
        var bounds = Screen.PrimaryScreen!.Bounds;
        int left = bounds.Left + (bounds.Width - 1) / 2 - 15;
        int top = bounds.Top + (bounds.Height - 1) / 2 - 15;
        using var sample = new System.Drawing.Bitmap(31, 31);
        using var g = System.Drawing.Graphics.FromImage(sample);
        g.CopyFromScreen(left, top, 0, 0, sample.Size);
        int matches = 0;
        for (int i = 0; i < expected.Length; i++)
            if (expected[i] != 0 && sample.GetPixel(i % 31, i / 31).ToArgb() == expected[i]) matches++;
        Check(matches == expected.Count(p => p != 0), $"{matches} painted desktop pixels at origin ({left}, {top})");
    }
}
