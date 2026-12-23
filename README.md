# OverOverlay

OverOverlay is a Windows pixel editor and passive crosshair overlay. Draw on a transparent grid, see the draft at actual size, and send a saved PNG to the center of a monitor. The overlay always starts hidden.

## Start

Extract the entire Windows x64 package and run `OverOverlay.exe` from the extracted folder. The self-contained package includes its .NET desktop runtime. To run from source on Windows, install a compatible SDK and the .NET 10 desktop runtime.

```powershell
dotnet run --project src/OverOverlay -c Release
```

Choose **New** for a 31 × 31 canvas or **Import** for one or more square PNGs up to 128 × 128. The first library includes Kestrel and three test patterns. Imported designs are copied into `%LOCALAPPDATA%\OverOverlay\Designs`. Import skips existing names. Change the name in the editor before saving to keep the previous version.

## Preview and adjust

Pick a design from **Library**. The star pins it to the top. Switch the preview between a landscape, dark and light backgrounds. The 1× / 4× button magnifies only the preview.

**Quick adjustments** remember scale (25–400%), opacity (1–100%) and position (±100 physical pixels per axis) separately for each design. Choose Original, Solid, Horizontal, Vertical, Diagonal or Radial in **Color mask**. Click either endpoint to change a gradient. Adjustments update a visible overlay without changing the source PNG. **Reset** keeps the favorite and shortcut.

**Export** saves a local PNG with the display size, opacity and mask applied. Screen position and preview backgrounds are excluded. **Details** shows the file information and lets you bind a shortcut to select that design while keeping the current visibility. A switch shortcut leaves unsaved edits alone.

## Draw and display

- Open **Edit** or start a new drawing. Choose one of 20 colors, or select **Edit** to use the hue strip and color field, a six-digit hex value or RGB channels. **Opacity** changes the next strokes. The light background switch affects only the preview.
- Drag to draw, right-drag to erase, or choose **Erase**. With the grid focused, move with the arrow keys and use Space or Delete. **Ctrl+Z** undoes a stroke.
- Choose a monitor from the preview screen and select **Save and show**. **Ctrl+S** saves and refreshes a visible overlay. The preview follows the draft immediately. Showing the crosshair always uses the saved image.
- **F3** shows or hides the crosshair while the app is running, including while minimized. Open **Settings** to change it or choose **Hold** to show the crosshair only while pressing the shortcut. Press a single function key, letter, digit or navigation key, optionally with Ctrl, Alt or Shift. Esc cancels and Backspace clears. Windows reserves some combinations. Choose a key you can spare because global shortcuts intercept it in other apps too.
- In **Settings**, choose English or Spanish, dark or light appearance and optional Windows accent colors. **Minimize to tray** starts on. **Close to tray** starts off. When enabled, closing hides the window and preserves the draft. Restore from the tray or relaunch the app. **Ctrl+M** opens the tray menu. **Exit** quits after resolving unsaved changes.
- If the selected display disappears, select a valid monitor and show the image again. Moving a game window does not move the overlay.

## Build and verify

From the project root in PowerShell on Windows, run the following commands.

```powershell
dotnet run --project tests/EditorChecks -c Release
dotnet run --project tests/EditorChecks -c Release -- --desktop --cycles
dotnet run --project tests/Probe -c Release -- --check
dotnet run --project tests/Probe -c Release
./package.ps1
```

EditorChecks uses a temporary library and renders offscreen. Close other OverOverlay instances before the desktop checks. The tests temporarily register shortcuts and compare the real marker with a 31 × 31 screen sample. Only the synthetic drawing and editor renders are saved. The cycle test reports process measurements from the test host, including warm-up and four batches of 50 cycles.

The independent probe counts mint pixels for the original **Cross**, **Single pixel** and **2 x 2 square** patterns. Use **Show in 10 s** to test keyboard focus. **F2** toggles the probe border, **F3** offsets the probe if the overlay shortcut is cleared or rebound, and **Esc** exits the probe. It keeps no screenshot.

The packaging script creates `artifacts/OverOverlay-win-x64.zip` and prints its SHA-256 digest. Extract into an empty folder. Set the process environment variable `OVEROVERLAY_CHECK_PACKAGE` to that extracted folder containing `OverOverlay.dll` to run EditorChecks against that build.

[Architecture](docs/architecture.md) covers placement and saved state. The [roadmap](docs/roadmap.md) records verification and remaining work. The [Krita master](src/OverOverlay/Assets/OverOverlay.kra) contains six editable vector layers.

Game compatibility and permission depend on the publisher and display mode. Project licensing is pending.
