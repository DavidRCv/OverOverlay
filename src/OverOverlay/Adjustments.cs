using System;
using System.Windows.Media.Imaging;

namespace OverOverlay;

internal enum Tint { Original, Solid, Horizontal, Vertical, Diagonal, Radial }

internal sealed record Adjustments(int Scale = 100, int Opacity = 100, int X = 0, int Y = 0,
    Tint Mask = Tint.Original, string Start = "#4EFFE0", string End = "#A886FF",
    Shortcut? Switch = null, bool Favorite = false)
{
    public Adjustments Normalize() => this with
    {
        Scale = Math.Clamp(Scale, 25, 400), Opacity = Math.Clamp(Opacity, 1, 100),
        X = Math.Clamp(X, -100, 100), Y = Math.Clamp(Y, -100, 100),
        Mask = Enum.IsDefined(Mask) ? Mask : Tint.Original,
        Start = Start != null && Ink.Parse(Start, out _) ? Start : "#4EFFE0",
        End = End != null && Ink.Parse(End, out _) ? End : "#A886FF",
        Switch = Switch?.Valid == true ? Switch : null
    };

    // Transform only the saved snapshot. Keep the PNG, paint colors and undo history independent.
    public BitmapSource Render(BitmapSource image)
    {
        if (Scale == 100 && Opacity == 100 && Mask == Tint.Original) return image;
        int n = image.PixelWidth;
        int size = Math.Max(1, (n * Scale + 50) / 100);
        var pixels = new int[n * n];
        image.CopyPixels(pixels, n * 4, 0);
        var output = new int[size * size];
        Ink.Parse(Start, out var a);
        Ink.Parse(End, out var b);
        int left = n, right = -1, top = n, bottom = -1;
        // Anchor gradients to the ink so a tiny design can still use the full color range.
        for (int i = 0; i < pixels.Length; i++)
        {
            if ((pixels[i] >>> 24) == 0) continue;
            left = Math.Min(left, i % n);
            right = Math.Max(right, i % n);
            top = Math.Min(top, i / n);
            bottom = Math.Max(bottom, i / n);
        }

        // Preserve isolated dots when reducing the canvas by taking the most opaque source
        // pixel from each footprint. Enlargement always uses nearest-neighbor sampling.
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int sx = (2 * x + 1) * n / (2 * size), sy = (2 * y + 1) * n / (2 * size);
            int pixel = pixels[sy * n + sx];
            if (size < n)
            {
                for (int j = y * n / size; j < (y + 1) * n / size; j++)
                for (int i = x * n / size; i < (x + 1) * n / size; i++)
                {
                    int sample = pixels[j * n + i];
                    if ((sample >>> 24) > (pixel >>> 24)) (pixel, sx, sy) = (sample, i, j);
                }
            }
            int alpha = ((pixel >>> 24) * Opacity + 50) / 100;
            if (alpha == 0) continue;
            int rgb = pixel & 0xffffff;
            if (Mask != Tint.Original)
            {
                double u = right == left ? .5 : (double)(sx - left) / (right - left);
                double v = bottom == top ? .5 : (double)(sy - top) / (bottom - top);
                double amount = Mask switch
                {
                    Tint.Horizontal => u, Tint.Vertical => v, Tint.Diagonal => (u + v) / 2,
                    Tint.Radial => Math.Min(1, 2 * Math.Sqrt(Math.Pow(u - .5, 2) + Math.Pow(v - .5, 2))),
                    _ => 0
                };
                int Mix(byte first, byte last) => (int)Math.Round(first + (last - first) * amount);
                rgb = Mix(a.R, b.R) << 16 | Mix(a.G, b.G) << 8 | Mix(a.B, b.B);
            }
            output[y * size + x] = (alpha << 24) | rgb;
        }
        return Design.Bitmap(size, output);
    }
}
