# Design

## Context

- **Panel view:** `PanelView.xaml` is a fixed `Canvas` (1280×400 logical, scaled and turned by the window). It has a header, a CPU card (x 10, 416×344) and two `GpuCard` user controls (x 434 and 856, 414×344).
  - Each card has a head: title with accent pill and tint, 206 px `RingGauge`, 44 px stats, RAM/VRAM row (y 0–246).
  - Under a divider at y 248, each card has a fan strip of `FanCard`s (`Framed=False`) at y 252.
- **GPU card model:** `GpuCardModel(Title, Subtitle, Accent, Reading, LoadPeak, VramPeakMb, CaseFanName, CaseFanRpm)` feeds `GpuCard`. The CPU card binds `MainViewModel.Snapshot` directly.
- **Readings:** `PanelSnapshot` holds every reading. `MainViewModel` also has `Peaks`, `ModelLine` (LM Studio, still polled), and the clock and uptime texts.
- **Menu and settings:** `MainWindow` sets one `ContextMenu` on the window, built in `BuildMenu()`. "Lock position" toggles `PanelSettings.Locked`, which is saved at once via `Update(settings)`. `PanelSettings` is a JSON record (`JsonSerializerDefaults.Web`); a property missing from an older file takes its default.
- **Tests:** `PanelLayoutRenderTests` renders `PanelView` on a shared STA thread with App resources. It checks:
  - text ≥ 24 px, main values ≥ 40 px;
  - no overlap or clipping, and no text leaving its card;
  - bars ≥ 8 px;
  - empty space.

## Goals / Non-Goals

**Goals:**
- One data model (`CardLayout`) describes the cards. The view is a pure function of the layout, the lock state and the readings, so it can be unit-tested and rendered off-screen.
- The default layout renders like today's panel, pixel for pixel close.
- Every catalogue tile passes the readable-layout rules at the smallest placeholder width, with worst-case values.
- Old settings files load (default layout). Unknown ids are tolerated.

**Non-Goals:**
- New hardware readings (service/protocol change).
- Free positioning or resizing of cards, or drag-and-drop between placeholders.
- A configurable header.
- More than 3 main cards, or new main types (e.g. a "Storage" main card).

## Decisions

### Data model (`src/PcStatDisplay/Layout/CardLayout.cs`)
```csharp
public enum MainType { Cpu, Gpu1, Gpu2 }
public sealed record CardLayout(int Cards, IReadOnlyList<MainType> Order,
    IReadOnlyDictionary<MainType, IReadOnlyList<string?>> Slots)
```
- **`Cards`:** 1–3.
- **`Order`:** the main types left to right. It always holds all 3 distinct types; only the first `Cards` are shown, so hidden types keep their place for later.
- **`Slots`:** per main type, the tile id in each placeholder (null = empty). The index is the placeholder order: bottom strip left to right first, then the side grid row by row.
  - Keyed by type, so a type keeps its tiles when it moves or is hidden.
  - Lists are never truncated: a preset with fewer placeholders shows the first N entries.
- **`Default`:** `Cards = 3`, `Order = [Cpu, Gpu1, Gpu2]`.
  - `Cpu`: [`fan.aio`, `fan.cpu`, `fan.cpuopt`]
  - `Gpu1`: [`gpu1.fan`, `fan.chassis3`, null]
  - `Gpu2`: [`gpu2.fan`, `fan.chassis5`, null]
- **Pure operations, unit-tested:**
  - `WithCards(n)`;
  - `WithType(cardIndex, type)`: if `type` is already in `Order`, the two entries swap;
  - `WithSlot(type, index, id)`: extends the list with nulls if needed.
- **JSON:** serialised inside `PanelSettings` as `Layout` (default null, which means `CardLayout.Default`).
- **Normalising on load (logged):**
  - `Cards` is clamped to 1–3.
  - `Order` is fixed to hold each type once (missing types appended).
  - Unknown tile ids become null.

