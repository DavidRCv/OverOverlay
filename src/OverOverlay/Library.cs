using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OverOverlay;

internal sealed record Design(string Name, BitmapSource Image)
{
    public static BitmapSource Bitmap(int size, int[] pixels)
    {
        var image = BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgra32, null, pixels, size * 4);
        image.Freeze();
        return image;
    }
}

internal sealed class Library(string directory)
{
    private string SelectionFile => Path.Combine(directory, "selection.json");
    public List<Design> Items { get; } = [];
    public List<string> Unreadable { get; } = [];

    public static bool FileError(Exception e) => e is IOException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException or FormatException or InvalidDataException
        or System.Runtime.InteropServices.COMException;

    public Design? Load()
    {
        Directory.CreateDirectory(directory);
        Items.Clear();
        Unreadable.Clear();
        foreach (var file in Directory.GetFiles(directory, "*.png").Order(StringComparer.OrdinalIgnoreCase))
        {
            try { Items.Add(Read(file)); }
            catch (Exception e) when (FileError(e)) { Unreadable.Add(Path.GetFileName(file)); }
        }
        if (File.Exists(SelectionFile))
        {
            try
            {
                var name = JsonSerializer.Deserialize<string>(File.ReadAllText(SelectionFile));
                return Items.Find(item => item.Name == name) ?? Items.FirstOrDefault();
            }
            catch (Exception e) when (FileError(e) || e is JsonException) { }
        }
        return Items.FirstOrDefault();
    }

    public void Remember(Design design) =>
        Commit(SelectionFile, true, stream => JsonSerializer.Serialize(stream, design.Name));

    private string OptionsFile => Path.Combine(directory, "options.json");

    public Preferences ReadOptions()
    {
        if (!File.Exists(OptionsFile)) return Preferences.Default;
        try { return JsonSerializer.Deserialize<Preferences>(File.ReadAllText(OptionsFile)) ?? Preferences.Default; }
        catch (Exception e) when (FileError(e) || e is JsonException) { return Preferences.Default; }
    }

    public void WriteOptions(Preferences settings) =>
        Commit(OptionsFile, true, stream => JsonSerializer.Serialize(stream, settings));

    private string ProfilesFile => Path.Combine(directory, "adjustments.json");

    public Dictionary<string, Adjustments> ReadProfiles()
    {
        var result = new Dictionary<string, Adjustments>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(ProfilesFile)) return result;
        try
        {
            var entries = JsonSerializer.Deserialize<Dictionary<string, Adjustments>>(File.ReadAllText(ProfilesFile));
            if (entries != null)
                foreach (var (name, item) in entries)
                    if (item != null) result[name] = item.Normalize();
        }
        catch (Exception e) when (FileError(e) || e is JsonException) { }
        return result;
    }

    public void WriteProfiles(Dictionary<string, Adjustments> profiles) =>
        Commit(ProfilesFile, true, stream => JsonSerializer.Serialize(stream, profiles));

    public DateTime Modified(Design design) =>
        File.GetLastWriteTime(Path.Combine(directory, design.Name + ".png"));

    public void Export(BitmapSource image, string path)
    {
        if (string.Equals(Path.GetFullPath(directory), Path.GetDirectoryName(Path.GetFullPath(path)),
            StringComparison.OrdinalIgnoreCase))
            throw new IOException("Choose a folder outside the design library.");
        Commit(path, true, stream => Encode(image, stream));
    }

    private static Design Read(string file)
    {
        using var stream = File.OpenRead(file);
        return Decode(Path.GetFileNameWithoutExtension(file), stream);
    }

    private static Design Decode(string name, Stream stream)
    {
        var png = new PngBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnDemand);
        var frame = png.Frames[0];
        int size = frame.PixelWidth;
        if (size != frame.PixelHeight || size is < 1 or > 128)
            throw new InvalidDataException("Choose a square PNG up to 128 × 128 pixels.");
        BitmapSource source = frame.Format == PixelFormats.Bgra32 ? frame :
            new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var pixels = new int[size * size];
        source.CopyPixels(pixels, size * 4, 0);
        return new(name, Design.Bitmap(size, pixels));
    }

    public Design Seed(Stream starter)
    {
        foreach (var pattern in Enum.GetValues<Pattern>())
        {
            string name = pattern switch
            {
                Pattern.Dot => "Single pixel", Pattern.Square => "2 x 2 square", _ => "Cross"
            };
            Save(new(name, Design.Bitmap(Marker.Size(pattern), Marker.Pixels(pattern))), false);
        }
        return Save(Decode("Kestrel", starter), false);
    }

    public Design Open(Design selected) => Read(Path.Combine(directory, selected.Name + ".png"));

    public Design Import(string source)
    {
        using var file = File.OpenRead(source);
        var design = Decode(Path.GetFileNameWithoutExtension(source), file);
        file.Position = 0;
        return Store(design, false, stream => file.CopyTo(stream));
    }

    public Design Save(Design design, bool replace) =>
        Store(design, replace, stream => Encode(design.Image, stream));

    private static void Encode(BitmapSource image, Stream stream)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        encoder.Save(stream);
    }

    private Design Store(Design design, bool replace, Action<Stream> write)
    {
        string name = design.Name;
        if (string.IsNullOrWhiteSpace(name) || name != name.Trim() || name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new InvalidDataException("Choose a valid file name without a trailing period.");
        string path = Path.Combine(directory, name + ".png");
        if (!replace && File.Exists(path))
            throw new IOException($"“{name}” already exists. Choose another name.");
        Directory.CreateDirectory(directory);
        Commit(path, replace, write);
        Items.RemoveAll(item => StringComparer.OrdinalIgnoreCase.Equals(item.Name, name));
        Items.Insert(0, design);
        return design;
    }

    private static void Commit(string path, bool replace, Action<Stream> write)
    {
        string temp = Path.Combine(Path.GetDirectoryName(path)!, Path.GetRandomFileName());
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                write(stream);
                stream.Flush(true);
            }
            File.Move(temp, path, replace);
        }
        finally { File.Delete(temp); }
    }
}
