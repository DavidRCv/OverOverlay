# Architecture

## Windows desktop application

The app uses one C# Windows desktop app targeting `net10.0-windows`. It uses WPF for the editor and overlay window, Windows Forms `NotifyIcon` for the tray, and a small amount of Win32 interop for the overlay. [Wave 1](roadmap.md#wave-1-prove-the-overlay-and-tray) validated the window on the recorded desktop. See the [current test results](roadmap.md#handoff-and-evidence) for its verified scope.

WPF provides the editor controls, bitmap updates and PNG encoding. The main risk is mapping its scaled layout onto a physical pixel grid. A Windows Forms editor could share the tray toolkit, but would still need the same display and input checks. Moving the entire app to native Win32 would also change the editor and file handling without first isolating a problem there. Keep the decision about the overlay window separate from the editor.

Use one application lifetime and group code by feature. Start with platform libraries. A service process, database, plug-in system and separate projects for each layer would add work to the first drawing without solving a known problem.

## What owns each decision

| Area | Responsibility |
| --- | --- |
| Editor | Own the draft pixels and stroke history. Show a magnified grid with a center guide and a separate 1:1 preview. Keep guides and the transparency background out of the image. |
| Application and tray | Own the selected saved image, selected monitor and visibility. Send editor and tray actions through the same state changes. Reflect the actual result in both places. |
| Overlay | Present a supplied snapshot on the requested monitor. Own all physical placement, display changes, native window flags and cleanup. Report a failed show to the application. |
| Storage | Keep each design as a transparent PNG in per-user application data. Store only preferences such as the last selection in JSON. A damaged settings file must leave saved designs accessible. |

### Editor implementation

`Drawing` holds the mutable draft and the last frozen saved image. `PixelGrid` maps pointer or keyboard input to cells, joins samples along a stroke and draws the guides separately. Preview and overlay each use a physical pixel per image pixel. Only the overlay pads a 1 × 1 source to a transparent 3 × 3 surface to avoid the minimum WPF window size.

`Library` reads square PNGs up to 128 pixels per side into straight-alpha BGRA. It copies imports without re-encoding and never replaces a same-name import. Changing a design name saves a copy. A new library starts with the editor-drawn Kestrel and the three probe patterns. Selection and options are separate local JSON files. Missing or damaged settings do not prevent opening valid PNGs.

`ControlWindow` shares the saved snapshot and visibility commands with the tray. The first target is the primary monitor. A saved monitor is matched by its device interface when available, falling back to the Windows screen name. The selector uses current screen bounds for placement. A missing or ambiguous match hides the overlay and blocks showing it until the user reselects a display.

The preset palette and the HSV, RGB and hex controls produce a single color. Opacity converts to an 8-bit alpha value at the drawing boundary. The color editor applies only on confirmation.

The window registers one Windows visibility hotkey and optional per-design shortcuts with key repeat disabled. F3 is the first-run default. A cleared shortcut is stored explicitly. When rebinding, the window tries the requested key before releasing its current binding. The shortcut and tray call the same visibility method. Hold mode checks only the bound keys while a hold is in progress. It stops on release or hide. There is no global keyboard hook.

### Preview, display and appearance

The home view, editor and settings share one window and one active design. The editor previews the draft at native resolution. The home view, overlay and local export use the same adjusted saved image. A per-design record in `adjustments.json` contains display size, alpha, offsets, tint, pinned state and an optional switch shortcut. The saved PNG remains the source. Scale uses nearest-neighbor enlargement and preserves isolated dots on reduction. Gradient endpoints span the painted bounds, independent of canvas placement. Only screen placement includes the two offsets.

WPF dynamic resources coordinate dark and light colors, optional Windows accent and localized text. DWM colors the native caption where supported. The notification menu gets the same color roles. The scene is a static WPF drawing confined to preview. The display identifier is used for local matching and only its friendly label is rendered.

### From draft to display

Use one pixel grid as the source for editing, preview and PNG output. Preserve the entire canvas, including empty margins. Erasing an edge pixel must leave the remaining pixels in place. Keep straight-alpha color values in the saved image and handle any premultiplication at the display boundary. Check translucent colors on both light and dark backgrounds.

