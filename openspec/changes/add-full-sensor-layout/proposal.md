# Proposal

## Why
The default layout (18 × 5) shows only three overview cards with fan and drive-temperature tiles, leaving out Tctl/Board/VRM temperatures, both drives' used/free/read/write and the LM Studio model — all already mapped in `sensors.json` and present in `PanelSnapshot`. Meanwhile `hardware-sensors` already requires CPU core/Tctl/CCD temperatures, but `sensors.json` only maps Tctl, so the spec and the implementation diverge. A layout that surfaces every mapped sensor — plus the new clock-frequency, per-core-load and CCD-temperature mappings — closes that gap and gives a complete system picture on one panel.

## What Changes
- **New sensor mappings (protocol change)**: CPU/GPU clock frequency (GHz), per-core CPU load (%), and CCD1/CCD2 temperatures (°C). New `sensors.json` identifiers, new `SensorCatalog` entries, new `PanelSnapshot` fields, and a protocol version bump so the panel and the sensor service stay in sync.
- **New layout preset "Full stats"**: written natively on Extra small cells (30 × 9) and placing every reading the panel can show except the per-core loads — the three overviews, Tctl/Board/VRM inside the CPU card's free area, both drives' used/free/read/write, the LM Studio model, clock frequency and CCD temps. The 16 per-core loads don't fit legibly beside the rest; they are offered as cards in Add card ▸ Load.
- **Default layout updated**: surface the already-mapped sensors (`temp.tctl`, `temp.board`, `temp.vrm`, drive used/free/read/write) in a column beside each overview where the conversion leaves room — on Extra small cells; on the other sizes every cell is taken and they are left out (logged).
- **Tests**: `SensorCatalogTests`, `CardCatalogTests`, `LayoutPresetTests` updated to match the new catalog, presets and default grid.

## Capabilities

### Modified Capabilities
- `panel-card-layout`: the "Layout saved on lock" requirement changes — the default layout now surfaces the missing sensors; the "Layout presets" requirement gains a new "Full stats" preset (raising the preset count from 11 to 12), written on Extra small cells.
- `hardware-sensors`: the "Covered sensor set" requirement changes — it now also covers CPU/GPU clock frequency, per-core CPU load, and CCD1/CCD2 temperatures, which the service must read from LibreHardwareMonitor.

## Impact
- `src/PcStatDisplay/Layout/SensorCatalog.cs` — new entries for clock frequency, per-core load, CCD temps.
- `src/PcStatDisplay/Layout/CardCatalog.cs` — the new readings become card contents.
- `src/PcStatDisplay/Layout/LayoutPresets.cs` — new "Full stats" preset; `Default(size)` adds the extras beside the overviews where there is room.
- `src/PcStatDisplay.Core/Models/PanelSnapshot.cs` — new fields for clock frequency, per-core load, CCD temps.
- `src/PcStatDisplay.Service/sensors.json` — new mappings for the new tiles.
- `src/PcStatDisplay.Service/Services/SensorMap.cs` — new tile IDs in `TileIds`; a tile may list several identifiers (averaged).
- `src/PcStatDisplay.Service/Services/SensorService.cs` — reads the new tiles; clocks in GHz.
- `tests/PcStatDisplay.Tests/SensorCatalogTests.cs`, `CardCatalogTests.cs`, `LayoutPresetTests.cs` — updated.