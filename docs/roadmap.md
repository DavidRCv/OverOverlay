# Roadmap

**Waves 1–4 are implemented.** The Windows x64 candidate passed the developer checks below. Waves 1–4 cover the first release. App matching is a separate decision. The [architecture](architecture.md) defines the pixel coordinates and the behavior of each command.

## Wave 1. Prove the overlay and tray

Start on Windows 11 x64 as a standard user. Confirm the .NET 10 SDK with `dotnet --list-sdks` and build a minimal window, tray menu and fixed transparent bitmap. Use ordinary desktop test surfaces in a separate process. Leave the editor for Wave 2.

| Check | Evidence required |
| --- | --- |
| Placement | Compare a single pixel and a 2 × 2 square against independently marked center pixels on a centered window and a borderless surface. Check the [coordinate examples](architecture.md#pixel-placement) including a negative origin. Move the window off center and confirm the overlay stays on the monitor center. |
| Scaling | Inspect physical pixels at 100% and a fractional scale such as 125% where available. Check for blur, duplication and drift after a scale or resolution change. Repeat on a second monitor with different scaling when available. Separate calculated examples from observed hardware results. |
| Input and focus | With a text field active, use a delayed test show so opening a tray menu cannot mask a focus change. Verify typing continues without refocusing. Click through an opaque pixel and a clear region, then drag across the image. Verify the underlying app receives each action. Repeat after hide and show. |
| Tray | Start with the overlay hidden. Minimize the control window, check its running taskbar button disappears and recover it by keyboard through the tray, including overflow. Toggle the overlay independently. Check Alt+Tab, then exit while visible and verify the icon, overlay and process are gone. |

**Pass when** placement, scaling, input, focus and tray checks pass on the recorded setup. Record unavailable configurations as untested. A reproducible failure blocks the editor on that setup. Isolate the cause and repeat the checks before expanding scope.

## Wave 2. Get one drawing onto the screen

Use a single transparent grid, a pencil, an actual-size preview and **Save and show**. Start with one local PNG and the first test display. Draw an asymmetric mark with an empty margin and a recognizable center. Change the draft after showing it, then hide and show from the tray.

**Pass when** the preview reflects the draft, the tray restores only the saved image, and restarting hidden and reopening preserves the same dimensions, pixels, margins and anchor. Verify the on-screen result against the drawing. This catches scaling and save errors before adding more tools.

## Wave 3. Finish the editor and protect saved work

Complete opacity and color controls, monitor selection and failure recovery. Verify the existing eraser, color presets, stroke undo, center guide and library selection. Keep the grid and 1:1 preview together. Allow keyboard navigation, arrow-key movement on the grid and keyboard drawing, erasing and undo. Use the same save and display path as Wave 2.

- Draw a fast diagonal, erase part of it, undo the entire eraser stroke and inspect translucent edges on light and dark backgrounds. Reopen two different designs and check the selected image and display each time.
- Try a failed overwrite, a missing or unreadable PNG and damaged preferences. Verify that the last good files remain usable and a failed save leaves the draft available for retry. Cancel closing with a dirty draft.
- Change the display layout. If the target disappears, verify the overlay stays hidden until a valid display is selected and Show is requested. Record hardware gaps explicitly.

**Pass when** the editor, saved image, tray and actual overlay agree throughout those checks, including after a restart. A failed save must never replace a working design.

## Wave 4. Verify the package and decide what ships

Test a self-contained Windows x64 folder packaged as a ZIP. Extract to a clean location, launch as a standard user without relying on an SDK or separately installed runtime and repeat the user-facing checks on those exact files. Test focus via the real tray command, recording the shell menu separately from overlay activation. Record the package hash, revision and tested configurations. Compare idle CPU, memory and window handle counts before and after 50 hide, show and restore cycles. Investigate continuous redraws or repeatable growth before release.

Ask a first-time user to draw, preview, save, show, minimize, hide, restore and quit without opening a settings page or receiving instructions on the controls. During normal use, switch to two unrelated apps and back twice. Record unwanted visibility, manual actions and any point where the user loses track of the active design. If only a developer walkthrough is available, mark first-time usability unverified.

**Pass when** the packaged workflow succeeds, the user can tell what is visible and how to hide it, and any limits are documented. This is the core release candidate. Publication and project licensing remain owner decisions.

## Is manual visibility enough?

Keep manual control if the switching exercise is acceptable. If the same interruption recurs, identify its cause. If reaching the tray is the issue, try a user-chosen toggle shortcut first. If the issue is forgetting to hide the overlay outside one app, compare an opt-in foreground allowlist on the same sequence.

For that trial, match the selected executable by full path. Test two programs with identical filenames in different folders, a closed app and an unknown match. Hide on mismatch or uncertainty. Manual Hide wins until an explicit Show. Keep the trial only if it resolves the observed interruption without unexpected displays. Defer blocklists unless maintaining many allowed apps becomes a demonstrated problem.

Animations, vector layers, online sharing, extra rendering backends and exclusive fullscreen are outside these waves. Use a passive desktop window only. Keep observed display behavior separate from publisher permission for each title and mode. Stop if use is blocked or permission is unclear.

## Handoff and evidence

The source and packaging script on main form the current candidate. Keep machine-specific logs, package digests and local library contents out of version control.

| Scope | Evidence |
| --- | --- |
| Overlay | The independent probe verified physical placement, focus and click-through on a single primary display. The shell checks covered overflow, restore, hide, show and exit. |
| Drawing | The WPF editor tests draw an asymmetric Kestrel, compare its saved and displayed pixels, edit the draft, cycle visibility and reopen it in another process. The saved version stays independent of the draft. |
| Tools and recovery | Checks cover preset and custom color conversion, invalid values, translucent pixels against both backgrounds, fast lines, partial erasing, stroke undo, missing and damaged files, locked writes and damaged settings. Monitor loss and ambiguous identity use simulated inputs. |
| Controls | The developer walkthrough exercised typing, pointer drawing, keyboard editing, cancellation of a dirty close and the real notification-area menu. Automated tests cover F3, single-key rebinding, combinations, a registration conflict and clearing across restart. |
| Package | A clean extraction launched without elevation and loaded its own runtime. The test host loaded the extracted application DLL. After warm-up, four batches of 50 cycles showed stable managed memory and Windows object counts with no sustained idle redraw. The standalone process was measured separately. |

WPF guidance informed the color controls and display integration. The Windows automation workflow used native UI Automation for the packaged editor and shell. Systematic debugging separated screen coordinates from control-relative measurements. Verification covered the extracted files as well as the project build.

### Local workspace revision after Wave 4

Based on main at `048287c`. The primary workflow opens the saved design. Edit and Settings use separate views. Per-design adjustments and favorites are stored outside source PNGs. Export is local. English and Spanish, dark and light themes, an optional Windows accent, independent tray switches, hold mode and per-design shortcut bindings are implemented.

WPF guidance shaped the shared resources and dispatcher timers. Better Colors informed theme contrast checks. The native UI Automation workflow verified the packaged controls and the selected library without changing the saved selection. Verification Before Completion covered the self-contained executable, 73 editor checks against its extracted DLL including 200 lifecycle cycles, and 11 geometry checks. The preview and desktop pixel checks agree on the scale, gradient endpoints and offsets. Simulated hotkey messages tested switch and release handling in isolation. The real global F3 toggle was exercised on the packaged executable. The dark native caption matched the page color on the test desktop. Physical mixed-DPI and first-time user tests are still pending.

**Next verification.** Repeat the monitor checks on mixed-DPI hardware and physically disconnect the target. Confirm it remains hidden until reselected and explicitly shown. Have a first-time user complete the drawing and app-switching exercise above. First-time usability, fractional scaling, physical multi-monitor behavior and game-specific compatibility are unverified. Manual visibility now includes a configurable shortcut. Automatic app matching remains undecided.