| Action | Target behavior |
| --- | --- |
| Start | Open the saved preview with the overlay hidden, even after a visible session. |
| Edit | Change the draft and preview. The displayed design keeps its saved pixels. |
| Save | Write a temporary PNG in the same directory, then replace the destination atomically. Refresh a visible design on success. Stay hidden if hidden. On write failure, keep the draft, prior save and current display intact. |
| Save and show | Save first, then present the saved snapshot. If display fails, report that the file was saved and keep the overlay hidden. |
| Open a design | Resolve unsaved changes first. On a successful switch, hide the previous design and select the new one for editing and tray use. Leave the prior selection intact if opening fails. |
| Show or hide | Show the selected saved image or hide it without changing the draft. Disable Show when there is no usable selection. |
| Minimize or restore | Minimize normally or hide to the tray according to preferences. Restore through **Open OverOverlay**. Leave overlay visibility unchanged. |
| Close or tray Exit | Close can optionally hide to the tray. Tray Exit requests shutdown. Before losing a draft on close or switch, offer Save, Discard and Cancel. Cancellation or a failed save keeps the draft open. |

## Pixel placement

Anchor the full canvas to the selected monitor's full bounds in physical desktop pixels. Ignore the taskbar work area, window position and painted bounding box. A moved window can leave the crosshair behind. Window tracking is outside the first release.

For each axis, use `origin + floor((displayPixels - canvasPixels) / 2)`. Round the difference once, then add the signed monitor origin. Match parity for exact geometric centering. When parity differs, prefer a crisp image with a half-pixel bias toward the top or left. Apply optional scale before centering and add integer pixel offsets after centering.

| Display bounds (origin, size) | Canvas | Expected top-left pixel, zero-based |
| --- | --- | --- |
| (0, 0), 1920 × 1080 | 1 × 1 | (959, 539) |
| (0, 0), 1920 × 1080 | 2 × 2 | (959, 539), covering all four central pixels |
| (0, 0), 1921 × 1081 | 1 × 1 | (960, 540) |
| (−1920, 0), 1920 × 1080 | 31 × 31 | (−976, 524) |

Use per-monitor DPI awareness from startup. Scale editor controls normally. In the 1:1 preview and overlay, one image pixel occupies one physical pixel even at fractional Windows scaling. Recompute on monitor, resolution and DPI changes. If the selected display disappears or becomes ambiguous, hide the overlay, explain why and require a valid selection and explicit Show.

## Passive Windows surface

Use a small, borderless, transparent, topmost window sized to the image. Keep it out of the taskbar and Alt+Tab. Set `ShowActivated=false` before first display. Check the layered window's native handle and use `WS_EX_TRANSPARENT` for mouse pass-through across painted pixels, `WS_EX_NOACTIVATE` for activation behavior and `SWP_NOACTIVATE` when repositioning. WPF hit testing alone cannot demonstrate delivery to another app. Update on image, visibility or display changes. A static image needs no application frame loop.

If an input, focus or pixel test fails, reproduce it and check the handle flags, DPI context and actual window bounds. If WPF presentation causes the failure, try a small native layered window with `UpdateLayeredWindow` in the same process. Feed it the identical snapshot and repeat the failed test and the rest of Wave 1. Keep the simpler passing implementation. If neither passes, stop and document the limitation.

## Platform references

- [Supported .NET releases](https://learn.microsoft.com/en-us/dotnet/core/releases-and-support) · [SDK detection](https://learn.microsoft.com/en-us/dotnet/core/install/how-to-detect-installed-versions) · [Deployment options](https://learn.microsoft.com/en-us/dotnet/core/deploying/)
- [WPF bitmap](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.writeablebitmap?view=windowsdesktop-10.0) · [PNG encoder](https://learn.microsoft.com/en-us/dotnet/api/system.windows.media.imaging.pngbitmapencoder?view=windowsdesktop-10.0) · [JSON settings](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/overview) · [NotifyIcon](https://learn.microsoft.com/en-us/dotnet/api/system.windows.forms.notifyicon?view=windowsdesktop-10.0)
- [High DPI](https://learn.microsoft.com/en-us/windows/win32/hidpi/high-dpi-desktop-application-development-on-windows) · [First activation](https://learn.microsoft.com/en-us/dotnet/api/system.windows.window.showactivated?view=windowsdesktop-10.0) · [Window handle](https://learn.microsoft.com/en-us/dotnet/api/system.windows.interop.windowinterophelper?view=windowsdesktop-10.0)
- [Layered window hit testing](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows) · [Extended styles](https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles) · [Positioning](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setwindowpos) · [Native fallback](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-updatelayeredwindow) · [Alpha blending](https://learn.microsoft.com/en-us/windows/win32/api/wingdi/ns-wingdi-blendfunction)