### Placeholder geometry (`SlotGeometry`)
`SlotGeometry.For(double cardWidth) → IReadOnlyList<SlotRow>`. Each row has a rectangle and a slot count, so the placeholders are `Rect`s in card coordinates:
- **Bottom strip:** x 8 to W − 8, y 252–344; count = `floor((W − 16) / 130)`.
- **Side grid** (only when W − 422 ≥ 130): x 422 to W − 8. Two rows at y 40–132 and y 148–240; count per row = `floor((W − 430) / 130)`.
- **Card widths per preset:** `(1260 − 8·(n − 1)) / n`. The 3-card preset is special-cased to 416 / 414 / 414 to match today's pixels.
- **Results:** 3 cards: 3 + 0 per card. 2 cards (626): 4 + 2×1 = 6. 1 card (1260): 9 + 2×6 = 21.
- **Locked rows:** a row's filled tiles share the row width evenly, and empty slots are skipped. In the default layout, the GPU strip with 2 fans is then 2 × 199 px, as today.
- **Unlocked rows:** all slots get equal width.

### Catalogue (`SensorCatalog`)
`SensorDef(string Id, string Group, string Name, string Unit, Color Accent, Func<PanelSnapshot, double?> Value, int Decimals, BarSpec? Bar)`, with `BarSpec(double Max, double? L1, double? L2, double? L3)`. Plus two special tiles, `sys.uptime` (text) and `lmstudio.model` (text, wraps), fed from `MainViewModel`.

Ids are stable strings, for example `fan.aio`, `temp.cpu`, `temp.tctl`, `temp.board`, `temp.vrm`, `gpu1.temp`, `gpu1.memtemp`, `gpu1.load`, `gpu1.power`, `gpu1.limit`, `gpu1.vram`, `gpu1.fan`, `drive1.read`, `drive1.write`, `drive1.used`, `drive1.free`, `drive1.temp`, `net.down`, `net.up`, `ram.used`, `cpu.load`, `cpu.power`.

