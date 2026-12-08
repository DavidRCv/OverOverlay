# Architecture

## Proposed structure

Start with one Windows desktop application organized by feature. The editor, tray, overlay, and local storage have distinct responsibilities and share one application lifetime. Use C# and WPF on .NET 10 LTS for the first prototype. The overlay behavior checks in the [roadmap](roadmap.md) determine whether this stack is suitable for the first release. [Microsoft .NET support](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support)

| Area | Responsibility |
| --- | --- |
| Editor | Own the transparent pixel canvas, stroke undo, and actual-size preview. Use the same image and center anchor as the overlay. |
| Overlay | Display a small, separate window on the selected monitor. Keep the active app focused and pass pointer input through even where the crosshair is opaque. Recalculate placement when display geometry changes. |
| Tray and application lifetime | Restore the editor, show or hide the overlay, and exit. Keep the current crosshair, selected display, and visibility in one place so the editor and tray agree. |
| Local storage | Save PNG crosshairs and small JSON settings in per-user application data. Keep settings and saved crosshairs recoverable across restarts. |

## Platform building blocks

- Use WPF `WriteableBitmap` for the pixel canvas and `PngBitmapEncoder` for transparent PNG output. Use `System.Text.Json` for settings. [WPF bitmap](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.writeablebitmap?view=windowsdesktop-10.0) · [PNG encoder](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.pngbitmapencoder?view=windowsdesktop-10.0) · [JSON serialization](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview)
- Use Windows layered-window behavior for the passive overlay and `NotifyIcon` for the tray menu. Define placement in physical display pixels and verify it at different scaling levels where hardware permits. [Layered windows](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows) · [NotifyIcon](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.notifyicon?view=windowsdesktop-10.0) · [High-DPI desktop guidance](https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows)

If a repeatable positioning, focus, or input issue comes from the WPF overlay window itself, compare a small native Win32 overlay window behind the same module boundary. Keep ordinary desktop window behavior and publisher authorization as separate questions. Game-specific display compatibility requires evidence for the title, mode, and environment.
