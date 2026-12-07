# Design

## Context

- `PanelSnapshot` already carries `GpuReading.ClockGHz`, and `SensorProtocol.Version` is already 2, but nothing fills or shows the clock, and the snapshot has no CPU clock, CCD or per-core fields. Seven tests fail on that half-done state (protocol v1 fixtures, no card for `Gpu*.ClockGHz`).
- `sensors.json` maps one tile id to one LibreHardwareMonitor identifier. The machine's sensor dump (`legacy/publish/sensors-dump.txt`) lists:
  - `/amdcpu/0/clock/1`: Cores (Average), in MHz
  - `/gpu-nvidia/{0,1}/clock/0`: GPU Core, in MHz
  - `/amdcpu/0/temperature/3` and `/4`: CCD1 and CCD2 (Tdie)
  - `/amdcpu/0/load/2` to `/load/33`: 32 thread loads for the 16 cores, with each core's two threads next to each other.
- On Medium cells the surface is 18 × 5. A 6×4 overview's "head" variant fills its whole card, so the default layout (a header separator and three 6×4 overviews) has no free cell on Medium. The default's row of compact cards is already dropped there.
- On Extra small cells (no margin) the surface is 30 × 9. Each reading's smallest card there is a one-line strip, 3×1. A reading placed in an overview needs at least 4×2. A reading in a horizontal separator needs at least 4 columns. The 3×7 drive overview renders its 21 readings too small to read, so this design does not use it.

## Goals / Non-Goals

**Goals:**
- Read and show CPU/GPU clock, CCD1/CCD2 and 16 per-core loads, keeping panel and service in step through protocol v2.
- A "Full stats" preset that places every reading except the per-core loads.
- The default layout gains Tctl, Board, VRM and both drives' used/free/read/write where its conversion leaves room (Extra small cells).

**Non-Goals:**
- Per-core loads in Full stats. 16 readable core tiles do not fit next to everything else on 1280 × 400. They are in the catalogue (Add card ▸ Load) for users to place.
- The LM Studio model in the default layout.
- A new card kind (for example a 16-bar "cores" chart).
- Changing the 3×7 drive overview.

## Decisions

### 1. Snapshot shape
Add `CpuClockGHz`, `Ccd1Temp` and `Ccd2Temp` (`double?`) and `CpuCoreLoads` (`IReadOnlyList<double?>?`, one entry per core, null when unmapped) to `PanelSnapshot`. `GpuReading.ClockGHz` stays. The protocol stays at v2, which already describes these fields.
*Alternative:* 16 `CpuCore1Load`… properties. That is less code in the catalogue, but it clutters the record and the JSON. A list also lets the core count follow `sensors.json`.

### 2. Tile ids and multi-identifier tiles
New `SensorMap.TileIds`: `cpu.clock`, `gpu{n}.clock`, `cpu.ccd1.temp`, `cpu.ccd2.temp`, and `cpu.core{1..16}.load`. A tile's value in `sensors.json` may be a string or an array of identifiers. For an array the service publishes the average of the values it can read, or null when it can read none. Internally `SensorMap` stores `tile → string[]`. `Tiles` keeps returning the first identifier, so existing callers and tests stay the same. A new `IdsOf(tile)` returns all of them, and the "matches no sensor" check and the ASUS-EC detection walk every identifier.
*Why average:* you chose it. It matches a core's utilisation better than the busier thread does.

### 3. Units
`SensorType.Clock` (MHz) converts to GHz in `InPanelUnits`. No clock tile was mapped before, so nothing else changes.

### 4. Catalogue entries
`SensorCatalog` gains a **Clocks** group (CPU clock, GPU 1 clock, GPU 2 clock; " GHz", 2 decimals) and adds CCD1/CCD2 to Temperatures (rated 95 °C like Tctl). Core 1–16 go into **Load** (`cpu.core{n}`, "%", the load bar, so a gauge at 4×3). `CardCatalog` picks them all up automatically. The render tests' worst-case snapshot and `MockData` get values for the new fields.

### 5. Full stats preset
A native preset (`LayoutPreset.FromGrid`) on Extra small cells, 30 × 9, no separators, with every cell used:
- **CPU, 8×9 at column 0.** Gauge head 7×5. Placed readings 4×2 below the head: Tctl, Board, VRM, CPU clock.
- **GPU 1 and GPU 2, 7×5 each, at columns 8 and 15.** Gauge heads showing load, temperature and power.
- **Under the GPUs (rows 5–8, two strips per GPU per row).** Each GPU's memory temperature, clock, power limit and VRAM; GPU 1 fan, Chassis 3, GPU 2 fan, Chassis 5; AIO pump, CPU fan, CPU OPT, RAM.
- **Right column (columns 22–29, two 4×1 strips per row).** Clock and date; uptime and LM Studio; Net ▼ and Net ▲; CCD1 and CCD2. Then one row each, drive 1 on the left and drive 2 on the right, for used, free, temperature, read and write.

The preset is converted to other cell sizes like Local AI, and cards that don't fit there are left out and logged.
*Alternative:* the spec's native 18 × 5 Medium grid. Only about 15 readings fit there next to three overviews.

### 6. Default layout extras
`LayoutPresets.Default(size)` converts as today, then adds each overview's extras beside it: Tctl, Board and VRM beside the CPU card, drive 1's four readings beside GPU 1, drive 2's beside GPU 2. On Extra small cells each overview converts to 10×6 around a 7×5 head. That leaves a free area 3 columns wide and 1 row tall, too thin for a placed reading (4×2 there). So the overview is cut to its head's width; it draws the same, because only the head is drawn there. Its readings then share the freed 3 columns' full height, top to bottom. The first readings take any rows left over, so the CPU gets three 3×2 tiles and each GPU gets 2+2+1+1 rows, and no cell is left free. A group is only added if every one of its readings fits. Otherwise it is left out and logged. On Small, Medium, Large and Extra large cells no overview leaves such room: the layout is unchanged and the extras are logged. `CardGrid.Default` (the authored 18 × 5 grid) does not change.
*Alternatives:* filling free grid cells with `FillWith`. No cell size has any free grid cell a reading fits; Small's free bottom row is 1 cell tall, and a card needs 2 there. Placing readings in the overviews' free areas doesn't work either, because those areas are thinner than a placed reading. And editing `CardGrid.Default` fails because its compact row is already full.

## Risks / Trade-offs

- [The thread-pair order assumed for a core (`load/2k` and `load/2k+1`) might not match how Windows numbers its threads] → The pairs live in `sensors.json` and can be changed without a rebuild. Tools that show per-core load use the same adjacent pairing.
- [A long value in a 4×1 strip, such as uptime or the LM Studio model, might overflow] → The render tests check every preset with worst-case and missing values. A strip drops its name or unit first. If a value still overflows, widen it into a neighbouring slot.
- [Full stats has no spare cell, so a future reading has no place in it] → Accepted. Full stats is a preset users can edit.
- [Service and panel must be deployed together (protocol v2)] → The panel already refuses another version, and its status shows the version mismatch.

## Migration Plan

Deploy the service and the panel together, as the installer already does. The new tiles in the shipped `sensors.json` take effect when the service restarts. Saved layouts are unaffected, because no ids were renamed or removed.