- **Groups:** Fans, Temperatures, Load, Power, Memory, Storage, Network, Other.
- **Bars:** use the existing thresholds: RAM/VRAM/drive usage 80/90/95 %, loads 78/90 (as gauges use) via `Thresholds`, fans none.
- **Accents:** CPU orange, GPU 1 green, GPU 2 pink, memory purple, storage and network cyan, chassis fans and uptime neutral grey (#A8B2C2).
- **Coverage test:** reflection over `PanelSnapshot`, `GpuReading` and `DriveReading` numeric properties checks that each is covered by at least one `SensorDef`, so a new reading can't be forgotten.

### Controls
- **`StatTile`:** generalises `FanCard`: name (Title style, accent), value + unit Runs (40 px / 24 px), optional `MeterBar` 8 px at y 78, height 92, `Inset` 6.
  - **Fit rule, measured with `FormattedText`:** if value + unit is wider than the tile:
    1. move the unit onto the name line (right-aligned, muted);
    2. if still too wide, shrink the value in 2 px steps down to 28 px.
  - **Text tiles:** wrap to two 24 px lines with ellipsis.
  - `FanCard` stays as a thin wrapper (or is replaced), so existing control tests keep a target.
- **`CpuHead`, `GpuHead`:** the current card tops (title, pill, tint, gauge, stats, RAM/VRAM row), extracted from `PanelView.xaml` and `GpuCard.xaml` unchanged. The title `TextBlock` is exposed for the type menu.
- **`MainCard`:** a `Canvas`: border, head, divider at y 248, then one `StatTile` or `SlotPlaceholder` per slot from `SlotGeometry` + `CardLayout` + `Locked`. `Rebuild()` runs when the layout or lock changes, not on every reading. Tiles bind to `MainViewModel` and recompute their value on `Snapshot`/`ModelLine` changes.
- **`SlotPlaceholder`:** dashed rounded rectangle (`CardEdge`, dash 6/4) with "Right-click to add" (24 px muted). It is only created while unlocked.
- **`PanelView`:** the header stays in XAML. A `Canvas` named `CardsHost` at y 52 holds the `MainCard`s. `PanelView.Apply(CardLayout layout, bool locked)` rebuilds them.

### Menus and right-click routing
WPF opens the `ContextMenu` of the element nearest the pointer:
- **Unlocked:** each placeholder/tile gets a slot menu, and each head title gets a type menu.
- **Locked:** they are set to null, so the window's menu opens.
- **Slot menu:** one submenu per catalogue group, entries checked when current, and "Empty".
- **Type menu:** CPU / GPU 1 / GPU 2, current checked.
- **Window menu:** gains "Layout ▸ 1 card / 2 cards / 3 cards" (checked = current, disabled while locked). "Lock position" is renamed "Lock panel".
- **Live edits:** every menu action updates an in-memory `_editLayout` and calls `PanelView.Apply`. Nothing is written to disk.

### Saving
`MainWindow` keeps `_settings.Layout`, the last locked layout, and `_editLayout`, the current one.
- **On lock:** `Update(_settings with { Locked = true, Layout = _editLayout })`, one write, using the existing atomic save.
- **On unlock:** `Update(_settings with { Locked = false })`; the layout on disk is unchanged.
- **At start:** `_editLayout = Normalise(_settings.Layout ?? CardLayout.Default)`.

So "restart while unlocked" shows the last locked layout, as asked. Position, monitor and lock are still saved at once, as today.

### Removing the hard-coded fans
- `GpuCardModel.CaseFanName/CaseFanRpm` and the fan strips in `PanelView.xaml`/`GpuCard.xaml` are removed. The default layout puts the same fans back as tiles.
- `GpuCard` becomes `GpuHead` (DataContext still `GpuCardModel`, without the case fan).

### Tests
- **`CardLayoutTests`:**
  - the default layout;
  - `WithCards`, `WithType` (swap), `WithSlot` (extend);
  - normalising bad JSON (duplicate types, `Cards = 7`, unknown ids);
  - round trip through `PanelSettings`;
  - an old settings file without `Layout` → default.
- **`SlotGeometryTests`:**
  - counts 3/6/21;
  - locked row sharing (2 filled of 3 → 2 × 199);
  - no slot under 130 px.
- **`SensorCatalogTests`:** unique ids, coverage by reflection, every group non-empty.
- **`PanelLayoutRenderTests`:**
  - renders the default layout locked (same checks as today);
  - renders each preset unlocked with every placeholder filled, cycling through the whole catalogue with worst-case values;
  - renders an all-empty unlocked layout (placeholders visible).
  - Same readability, overlap and clipping checks.
- **`StatTileTests`:** fit rule. "125000.0 KB/s" at 130 px moves the unit and stays ≥ 28 px; a 60-character model wraps to 2 lines with "…".

## Risks / Trade-offs

- [Whether right-clicking a title or placeholder opens a different menu depends on lock state, which may surprise] → placeholders are only visible while unlocked, and the "Right-click to add" text says what to do. When locked, behaviour is as today.
- [Edits lost if the panel restarts before locking] → the user asked for this. Documented in the README, and the lock item's tooltip says "Lock and save layout".
- [The 1-card preset has 21 placeholders, a lot to fill by right-click] → the defaults per type stay in the first strip slots, so a new preset is never empty.
- [Rebuilding visuals on layout change] → only on menu actions and lock changes, not on the 1 s reading tick. Tiles update through bindings.
- [This change conflicts with unarchived changes (`readable-panel-layout`, `fit-panel-to-monitor`, `remember-screen-orientation`) on `PanelView.xaml`, `MainWindow.xaml.cs`, `PanelSettings.cs` and the menu requirement] → archive those first. This change's deltas are written against their state.
