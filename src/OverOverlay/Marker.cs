using System.Drawing;

namespace OverOverlay;

internal enum Pattern { Cross, Dot, Square }

internal static class Marker
{
    public static int Size(Pattern pattern) => pattern switch
    {
        // A 1 x 1 WPF surface expands to 2 x 2 here. Preserve one painted pixel inside a clear margin.
        Pattern.Dot => 3,
        Pattern.Square => 2,
        _ => 31
    };

    public static Point Origin(Rectangle bounds, int size) =>
        new(bounds.Left + (bounds.Width - size) / 2,
            bounds.Top + (bounds.Height - size) / 2);

    public static int[] Pixels(Pattern pattern)
    {
        int size = Size(pattern);
        var pixels = new int[size * size];
        const int mint = unchecked((int)0xFF46FFBC);
        if (pattern == Pattern.Square)
        {
            System.Array.Fill(pixels, mint);
            return pixels;
        }

        int center = size / 2;
        pixels[center * size + center] = mint;
        if (pattern == Pattern.Dot) return pixels;

        for (int distance = 4; distance <= 12; distance++)
        {
            pixels[center * size + center - distance] = mint;
            pixels[center * size + center + distance] = mint;
            pixels[(center - distance) * size + center] = mint;
            pixels[(center + distance) * size + center] = mint;
        }
        return pixels;
    }
}
