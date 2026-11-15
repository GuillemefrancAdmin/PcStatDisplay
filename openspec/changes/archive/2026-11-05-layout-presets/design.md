# Design

## Context

- **Existing layout items:** Canvas has **Default layout** (`CardGrid.Default` with `PanelBars.StandardHeader`) and **Blank canvas**. Both call `MainWindow.EditLayout(grid, bars)`, which redraws the panel unlocked; the layout is saved on lock.
- **Grid sizes:** these come from `CanvasGeometry.For(bars)`. The cells are about 64 px, with a 6 px gap.
  - header bar only: 18 × 5;
  - header and footer: 18 × 4;
  - no bars: 18 × 5;
  - header and a vertical bar: 16 × 5 (not used by the presets).
- **Bars:** the header and footer have 6 placeholders each.
- **Content sizes:**
  - **Overview cards:** the full head is 6×4. Bigger cards hold placed readings (`GridCard.Inner`, card-relative, from the change `card-inner-grid`).
  - **Single readings:** a compact tile at 2×1, a line at 3×1 and wider single rows, a tile at 2×2, scaled beyond that; a gauge from 4×3 for percentages.
  - **Group cards:** Fans (7 items), Storage (8) and Network (2) show one item per 2×2 block.

## Goals / Non-Goals

**Goals:**
- 10 presets for distinct uses, each a complete layout (bars and cards) that fits its grid exactly and stays readable.
- One click while unlocked; saved on lock.

**Non-Goals:**
- User-defined presets.
- Previews or thumbnails in the menu.
- Undo (the previous layout is still in the settings file until the next lock).

## Decisions

### Data
Presets are data, not code paths:
```csharp
public sealed record LayoutPreset(string Id, string Name, string Tooltip, CardGrid Grid, PanelBars Bars);
public static class LayoutPresets { public static readonly IReadOnlyList<LayoutPreset> All = [...]; }
```
Each `Grid` uses the columns and rows of its bars' grid, so `WithBounds` leaves it unchanged. The `Id`s are kebab-case (`gaming`, `ai-server`, …) for tests and logs.

### Menu
- **Item:** in `FillCanvasMenu`, a `_presetsItem` ("Layout presets") follows `_blankItem`. It has one child per preset: header = Name, `ToolTip` = Tooltip.
- **Click:** `EditLayout(preset.Grid, preset.Bars)`, plus the log line "Layout preset applied: <name>."
- **Locked:** disabled like the other layout items.

### The presets
Cells are written (col, row, w, h), 0-based. "Inner" lists placed readings, relative to their card. The header and footer list their 6 slots in order (— = empty).

1. **Gaming** (header; 18 × 5)
   - **Header:** sys.clock, gpu1.fan, fan.aio, net.down, net.up, sys.uptime.
   - **Cards:**
     - overview.gpu1 (0,0,8,5), inner: gpu1.fan (6,0,2,2), fan.chassis3 (6,2,2,2);
     - overview.cpu (8,0,6,4);
     - ram.used (8,4,3,1), temp.tctl (11,4,3,1);
     - gpu1.load (14,0,4,3) as a gauge;
     - fan.aio (14,3,4,1), fan.cpu (14,4,4,1).
2. **Streaming** (header; 18 × 5)
   - **Header:** sys.clock, net.up, net.down, —, sys.uptime, sys.date.
   - **Cards:**
     - overview.cpu (0,0,6,4), overview.gpu1 (6,0,6,4);
     - overview.network (12,0,6,2);
     - drive2.write (12,2,3,3), drive2.used (15,2,3,3) as a gauge;
     - row 4: fan.aio (0,4,2,1), fan.cpu (2,4,2,1), ram.used (4,4,2,1), gpu1.fan (6,4,2,1), fan.chassis3 (8,4,2,1), drive1.write (10,4,2,1).
3. **AI server** (header; 18 × 5)
   - **Header:** sys.clock, sys.uptime, ram.used, cpu.load, net.down, net.up.
   - **Cards:**
     - overview.gpu1 (0,0,6,4), overview.gpu2 (6,0,6,4);
     - lmstudio.model (12,0,6,2);
     - cpu.power (12,2,3,2), temp.cpu (15,2,3,2);
     - row 4: gpu1.fan (0,4,2,1), gpu2.fan (2,4,2,1), fan.chassis3 (4,4,2,1), fan.chassis5 (6,4,2,1), drive1.read (8,4,2,1), drive2.read (10,4,2,1), temp.board (12,4,3,1), temp.vrm (15,4,3,1).
