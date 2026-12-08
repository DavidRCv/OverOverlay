# Roadmap

## 1. Prove the overlay and tray

This is the next implementation milestone. Use a fixed transparent bitmap and a known center marker. Start with a standard Windows account on Windows 11 x64 as the first verification target.

- Compare placement against the marker on a centered ordinary window and a borderless test surface. Include a one-pixel design so a placement or scaling error is visible. Record physical resolution and scaling. Repeat on a second display with different scaling when available.
- Click through an opaque part of the crosshair and type into the active test window. Confirm that showing the overlay leaves that window focused and able to receive input.
- Minimize the settings window and verify its running taskbar button disappears. Restore it through the tray, toggle visibility, and exit. Confirm the icon and crosshair clear on exit. Include keyboard operation through the tray overflow.

**Finish condition.** Record a pass or a reproducible failure for placement, input, and tray behavior on the tested Windows setup. Resolve failures in the supported setup before starting the editor milestone. Record untested display configurations separately.

## 2. Connect the editor to the overlay

Add a transparent pixel grid, pencil, eraser, color and opacity, undo, and a preview at actual size. Persist locally saved crosshairs and use the selected image directly for the overlay.

**Finish condition.** From a packaged build, draw a crosshair, erase and undo a stroke, save it, exit, restart, and reopen it. Show the same image on the selected monitor. Repeat the overlay and tray checks on that build. This editor-to-tray workflow is the core release milestone.

## 3. Evaluate per-app visibility

Observe a manual session that switches from a target window to two unrelated windows and back. Record each manual show or hide action. If repeat switching interrupts the workflow, prototype an opt-in allowlist tied to the foreground application's executable path. Keep the crosshair hidden when the match is unknown, a selected app is missing, or the user has manually hidden it. Use two executables with the same name in different folders to check the matching rule. Revisit blocklists only if users need the overlay across enough apps that maintaining an allowlist becomes a burden.

Evaluate animations, vector layers, online sharing, and additional display modes after the core release milestone. Keep game compatibility records tied to the tested title and display mode. Start with ordinary desktop test windows and follow the publisher's rules for any subsequent game testing.

## Evidence to carry forward

Record the revision or package, the user action, the expected and observed result, the Windows and display setup, and the next check. For each failure, take the smallest action that can confirm the likely cause, then rerun the affected check. If a later milestone merits independent review, freeze the candidate and the initial findings, give the reviewer a concrete acceptance question, and reproduce any finding that changes the release decision.
