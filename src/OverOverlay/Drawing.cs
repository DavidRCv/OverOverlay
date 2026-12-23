using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows.Media.Imaging;

namespace OverOverlay;

internal sealed class Drawing : INotifyPropertyChanged
{
    private readonly List<int[]> undo = [];
    private int[] pixels = [];
    private int[] original = [];
    private int[]? before;
    private string name = "";
    public Design? Saved { get; private set; }
    public int Size { get; private set; }
    public BitmapSource Preview { get; private set; } = null!;
    public string Dimensions => $"{Size} × {Size} px";
    public bool CanUndo => undo.Count > 0;
    public bool HasInk => pixels.Any(p => (p >>> 24) != 0);
    public bool Dirty => !pixels.SequenceEqual(original) || Name != (Saved?.Name ?? "");
    public string State => Dirty ? "Unsaved changes" : Saved == null ? "New drawing" : "Saved";
    public string Name
    {
        get => name;
        set { name = value; Notify(); }
    }
    public event PropertyChangedEventHandler? PropertyChanged;

    public Drawing() => Reset(null);

    public void Reset(Design? design)
    {
        Saved = design;
        name = design?.Name ?? "";
        Size = design?.Image.PixelWidth ?? 31;
        pixels = new int[Size * Size];
        design?.Image.CopyPixels(pixels, Size * 4, 0);
        original = (int[])pixels.Clone();
        before = null;
        undo.Clear();
        Update();
    }

    public void Line(int x, int y, int endX, int endY, int ink)
    {
        int steps = Math.Max(Math.Abs(endX - x), Math.Abs(endY - y));
        bool changed = false;
        for (int i = 0; i <= steps; i++)
        {
            double t = steps == 0 ? 0 : (double)i / steps;
            int column = x + (int)Math.Round((endX - x) * t);
            int row = y + (int)Math.Round((endY - y) * t);
            if (column < 0 || column >= Size || row < 0 || row >= Size) continue;
            int index = row * Size + column;
            if (pixels[index] == ink) continue;
            before ??= (int[])pixels.Clone();
            pixels[index] = ink;
            changed = true;
        }
        if (changed) Update();
    }

    public void EndStroke()
    {
        if (before == null) return;
        if (undo.Count == 64) undo.RemoveAt(0);
        undo.Add(before);
        before = null;
        Notify();
    }

    public void Undo()
    {
        EndStroke();
        if (!CanUndo) return;
        pixels = undo[^1];
        undo.RemoveAt(undo.Count - 1);
        Update();
    }

    public Design Save(Library library)
    {
        EndStroke();
        var result = library.Save(new(Name.Trim(), Preview),
            Saved != null && StringComparer.OrdinalIgnoreCase.Equals(Name.Trim(), Saved.Name));
        Saved = result;
        name = result.Name;
        original = (int[])pixels.Clone();
        Notify();
        return result;
    }

    private void Update()
    {
        Preview = Design.Bitmap(Size, pixels);
        Notify();
    }

    private void Notify() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));
}
