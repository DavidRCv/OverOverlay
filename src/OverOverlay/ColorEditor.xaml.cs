using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace OverOverlay;

internal static class Ink
{
    public static readonly (string Name, string Hex)[] Presets =
    [
        ("Mint", "46FFBC"), ("Lime", "B1FF47"), ("Yellow", "FFF34A"), ("Amber", "FFBB48"),
        ("Orange", "FF7B30"), ("Scarlet", "FF3636"), ("Rose", "FF577A"), ("Pink", "FF6BD6"),
        ("Orchid", "C679FF"), ("Violet", "885BFF"),
        ("Ice", "B3F6FF"), ("Cyan", "00EDFF"), ("Sky", "60C5FF"), ("Blue", "4285FF"),
        ("Teal", "00AE9C"), ("Green", "25D845"), ("White", "FFFFFF"), ("Silver", "C2CDDE"),
        ("Slate", "74869F"), ("Black", "000000")
    ];

    public static bool Parse(string text, out Color color)
    {
        color = default;
        var digits = text.StartsWith('#') ? text[1..] : text;
        if (digits.Length != 6 || !int.TryParse(digits, NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture, out int value)) return false;
        color = Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
        return true;
    }

    public static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
    public static int Pixel(Color c, double opacity) =>
        ((int)Math.Round(opacity * 255 / 100) << 24) | (c.R << 16) | (c.G << 8) | c.B;

    public static Color FromHsv(double hue, double saturation, double value)
    {
        byte Channel(double offset)
        {
            double k = (offset + hue / 60) % 6;
            double factor = Math.Clamp(Math.Min(k, 4 - k), 0, 1);
            return (byte)Math.Round(255 * value * (1 - saturation * factor));
        }
        return Color.FromRgb(Channel(5), Channel(3), Channel(1));
    }
}

public partial class ColorEditor : Window
{
    private bool updating;
    private double saturation, brightness;
    internal Color Choice { get; private set; }

    private readonly Preferences options;

    internal ColorEditor(Color initial, Preferences? choices = null)
    {
        InitializeComponent();
        options = choices ?? Preferences.Default;
        Words.Set(this, options.Spanish);
        Appearance.Apply(this, options);
        SourceInitialized += (_, _) => Appearance.Apply(this, options);
        Loaded += (_, _) => UpdateColor(initial);
    }

    private void UpdateColor(Color color, TextBox? input = null, bool fromSpectrum = false)
    {
        updating = true;
        Choice = color;
        if (!fromSpectrum)
        {
            double max = Math.Max(color.R, Math.Max(color.G, color.B));
            double min = Math.Min(color.R, Math.Min(color.G, color.B));
            brightness = max / 255;
            saturation = max == 0 ? 0 : (max - min) / max;
            if (max != min) Hue.Value = System.Drawing.Color.FromArgb(color.R, color.G, color.B).GetHue();
        }
        Spectrum.Background = new SolidColorBrush(Ink.FromHsv(Hue.Value, 1, 1));
        Canvas.SetLeft(CursorRing, saturation * Spectrum.ActualWidth - 8);
        Canvas.SetTop(CursorRing, (1 - brightness) * Spectrum.ActualHeight - 8);
        Sample.Background = new SolidColorBrush(color);
        if (input != Hex) Hex.Text = Ink.Hex(color);
        if (input != Red) Red.Text = color.R.ToString();
        if (input != Green) Green.Text = color.G.ToString();
        if (input != Blue) Blue.Text = color.B.ToString();
        Validation.Text = "";
        Apply.IsEnabled = true;
        updating = false;
    }

    private void Invalid(string text)
    {
        Validation.Text = text;
        Apply.IsEnabled = false;
    }

    private void HexChanged(object sender, TextChangedEventArgs e)
    {
        if (updating) return;
        if (Ink.Parse(Hex.Text, out var color)) UpdateColor(color, Hex);
        else Invalid(options.Spanish ? "Escribe seis dígitos, por ejemplo #46FFBC." : "Enter six hex digits, for example #46FFBC.");
    }

    private void RgbChanged(object sender, TextChangedEventArgs e)
    {
        if (updating) return;
        if (byte.TryParse(Red.Text, out byte red) && byte.TryParse(Green.Text, out byte green)
            && byte.TryParse(Blue.Text, out byte blue))
            UpdateColor(Color.FromRgb(red, green, blue), (TextBox)sender);
        else Invalid(options.Spanish ? "Usa valores entre 0 y 255." : "Each channel must be between 0 and 255.");
    }

    private void Pick(object sender, MouseButtonEventArgs e)
    {
        Spectrum.CaptureMouse();
        MovePick(sender, e);
    }

    private void DropPick(object sender, MouseButtonEventArgs e)
    {
        MovePick(sender, e);
        Spectrum.ReleaseMouseCapture();
    }

    private void MovePick(object sender, MouseEventArgs e)
    {
        if (!Spectrum.IsMouseCaptured) return;
        var point = e.GetPosition(Spectrum);
        saturation = Math.Clamp(point.X / Spectrum.ActualWidth, 0, 1);
        brightness = 1 - Math.Clamp(point.Y / Spectrum.ActualHeight, 0, 1);
        UpdateColor(Ink.FromHsv(Hue.Value, saturation, brightness), fromSpectrum: true);
    }

    private void HueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!updating && IsLoaded)
            UpdateColor(Ink.FromHsv(Hue.Value, saturation, brightness), fromSpectrum: true);
    }

    private void ApplyClick(object sender, RoutedEventArgs e) => DialogResult = true;
}
