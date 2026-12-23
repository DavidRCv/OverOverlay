using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace OverOverlay;

internal sealed class OverlayWindow : Window
{
    private const int GwlExStyle = -20;
    private const int Transparent = 0x20, ToolWindow = 0x80, NoActivate = 0x08000000;
    private const uint SwpNoActivate = 0x10;
    private static readonly IntPtr TopmostHandle = new(-1);
    private readonly Image image = new() { Stretch = Stretch.Fill };
    private readonly IntPtr handle;
    private int size;

    internal OverlayWindow()
    {
        Title = "OverOverlay marker";
        ShowActivated = false;
        ShowInTaskbar = false;
        AllowsTransparency = true;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Brushes.Transparent;
        Focusable = false;
        IsHitTestVisible = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Width = Height = 1;
        Left = Top = 0;
        Content = image;
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);

        // WPF hit testing alone cannot pass clicks to a different process.
        handle = new WindowInteropHelper(this).EnsureHandle();
        int style = GetWindowLongW(handle, GwlExStyle);
        if (style == 0 || SetWindowLongW(handle, GwlExStyle,
                style | Transparent | ToolWindow | NoActivate) == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    internal void Present(BitmapSource bitmap, MonitorTarget screen, Adjustments settings)
    {
        // A native 1 x 1 WPF window can stretch to 2 x 2. Pad only the presentation.
        if (bitmap.PixelWidth == 1)
        {
            int[] padded = new int[9];
            bitmap.CopyPixels(padded, 4, 4);
            bitmap = Design.Bitmap(3, padded);
        }
        size = bitmap.PixelWidth;
        image.Source = bitmap;
        Place(screen, settings);
        if (!IsVisible) Show();
        Place(screen, settings);
    }

    private void Place(MonitorTarget screen, Adjustments settings)
    {
        var origin = Marker.Origin(screen.Bounds, size);
        origin.Offset(settings.X, settings.Y);
        // Set the native rectangle in physical pixels, independently of editor scaling.
        if (!SetWindowPos(handle, TopmostHandle, origin.X, origin.Y, size, size, SwpNoActivate))
            throw new Win32Exception(Marshal.GetLastWin32Error());
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLongW(IntPtr hwnd, int index);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLongW(IntPtr hwnd, int index, int value);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after,
        int x, int y, int width, int height, uint flags);
}
