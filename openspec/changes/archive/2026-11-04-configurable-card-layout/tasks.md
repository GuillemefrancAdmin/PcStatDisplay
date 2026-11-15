# Tasks

## 1. Layout model

- [x] 1.1 Add `src/PcStatDisplay/Layout/CardLayout.cs`:
  - `MainType`, `CardLayout`, `Default`;
  - `WithCards`, `WithType` (swap), `WithSlot` (extend);
  - `Normalise` (clamp `Cards`, fix `Order`, unknown ids → null, logged).

  Verify with new `CardLayoutTests` (default, swap, extend, normalising bad data).
- [x] 1.2 Add `PanelSettings.Layout` (default null → `CardLayout.Default`). Verify with `CardLayoutTests`:
  - a JSON round trip;
  - an old settings file without `Layout` loads with the default and keeps lock, monitor and position.
- [x] 1.3 Add `SlotGeometry.For(width)`:
  - bottom strip, and side grid when wide enough;
  - per-preset card widths, with 416/414/414 for 3 cards;
  - locked row sharing.

  Verify with `SlotGeometryTests`: 3 / 6 / 21 slots, no slot < 130 px, 2 filled of 3 → 2 × 199 px.

## 2. Catalogue and tiles

- [x] 2.1 Add `SensorCatalog`: every reading from the proposal with id, group, name, unit, accent, value function, decimals and bar spec, plus `sys.uptime` and `lmstudio.model`. Verify with `SensorCatalogTests`:
  - unique ids;
  - every numeric property of `PanelSnapshot`/`GpuReading`/`DriveReading` covered (reflection);
  - all groups non-empty.
- [x] 2.2 Add `StatTile`, generalised from `FanCard`:
  - name, value + unit, optional bar;
  - fit rule: unit to the name line, then value down to 28 px;
  - text tiles wrap to 2 lines with "…".

  Keep `FanCard` working, or point its test at `StatTile`. Verify with `StatTileTests`, and update `ControlRenderTests`.
- [x] 2.3 Add `SlotPlaceholder`: dashed outline with "Right-click to add" at 24 px. Verify it renders in the contact sheet.

## 3. Cards built from the layout

- [x] 3.1 Extract `CpuHead` (from `PanelView.xaml`) and `GpuHead` (from `GpuCard.xaml`) with no visual change. Remove the hard-coded fan strips and `GpuCardModel.CaseFanName/CaseFanRpm`. Verify with `--render`: the head area matches the current `docs/panel.png`.
- [x] 3.2 Add `MainCard`: border, head by type, divider, then tiles or placeholders from `SlotGeometry` + `CardLayout` + `Locked`, rebuilt only on layout or lock changes. Verify that the default layout locked renders like today (`--render`, compared with `docs/panel.png`).
- [x] 3.3 `PanelView`: replace the static cards with a `CardsHost` and add `Apply(CardLayout, bool locked)`. Make `--render` use the default layout locked. Verify that the existing `PanelLayoutRenderTests` pass unchanged on the default layout.

## 4. Editing and saving

- [x] 4.1 `MainWindow`:
  - rename "Lock position" to "Lock panel" (tooltip "Lock and save layout");
  - add "Layout ▸ 1 / 2 / 3 cards" (checked, disabled while locked);
  - keep `_editLayout` and call `PanelView.Apply` on every change.

  Verify by running the panel: switching presets redraws at once.
- [x] 4.2 Menus while unlocked:
  - type menu on head titles (CPU / GPU 1 / GPU 2, with swap);
  - slot menu on placeholders and tiles (groups, check marks, "Empty");
  - both set to null while locked, so the window menu opens.

  Verify by running the panel: right-click a placeholder → slot menu; locked → panel menu.
- [x] 4.3 Save on lock only:
  - lock writes `Locked = true` and `Layout = _editLayout`;
  - unlock writes only `Locked = false`;
  - start loads `Normalise(Layout ?? Default)`.

  Verify by running the panel:
  - change, lock, restart → kept;
  - unlock, change, restart → last locked layout, still unlocked.

- [x] 4.4 "Reset panel" ▸ "Reset layout, position and settings":
  - puts `PanelSettings.Default` back and saves it;
  - re-records the current monitor orientation;
  - redraws the default layout unlocked and re-applies the placement;
  - enabled while locked, and logged.

  Verify with `LayoutEditingTests`: after edits and a lock, the reset gives the default settings on disk and the default layout on screen, unlocked.

## 5. Tests and docs

- [x] 5.1 Extend `PanelLayoutRenderTests`:
  - each preset unlocked with every placeholder filled, cycling through the whole catalogue with worst-case values;
  - an all-empty unlocked layout;
  - the default locked layout.

  Same readability, overlap, clipping and bar checks. Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 5.2 Update `README.md`:
  - menu table ("Lock panel", "Layout");
  - a "Building your layout" section: presets, card types, placeholders, right-click, save on lock;
  - the screenshot.

  Verify the text matches the specs.

## 6. Integration check

- [ ] 6.1 Run the panel on the bar screen:
  1. unlock;
  2. switch to 2 cards and then 1 card;
  3. change a card's type (the cards swap);
  4. fill placeholders from several groups (a temperature, a drive rate, the LM Studio model);
  5. lock (empty slots disappear and the tiles widen);
  6. restart the panel (layout kept);
  7. unlock, change something, restart (last locked layout back);
  8. read every tile from 1 m.

## Workflow follow-up

- Archive `readable-panel-layout`, `fit-panel-to-monitor` and `remember-screen-orientation` before this change. They edit the same menu requirement, `PanelSettings` and `PanelView`.