4. **Rendering** (header; 18 × 5)
   - **Header:** standard (uptime, net ▼, net ▲, —, date, clock).
   - **Cards:**
     - overview.cpu (0,0,9,5), inner: temp.tctl (6,0,3,2), temp.vrm (6,2,3,2), fan.aio (0,4,3,1), fan.cpu (3,4,3,1), temp.board (6,4,3,1);
     - overview.gpu1 (9,0,6,4);
     - drive1.write (15,0,3,2), drive1.free (15,2,3,2);
     - gpu1.fan (9,4,3,1), drive2.write (12,4,3,1), drive2.free (15,4,3,1).
5. **Overclocking** (header and footer; 18 × 4)
   - **Header:** temp.cpu, temp.tctl, temp.vrm, temp.board, gpu1.temp, gpu1.memtemp.
   - **Footer:** cpu.power, gpu1.power, gpu2.power, gpu1.limit, gpu2.limit, sys.clock.
   - **Cards:** overview.cpu (0,0,6,4), overview.gpu1 (6,0,6,4), overview.gpu2 (12,0,6,4).
6. **Thermals** (header; 18 × 5)
   - **Header:** standard.
   - **Cards:**
     - overview.fans (0,0,8,4);
     - row 0: temp.cpu (8,0,2,2), temp.tctl (10,0,2,2), temp.vrm (12,0,2,2), temp.board (14,0,2,2), drive1.temp (16,0,2,2);
     - row 2: gpu1.temp (8,2,2,2), gpu1.memtemp (10,2,2,2), gpu2.temp (12,2,2,2), gpu2.memtemp (14,2,2,2), drive2.temp (16,2,2,2);
     - row 4: cpu.load (0,4,3,1), gpu1.load (3,4,3,1), gpu2.load (6,4,3,1), cpu.power (9,4,3,1), gpu1.power (12,4,3,1), gpu2.power (15,4,3,1).
7. **Storage** (header; 18 × 5)
   - **Header:** standard.
   - **Cards:**
     - overview.storage (0,0,8,4);
     - drive1.used (8,0,4,3) and drive2.used (12,0,4,3) as gauges;
     - drive1.temp (16,0,2,2), drive2.temp (16,2,2,1);
     - overview.network (8,3,4,2), ram.used (12,3,3,2), sys.uptime (15,3,3,2);
     - cpu.load (0,4,4,1), fan.chassis3 (4,4,4,1).
8. **Downloads** (header; 18 × 5)
   - **Header:** sys.clock, sys.date, sys.uptime, —, cpu.load, ram.used.
   - **Cards:**
     - net.down (0,0,9,3), net.up (9,0,9,3);
     - drive1.write (0,3,4,2), drive2.write (4,3,4,2), drive1.free (8,3,4,2), drive2.free (12,3,4,2), drive1.temp (16,3,2,2).
9. **Desk clock** (no bars; 18 × 5)
   - **Cards:**
     - sys.clock (0,0,10,3), sys.date (10,0,8,2), sys.uptime (10,2,8,1);
     - cpu.load (0,3,4,2), gpu1.load (4,3,4,2), temp.cpu (8,3,3,2), gpu1.temp (11,3,3,2), ram.used (14,3,4,2).
10. **Dashboard** (header and footer; 18 × 4)
    - **Header:** standard.
    - **Footer:** fan.aio, fan.cpu, fan.chassis3, fan.chassis5, drive1.temp, drive2.temp.
    - **Cards:** overview.cpu (0,0,6,4), overview.gpu1 (6,0,6,4), overview.gpu2 (12,0,6,4).

Every preset fills its grid without overlap. Tests check this, rather than relying on hand arithmetic: any placement the readability tests reject is adjusted during apply, keeping each preset's focus.

### Tests
- **`LayoutPresetTests`:**
  - 10 presets with unique ids and names;
  - each grid passes `Normalise` with no warning;
  - `WithBounds(CanvasGeometry.For(bars).Grid)` leaves it unchanged;
  - every card `Fits`;
  - every bar reading and placed reading is known.
- **`PanelLayoutRenderTests`:** cases `max/preset-<id>` and `missing/preset-<id>`, locked and unlocked, with the existing overlap, containment and readability checks.
- **`LayoutEditingTests`:**
  - Canvas ▸ Layout presets lists the 10 names with tooltips;
  - choosing AI server shows its cards and bars;
  - after lock and restart, it is kept;
  - while locked, the items are disabled.

## Risks / Trade-offs

- [Choosing a preset replaces a layout the user built] → same as Default layout today. Nothing is saved until lock, so restarting before locking brings the saved layout back. This is documented in the README.
- [Presets reference readings this machine shows as "--" (e.g. a missing GPU 2)] → the missing-value render cases keep them readable. The user can remove cards.
- [Hand-placed coordinates drift when the catalogue's variants change] → the validity and render tests fail loudly.
