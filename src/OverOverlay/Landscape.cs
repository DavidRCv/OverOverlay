using System;
using System.Windows;
using System.Windows.Media;

namespace OverOverlay;

// A static scene for checking contrast. It never enters the PNG or the overlay.
public sealed class Landscape : FrameworkElement
{
    protected override void OnRender(DrawingContext dc)
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        var rect = new Rect(RenderSize);
        dc.PushClip(new RectangleGeometry(rect, 15, 15));
        dc.PushTransform(new ScaleTransform(ActualWidth / 800, ActualHeight / 300));
        var sky = new LinearGradientBrush { StartPoint = new(.35, 0), EndPoint = new(.64, .86) };
        sky.GradientStops.Add(new(C("#111B42"), 0));
        sky.GradientStops.Add(new(C("#3A4E92"), .34));
        sky.GradientStops.Add(new(C("#9879B4"), .66));
        sky.GradientStops.Add(new(C("#FFAB8B"), .88));
        sky.GradientStops.Add(new(C("#FCD6AB"), 1));
        dc.DrawRectangle(sky, null, new(0, 0, 800, 300));
        var glow = new RadialGradientBrush(C("#B657F2DA"), Colors.Transparent);
        dc.DrawEllipse(glow, null, new(128, 116), 344, 170);
        var random = new Random(31);
        for (int i = 0; i < 135; i++)
        {
            double radius = random.NextDouble() * .9 + .2;
            dc.DrawEllipse(Brushes.LightCyan, null, new(random.Next(800), random.Next(130)), radius, radius);
        }
        dc.DrawEllipse(new RadialGradientBrush(C("#A8FFE4CB"), Colors.Transparent), null, new(616, 88), 86, 86);
        dc.DrawEllipse(Fill("#FFF0DC"), null, new(616, 88), 16, 16 * ActualWidth * 300 / (ActualHeight * 800));
        Ridge("#7869A0", "M0,174 L90,134 143,158 218,123 287,166 331,155 403,196 492,164 532,177 602,148 657,180 800,125");
        Ridge("#505687", "M0,120 L75,150 140,135 242,181 295,176 351,194 438,211 520,190 574,198 660,170 800,137");
        Ridge("#323C68", "M0,148 L88,175 190,163 310,210 405,234 505,224 612,189 677,195 800,136");
        Ridge("#1D2D4B", "M0,165 L114,192 200,220 330,246 420,267 539,236 716,198 800,183");
        for (int layer = 0; layer < 2; layer++)
        {
            var pine = Fill(layer == 0 ? "#152540" : "#0D1930");
            for (int x = 0; x < 820; x += random.Next(3, 9))
            {
                double edge = Math.Pow(Math.Abs(400 - x) / 400d, 1.5);
                double y = 284 + layer * 30 - edge * 70 + Math.Sin(x * .021) * 8;
                double h = (12 + edge * 68) * (.28 + random.NextDouble() * .9);
                dc.DrawRectangle(pine, null, new(x - 5, y - 3, 11, 330 - y));
                var tree = new StreamGeometry();
                using (var pen = tree.Open())
                {
                    pen.BeginFigure(new(x, y - h), true, true);
                    for (int branch = 1; branch <= 5; branch++)
                    {
                        pen.LineTo(new(x + h * branch * .036, y - h + h * branch / 5), false, false);
                        pen.LineTo(new(x + h * branch * .014, y - h + h * branch / 5), false, false);
                    }
                    for (int branch = 5; branch >= 1; branch--)
                    {
                        pen.LineTo(new(x - h * branch * .036, y - h + h * branch / 5), false, false);
                        pen.LineTo(new(x - h * (branch - 1) * .014, y - h + h * (branch - 1) / 5), false, false);
                    }
                }
                tree.Freeze();
                dc.DrawGeometry(pine, null, tree);
            }
        }
        dc.Pop();
        dc.Pop();

        void Ridge(string color, string points) =>
            dc.DrawGeometry(Fill(color), null, Geometry.Parse(points + " L800,300 0,300 Z"));
        static Color C(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        static SolidColorBrush Fill(string hex) => new(C(hex));
    }
}
