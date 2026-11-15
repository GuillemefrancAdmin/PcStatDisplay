# Tasks

## 1. Layout: size and turn

- [x] 1.1 Add `PanelTurn`, `PanelFit` and `PanelLayout.Fit(monitor, turnLeft)` (landscape/portrait scale, rounding clamped to the monitor); verify with new tests in `tests/PcStatDisplay.Tests/PanelLayoutTests.cs`: 1280×400 → 1280×400 none, 1920×1080 → 1920×600, 2560×1440 → 2560×800, 400×1280 → 400×1280 clockwise, 1080×1920 → 600×1920, `turnLeft` → counter-clockwise, size never larger than the monitor
- [x] 1.2 Extend `LayoutResult` with `Width`, `Height`, `Turn`; fit every branch of `Resolve` to its monitor (drop monitor, assigned, automatic target), keep the primary fallback at 1280×400 none; `Target()` also finds 400×1280; `MonitorUnder`/`IsVisibleOn` take the size; verify existing `PanelLayoutTests` still pass and new tests cover: automatic picks a 400×1280 monitor turned, fallback unscaled, assigned 1920×1080 fitted, dragged position fitted to its drop monitor
- [x] 1.3 Add `PortraitTurnLeft` to `PanelSettings` (default false); verify with `PanelSettingsTests`: round trip keeps it, and a JSON file without the property loads with it false and the rest of the layout intact

## 2. Window

- [x] 2.1 `MonitorPlacement.PlaceAt` and `KeepPanelSize` take width and height; `MainWindow.ApplyLayout` places the window at the layout's size, stores it, and sets `Panel.LayoutTransform` (90°, −90° or none); drag keeps the stored size on DPI change; the drop applies the layout; `PanelMonitor()` and the drag use the real size; verify the solution builds and `dotnet test PcStatDisplay.sln` passes
- [x] 2.2 Add the "Turn panel left on portrait screens" check item after "Rotate screen" (saved, synced on open, re-applies the layout, not tied to the lock); update the `MainWindow` class summary; verify it builds and the item's state round-trips through `panel-settings.json` by running the panel once

## 3. Docs

- [x] 3.1 Update `README.md`: menu table row for the new item, **Move to monitor** row (fits the panel to the monitor, turns it on portrait screens), Automatic finding a 400×1280 screen; verify the text matches the behaviour in the specs

## 4. Integration check

- [ ] 4.1 Build and run the panel: assign it to the 400×1280 bar screen (picture turned, covers it), toggle the new item (turns the other way), assign it to a 1920×1080 monitor (1920×600 at the top-left), drag it between monitors (keeps size while dragged, fits on drop), rotate a monitor with "Rotate screen" while the panel is on it (re-fits), restart the panel (layout and check item restored)

## Workflow follow-up

- Archive `add-monitor-identify` and `add-display-rotation` before this change: all three modify the "Right-click menu" requirement.
