using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using OverOverlay;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        var hd = new Rectangle(0, 0, 1920, 1080);
        Check(Marker.Origin(hd, 1) == new Point(959, 539), "single pixel");
        Check(Marker.Origin(hd, 2) == new Point(959, 539), "square");
        Check(Marker.Origin(new(0, 0, 1921, 1081), 1) == new Point(960, 540), "odd bounds");
        Check(Marker.Origin(new(-1920, 0, 1920, 1080), 31) == new Point(-976, 524), "negative origin");
        foreach (var pattern in Enum.GetValues<Pattern>())
        {
            var pixels = Marker.Pixels(pattern);
            int size = Marker.Size(pattern);
            Check(pixels.Length == size * size && pixels.SequenceEqual(pixels.Reverse()), pattern.ToString());
            Check(pixels.Count(p => p != 0) == (pattern switch
            {
                Pattern.Cross => 37, Pattern.Dot => 1, _ => 4
            }), "paint coverage");
        }
        int dot = Marker.Size(Pattern.Dot);
        var origin = Marker.Origin(hd, dot);
        Check(dot >= 3 && Marker.Pixels(Pattern.Dot)[dot * dot / 2] != 0 &&
              origin.X + dot / 2 == 959 && origin.Y + dot / 2 == 539, "single pixel on padded surface");
        Console.WriteLine("11 geometry and bitmap checks passed.");
        if (args.Contains("--check")) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new Surface());
    }

    private static void Check(bool result, string name)
    {
        if (!result) throw new InvalidOperationException(name);
    }
}

// This separate process only observes events delivered to its own test surface.
internal sealed class Surface : Form
{
    private readonly TextBox field = new() { AccessibleName = "Focus test", PlaceholderText = "Type here to check focus" };
    private readonly Timer timer = new() { Interval = 250 };
    private readonly Rectangle screen = Screen.PrimaryScreen!.Bounds;
    private readonly Point center;
    private int focusLosses, downs, ups;
    private string last = "No pointer events";
    private Point start;
    private bool offset;
    private string sample = "Waiting for focus";

    public Surface()
    {
        Text = "OverOverlay test surface";
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(24, 33, 42);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 11);
        DoubleBuffered = true;
        KeyPreview = true;
        MaximizeBox = false;
        Controls.Add(field);
        // Independently identify the upper-left central pixel using the inclusive endpoints.
        center = new Point((screen.Left + screen.Right - 1) / 2, (screen.Top + screen.Bottom - 1) / 2);
        Shown += (_, _) => { LayoutSurface(); field.Focus(); timer.Start(); };
        Deactivate += (_, _) => focusLosses++;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) Close();
            if (e.KeyCode == Keys.F2 || e.KeyCode == Keys.F3)
            {
                if (e.KeyCode == Keys.F2)
                    FormBorderStyle = FormBorderStyle == FormBorderStyle.None
                        ? FormBorderStyle.FixedSingle : FormBorderStyle.None;
                else offset = !offset;
                LayoutSurface();
                field.Focus();
            }
        };
        MouseDown += (_, e) => { start = PointToScreen(e.Location); downs++; };
        MouseUp += (_, e) =>
        {
            ups++;
            var end = PointToScreen(e.Location);
            last = $"({start.X}, {start.Y}) to ({end.X}, {end.Y})";
            Invalidate();
        };
        timer.Tick += (_, _) =>
        {
            if (ActiveForm != this) return;
            sample = Measure();
            Invalidate();
        };
    }

    private void LayoutSurface()
    {
        if (FormBorderStyle != FormBorderStyle.None) FormBorderStyle = FormBorderStyle.FixedSingle;
        ClientSize = new Size(680, 390);
        var desired = new Point(center.X - 339 + (offset ? 85 : 0), center.Y - 194);
        var current = PointToScreen(Point.Empty);
        Location = new Point(Left + desired.X - current.X, Top + desired.Y - current.Y);
        field.SetBounds(24, 60, 370, 30);
    }

    private string Measure()
    {
        // Limit measurements to a small patch inside the foreground probe. Keep no image data.
        var area = new Rectangle(center.X - 16, center.Y - 16, 33, 33);
        if (!RectangleToScreen(ClientRectangle).Contains(area)) return "Move the probe back over the center.";
        using var pixels = new Bitmap(33, 33);
        using (var g = Graphics.FromImage(pixels))
            g.CopyFromScreen(area.Location, Point.Empty, area.Size, CopyPixelOperation.SourceCopy);
        int count = 0, extra = 0;
        int left = 33, top = 33, right = 0, bottom = 0;
        for (int y = 0; y < 33; y++)
        for (int x = 0; x < 33; x++)
        {
            var color = pixels.GetPixel(x, y);
            if (color.ToArgb() == BackColor.ToArgb()) continue;
            if (color.ToArgb() != unchecked((int)0xFF46FFBC)) { extra++; continue; }
            count++;
            left = Math.Min(left, x);
            right = Math.Max(right, x);
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }
        string bounds = count == 0 ? "" :
            $"at ({area.X + left}, {area.Y + top})   {right-left+1} x {bottom-top+1}";
        return $"Mint pixels: {count}   {bounds}   Other: {extra}";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var p = PointToClient(center);
        using var line = new Pen(Color.SlateGray);
        g.DrawLine(line, p.X - 60, p.Y, p.X - 19, p.Y);
        g.DrawLine(line, p.X + 19, p.Y, p.X + 60, p.Y);
        g.DrawLine(line, p.X, p.Y - 60, p.X, p.Y - 19);
        g.DrawLine(line, p.X, p.Y + 19, p.X, p.Y + 60);
        void Row(int y, string s) => g.DrawString(s, Font, Brushes.White, 24, y);
        Row(20, $"{screen.Width} x {screen.Height}   {DeviceDpi} dpi   {Screen.AllScreens.Length} display(s)   Center ({center.X}, {center.Y})");
        Row(100, $"Text focus: {field.Focused}   Deactivations: {focusLosses}");
        Row(268, sample);
        Row(300, $"Down / up: {downs} / {ups}    {last}");
        Row(346, "F2  Toggle border     F3  Offset window     Esc  Close");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) timer.Dispose();
        base.Dispose(disposing);
    }
}
