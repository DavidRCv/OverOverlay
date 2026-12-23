using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace OverOverlay;

internal static class Appearance
{
    public static void Apply(Window window, Preferences options, Forms.ContextMenuStrip? menu = null)
    {
        bool light = options.Light;
        void Paint(string key, string dark, string day) =>
            window.Resources[key] = new SolidColorBrush(Parse(light ? day : dark));
        Paint("Page", "#10141F", "#F4F6FB");
        Paint("Rail", "#171D2C", "#FFFFFF");
        Paint("Surface", "#20293B", "#FFFFFF");
        Paint("Hover", "#303E57", "#DFE6F2");
        Paint("Line", "#303A50", "#D8DFEA");
        Paint("Text", "#F4F6FE", "#17223A");
        Paint("Muted", "#B1BDD3", "#4E607B");
        Paint("Track", "#43506B", "#CCD6E7");
        Paint("Warning", "#FFD18F", "#944514");
        var accent = options.WindowsAccent ? SystemParameters.WindowGlassColor :
            Parse(light ? "#007763" : "#67EDCA");
        accent.A = 255;
        var background = Get("Page");
        var text = Get("Text");
        // Keep system colors legible even when the Windows accent is near the page color.
        while (Contrast(accent, background) < 4.8) accent = Mix(accent, text, .1);
        var onAccent = Contrast(accent, Colors.Black) > Contrast(accent, Colors.White) ? Colors.Black : Colors.White;
        var end = options.WindowsAccent ? Mix(accent, onAccent == Colors.Black ? Colors.White : Colors.Black, .18)
            : Parse(light ? "#225DC1" : "#7EBFFF");
        window.Resources["Accent"] = new SolidColorBrush(accent);
        window.Resources["OnAccent"] = new SolidColorBrush(onAccent);
        window.Resources["Selected"] = new SolidColorBrush(Mix(Get("Rail"), accent, .16));
        window.Resources["MainFill"] = new LinearGradientBrush(accent, end, 15);
        if (menu != null)
        {
            menu.ShowImageMargin = false;
            menu.BackColor = DrawingColor(Get("Rail"));
            menu.ForeColor = DrawingColor(text);
            menu.Renderer = new Forms.ToolStripProfessionalRenderer(new MenuPalette(
                menu.BackColor, DrawingColor(Get("Selected")), DrawingColor(Get("Line")))) { RoundedEdges = false };
        }
        var handle = new WindowInteropHelper(window).Handle;
        if (handle != IntPtr.Zero)
        {
            Attribute(20, light ? 0 : 1);
            Attribute(35, Bgr(background));
            Attribute(36, Bgr(text));
        }
        Color Get(string key) => ((SolidColorBrush)window.Resources[key]).Color;
        void Attribute(int id, int value) => DwmSetWindowAttribute(handle, id, ref value, sizeof(int));
    }

    private static int Bgr(Color c) => c.B << 16 | c.G << 8 | c.R;
    private static System.Drawing.Color DrawingColor(Color c) => System.Drawing.Color.FromArgb(c.R, c.G, c.B);
    private static Color Parse(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t),
        (byte)Math.Round(a.B + (b.B - a.B) * t));

    internal static double Contrast(Color a, Color b)
    {
        static double Channel(double c) => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        static double L(Color c) => .2126 * Channel(c.R / 255d) + .7152 * Channel(c.G / 255d) + .0722 * Channel(c.B / 255d);
        return (Math.Max(L(a), L(b)) + .05) / (Math.Min(L(a), L(b)) + .05);
    }

    private sealed class MenuPalette(System.Drawing.Color page, System.Drawing.Color hover,
        System.Drawing.Color line) : Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color ToolStripDropDownBackground => page;
        public override System.Drawing.Color MenuBorder => line;
        public override System.Drawing.Color MenuItemSelected => hover;
        public override System.Drawing.Color MenuItemBorder => hover;
        public override System.Drawing.Color SeparatorDark => line;
        public override System.Drawing.Color SeparatorLight => page;
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
