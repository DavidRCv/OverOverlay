using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace OverOverlay;

public sealed class PixelGrid : FrameworkElement
{
    private static readonly Brush Paper = new SolidColorBrush(Color.FromRgb(24, 33, 46));
    private static readonly Pen Rule = new(new SolidColorBrush(Color.FromRgb(44, 56, 71)), 1);
    private static readonly Pen Guide = new(new SolidColorBrush(Color.FromRgb(77, 110, 123)), 1);
    private static readonly Pen CursorPen = new(Brushes.White, 1);
    private int x, y, strokeInk;
    private Drawing Model => (Drawing)DataContext;
    internal int Ink { get; set; } = unchecked((int)0xFF46FFBC);

    public PixelGrid()
    {
        Focusable = true;
        Cursor = Cursors.Cross;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is Drawing old) old.PropertyChanged -= Refresh;
            if (e.NewValue is Drawing next) next.PropertyChanged += Refresh;
        };
    }

    private void Refresh(object? sender, EventArgs e)
    {
        x = Math.Clamp(x, 0, Model.Size - 1);
        y = Math.Clamp(y, 0, Model.Size - 1);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (DataContext == null) return;
        var bounds = new Rect(RenderSize);
        dc.DrawRectangle(Paper, null, bounds);
        int size = Model.Size;
        double cell = ActualWidth / size;
        dc.DrawImage(Model.Preview, bounds);
        for (int i = 0; i <= size; i++)
        {
            bool center = i == size / 2 || i == (size + 1) / 2;
            if (cell < 5 && !center) continue;
            double position = i * cell;
            var pen = center ? Guide : Rule;
            dc.DrawLine(pen, new(position, 0), new(position, ActualHeight));
            dc.DrawLine(pen, new(0, position), new(ActualWidth, position));
        }
        if (IsKeyboardFocused && !IsMouseCaptured)
            dc.DrawRectangle(null, CursorPen, new(x * cell, y * cell, cell, cell));
    }

    internal void DrawAt(Point point, bool start)
    {
        int column = Math.Clamp((int)(point.X * Model.Size / ActualWidth), 0, Model.Size - 1);
        int row = Math.Clamp((int)(point.Y * Model.Size / ActualHeight), 0, Model.Size - 1);
        Model.Line(start ? column : x, start ? row : y, column, row, strokeInk);
        (x, y) = (column, row);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        if (IsMouseCaptured || e.ChangedButton is not (MouseButton.Left or MouseButton.Right)) return;
        Focus();
        if (!CaptureMouse()) return;
        BeginStroke(e.GetPosition(this), e.ChangedButton == MouseButton.Right);
        e.Handled = true;
    }

    internal void BeginStroke(Point point, bool erase = false)
    {
        strokeInk = erase ? 0 : Ink;
        DrawAt(point, true);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (IsMouseCaptured) DrawAt(e.GetPosition(this), false);
    }

    protected override void OnMouseUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured) return;
        DrawAt(e.GetPosition(this), false);
        ReleaseMouseCapture();
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        Model.EndStroke();
        InvalidateVisual();
    }

    protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnIsKeyboardFocusedChanged(e);
        InvalidateVisual();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsMouseCaptured) return;
        switch (e.Key)
        {
            case Key.Left: x--; break;
            case Key.Right: x++; break;
            case Key.Up: y--; break;
            case Key.Down: y++; break;
            case Key.Space:
            case Key.Delete:
                Model.Line(x, y, x, y, e.Key == Key.Delete ? 0 : Ink);
                Model.EndStroke();
                break;
            default: return;
        }
        Refresh(this, EventArgs.Empty);
        e.Handled = true;
    }
}
