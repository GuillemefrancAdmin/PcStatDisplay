# Tasks

## 1. Service: new readings

- [x] 1.1 Add `CpuClockGHz`, `Ccd1Temp`, `Ccd2Temp` and `CpuCoreLoads` to `PanelSnapshot` (design §1), and update the protocol tests' fixtures to v2. Verify that `ProtocolTests` and `SensorPipeClientTests` pass, including a round-trip of a snapshot holding the new fields.
- [x] 1.2 Let a `sensors.json` tile hold a string or an array of identifiers (`SensorMap.IdsOf`), and add the new tile ids `cpu.clock`, `gpu{n}.clock`, `cpu.ccd{1,2}.temp` and `cpu.core{1..16}.load` (design §2). Verify with `SensorMapTests` cases: an array parses, an empty or non-string array logs a warning, `Tiles` still gives the first id, and the shipped file parses with no unknown keys.
- [x] 1.3 Fill the new fields in `SensorService`: averaged multi-id tiles, clock MHz → GHz, and the "matches no sensor" check over every id (design §2–3). Map the new tiles in the shipped `sensors.json` from the sensor dump. Verify with `SensorServiceTests` cases for the average (one id missing, all missing) and the GHz conversion.

## 2. Panel catalogue

- [x] 2.1 Add the Clocks group (CPU, GPU 1, GPU 2 clock), CCD1/CCD2 temperatures and Core 1–16 loads to `SensorCatalog`, and give the new fields values in `MockData` and the render tests' worst-case snapshot (design §4). Verify that `SensorCatalogTests` (every snapshot reading has a card, including each core), `CardCatalogTests` and the render readability tests pass.

## 3. Layouts

- [x] 3.1 Add the native Extra small "Full stats" preset as the 12th preset (design §5). Update `LayoutPresetTests` for 12 presets, and add a test that Full stats uses every catalogue reading except the cores exactly once and leaves no free cell. Verify that the preset fit, conversion and render tests pass, and inspect the Extra small render image.
- [x] 3.2 Make `LayoutPresets.Default(size)` add Tctl, Board, VRM beside the CPU card and each drive's used/free/read/write beside GPU 1 / GPU 2 where there is room, logging those left out (design §6). Verify with `CellSizeTests` cases: Small, Medium, Large and Extra large are unchanged and log the extras, and Extra small holds them beside the overviews with every card fitting and no cell free. Inspect the Extra small render.
- [x] 3.3 Document the Full stats preset, the new readings (clocks, CCDs, cores) and the array form of `sensors.json` in README.md. Verify that the README's preset list matches `LayoutPresets.All`.

## 4. Integration

- [x] 4.1 Run `dotnet build PcStatDisplay.sln` and `dotnet test PcStatDisplay.sln`, all green.
