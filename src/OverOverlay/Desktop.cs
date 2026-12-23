using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;
using Screen = System.Windows.Forms.Screen;

namespace OverOverlay;

internal sealed record MonitorTarget(string Id, Rectangle Bounds, string Label)
{
    // Templates, keyboard search and accessibility must never expose the native device path.
    public override string ToString() => Label;

    public static MonitorTarget[] Available() => Screen.AllScreens.Select((screen, index) =>
    {
        var device = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
        // DISPLAY numbers can be reassigned when an external monitor is disconnected.
        string id = EnumDisplayDevices(screen.DeviceName, 0, ref device, 1) &&
            !string.IsNullOrWhiteSpace(device.Id) ? device.Id : screen.DeviceName;
        string title = screen.Primary ? "Primary" : $"Display {index + 1}";
        var area = screen.Bounds;
        return new MonitorTarget(id, area, $"{title}   ·   {area.Width} × {area.Height}");
    }).OrderByDescending(item => item.Bounds.Contains(0, 0)).ToArray();

    public static MonitorTarget? Resolve(MonitorTarget[] choices, string? id)
    {
        if (id == null) return null;
        var matches = choices.Where(item => item.Id == id).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public int Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string RegistryKey;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplayDevices(string name, int index, ref DisplayDevice device, int flags);
}

internal sealed record Preferences(string? Monitor, Shortcut? Toggle, bool Light = false,
    bool WindowsAccent = false, bool Spanish = false, bool MinimizeToTray = true,
    bool CloseToTray = false, bool Hold = false)
{
    public static readonly Preferences Default = new(null, new Shortcut(ModifierKeys.None, Key.F3));
}

internal sealed record Shortcut(ModifierKeys Modifiers, Key Key)
{
    public bool Valid =>
        (Modifiers & ~(ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift)) == 0 &&
        (Key is >= Key.F1 and <= Key.F11 or >= Key.F13 and <= Key.F24 or
            >= Key.A and <= Key.Z or >= Key.D0 and <= Key.D9 or >= Key.NumPad0 and <= Key.NumPad9 or
            Key.Insert or Key.Home or Key.End or Key.PageUp or Key.PageDown or Key.Pause or Key.Scroll) &&
        !(Modifiers == ModifierKeys.Alt && Key == Key.F4) &&
        !(Modifiers == ModifierKeys.Control && Key is Key.M or Key.S or Key.N or Key.Z or Key.C or Key.V or Key.X or Key.A);

    public override string ToString() =>
        (Modifiers.HasFlag(ModifierKeys.Control) ? "Ctrl + " : "") +
        (Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt + " : "") +
        (Modifiers.HasFlag(ModifierKeys.Shift) ? "Shift + " : "") +
        (Key is >= Key.D0 and <= Key.D9 ? Key.ToString()[1..] : Key.ToString());
}

internal sealed class ToggleBinding : IDisposable
{
    private const int HotKeyMessage = 0x0312, NoRepeat = 0x4000;
    private readonly HwndSource source;
    private readonly Action toggle;
    private readonly int firstId;
    private int id;
    public Shortcut? Current { get; private set; }

    public ToggleBinding(HwndSource source, Action toggle, int firstId = 1)
    {
        this.firstId = firstId;
        id = firstId;
        this.source = source;
        this.toggle = toggle;
        source.AddHook(Receive);
    }

    public bool Change(Shortcut? next)
    {
        if (next == Current) return true;
        // Reserve the replacement first so a conflict leaves the old shortcut working.
        int nextId = firstId + (id == firstId ? 1 : 0);
        if (next != null && (!next.Valid || !RegisterHotKey(source.Handle, nextId,
            (int)next.Modifiers | NoRepeat, KeyInterop.VirtualKeyFromKey(next.Key)))) return false;
        if (Current != null) UnregisterHotKey(source.Handle, id);
        id = nextId;
        Current = next;
        return true;
    }

    private IntPtr Receive(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == HotKeyMessage && wParam == id && Current != null)
        {
            handled = true;
            toggle();
        }
        return IntPtr.Zero;
    }

    public bool IsDown => Current != null && Pressed(KeyInterop.VirtualKeyFromKey(Current.Key)) &&
        (!Current.Modifiers.HasFlag(ModifierKeys.Control) || Pressed(0x11)) &&
        (!Current.Modifiers.HasFlag(ModifierKeys.Shift) || Pressed(0x10)) &&
        (!Current.Modifiers.HasFlag(ModifierKeys.Alt) || Pressed(0x12));

    private static bool Pressed(int key) => (GetAsyncKeyState(key) & 0x8000) != 0;

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    public void Dispose()
    {
        if (source.IsDisposed) return;
        Change(null);
        source.RemoveHook(Receive);
    }

    [DllImport("user32.dll")]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, int modifiers, int key);

    [DllImport("user32.dll")]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
}
