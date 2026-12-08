# OverOverlay

OverOverlay is a planned free Windows utility for drawing a custom crosshair and displaying it on a chosen monitor. Its first release is designed around a short workflow. Draw on a transparent pixel grid, preview the crosshair at actual size, save it locally, and show or hide it from the system tray.

## Project status

The project is in planning. This repository contains the product scope, proposed architecture, and verification plan for the first build. The first milestone is a Windows prototype that displays a fixed crosshair over windowed and borderless test surfaces while the active app keeps focus and receives input.

## First release

- Draw and erase pixels, set their color and opacity, undo strokes, and preview the result at actual size.
- Save and reopen crosshairs locally, then display the selected crosshair on a chosen monitor.
- Run as a standard Windows application. Start with the overlay hidden and use the notification-area menu to open the editor, show or hide the overlay, or exit.

The initial display targets are centered windowed apps and borderless apps. Game support depends on both the observed display behavior and the publisher's rules for the intended use.

## Repository guide

| File | What it covers |
| --- | --- |
| [Architecture](docs/architecture.md) | The proposed Windows stack, module boundaries, and criteria for reconsidering the overlay implementation. |
| [Roadmap](docs/roadmap.md) | The first implementation milestone, release acceptance checks, and the conditions for adding per-app visibility. |
| [Agent handoff](AGENTS.md) | Where to resume work and what evidence to record. |

OverOverlay takes inspiration from desktop crosshair utilities such as HudSight. Project licensing is pending.
