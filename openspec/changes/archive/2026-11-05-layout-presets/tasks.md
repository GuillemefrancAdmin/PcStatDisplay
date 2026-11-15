# Tasks

## 1. Presets

- [x] 1.1 Add `Layout/LayoutPresets.cs` with `LayoutPreset(Id, Name, Tooltip, Grid, Bars)` and the 10 presets from design.md, each `CardGrid` sized for its bars' grid. Verify with the new `LayoutPresetTests`:
  - unique ids and names;
  - `Normalise` reports no warning;
  - `WithBounds` leaves the grid unchanged;
  - every card fits;
  - every reading is known.

## 2. Menu

- [x] 2.1 `MainWindow`: add a "Layout presets" submenu after Blank canvas in `FillCanvasMenu`, with one item per preset (tooltip). Clicking an item calls `EditLayout(preset.Grid, preset.Bars)` and logs the preset name. The submenu is disabled while locked. Verify with `LayoutEditingTests`:
  - 10 items, in order;
  - AI server applies its cards and bars;
  - after lock and restart, it is kept;
  - the items are disabled while locked.

## 3. Readability

- [x] 3.1 `PanelLayoutRenderTests`: add the cases `max/preset-<id>` and `missing/preset-<id>` (unlocked and locked). Adjust any placement the checks reject, keeping the preset's focus, and update design.md if a placement changes. Verify that `dotnet test PcStatDisplay.sln` passes.

## 4. Docs

- [x] 4.1 README "Building your layout": list the 10 presets with their one-line purpose. Note that a preset replaces the current layout and is saved on lock. Regenerate `docs/panel.png` if the default render changed. Verify that the text matches the spec.

## 5. Integration check

- [ ] 5.1 On the bar screen:
  1. apply each preset and check that it is readable from 1 m;
  2. lock and restart on one preset;
  3. check that the presets are disabled while locked.
