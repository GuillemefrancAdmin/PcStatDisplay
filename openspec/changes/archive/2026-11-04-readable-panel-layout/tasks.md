# Tasks

## 1. Controls and size scale

- [x] 1.1 `Theme/Fonts.xaml`: remove `Pt7`, `Pt8` and `Pt9`, add `Pt12`, `Pt16` and `Pt18`. Set `MutedText`/`HeadingText` to Pt10 and `SectionText` to Pt14. Verify the solution builds (every reference to a removed key is replaced).
- [x] 1.2 Add size properties with readable defaults:
  - `CardHeader`: `SubtitleY`; defaults `TitlePt` 14, `SubtitlePt` 10; `TextYOffset` default 0.
  - `RingGauge`: `UnitPt` 10, unit placed under the measured value; `ValueYOffset` default 0.
  - `StatCell`: `LabelPt` 10, `ValuePt` 16, value offset from the label height.
  - `InlineStat`: `LabelPt` 10, `Pt` 12.
  - `ValueUnit`: settable `UnitWidth`.
  - `MeterBar`: default height 8; peak line 3 px beyond the actual height.

  Verify by updating `ControlRenderTests` (gauge and bar geometry) and checking that `dotnet test` passes.
- [x] 1.3 Re-lay out `FanCard` to 171×46: name Pt11 bold in the accent colour on the left; RPM Pt16 right-aligned with a muted Pt10 " RPM"; bar 8 px at y 32. Verify that `Fan_bar_keeps_accent_above_maximum` still passes after updating its pixel position, and that a "Chassis 3" / "9999 RPM" card has no overlapping text (render in the contact sheet).

## 2. Panel layout

- [x] 2.1 Header (`PanelView.xaml`): 36 px tall with the divider at 37, sizes from design.md, notice unchanged. Verify with `--render` that a `12d 23:59:59` uptime doesn't reach the notice area.
- [x] 2.2 `GpuCard.xaml`: width 304, 96 px gauge, temperature and power cells at Pt16, VRAM section with a 10 px bar and peak line. Place both GPU cards at x 398 and 710, y 40 (304 wide, see design.md "Changes during implementation"). Verify with `--render` against the grid in design.md.
- [x] 2.3 System card (x 10, 380×304): 80 px gauge with 4 temperature cells; MEMORY line with the inline total; two-line drive rows; NETWORK line. Content must end at or before y 304. Verify with `--render` (mock and worst-case values).
- [x] 2.4 AI card (x 1022, 248×304): MODEL with a two-line wrap and ellipsis; one block per GPU (power W, VRAM bar + MB, load bar + %); POWER with CPU W and both limits. Keep the compute bar limits at 90/95/98 and the VRAM limits at 80/90/95 %. Verify with `--render`, including the 60-character model name.
- [x] 2.5 Fan row at y 350 with the new `FanCard` height. Verify all seven cards fit between x 10 and 1270 in `--render`.

## 3. Remove the reference overlay

- [x] 3.1 Remove the F12 overlay everywhere:
  - `ReferenceOverlay` and `ShowReference` (PanelView);
  - the F12 handler (`MainWindow.xaml.cs`);
  - `--overlay` (`App.xaml.cs`, `PanelRenderer.Run(path)`);
  - the `reference-panel.png` `<Resource>` (`PcStatDisplay.csproj`);
  - comments about the reference and GDI offsets (`PanelView.xaml`, `PanelRenderer`, `MockData`, controls).

  Keep `docs/reference-panel.png`. Verify that the build passes and that `--render out.png` still writes the panel.

## 4. Layout test

- [x] 4.1 Add `tests/PcStatDisplay.Tests/PanelLayoutRenderTests.cs`. It renders `PanelView` at 1280×400 with three view models: mock values, all-null, and max values (65536 MB, 16384 MB VRAM, 100 % loads, 9999 RPM, 999.99 W, `12d 23:59:59`, a 60-character model name), set through `ApplySnapshot` / `ApplyModel` / `ApplyClock`. It asserts:
  - every `TextBlock` is ≥ 13.33 px;
  - main values are ≥ 21 px;
  - every text lies inside its card `Border` (or the header) and the canvas;
  - no two texts intersect (except a `ValueUnit` value/unit pair);
  - the model name is at most two lines;
  - every `MeterBar` is ≥ 8 px tall;
  - no card has more than 40 px of empty space under its last element.

  It also writes the three renders to the test output. Verify that `dotnet test PcStatDisplay.sln` passes, and that the test fails if a label is temporarily set to Pt8.

## 5. Docs

- [x] 5.1 Update `README.md`:
  - description (readable redesign of the AIDA64 layout, no longer a pixel copy);
  - command table (drop `--overlay` and the F12 row);
  - add a screenshot (`docs/panel.png`, a `--render` of the new layout); the README had none to replace.

  Verify the README matches the spec.

## 7. Revision 2: large layout (user feedback: still too small from 1 m)

- [x] 7.1 Size scale and styles in `Fonts.xaml`: `Lbl`, `Title`, `Val`, `Val2`, `UnitRun`; Pt18 / Pt21 / Pt24 / Pt30; Bahnschrift SemiCondensed. Verified it builds.
- [x] 7.2 New `PanelView.xaml` layout from design.md "Revision 2":
  - header with uptime, network, date and clock (notice over the network);
  - CPU card (load, temperature, power, RAM);
  - DISKS card (read / write per drive);
  - fan row 92 px.

  The AI card and the dropped values are removed. Verified with `--render` (mock, missing, worst case).
- [x] 7.3 `GpuCard.xaml` at 370×246: load, GPU / VRAM temperatures, power, limit %, VRAM. GPU titles "GPU n · …" in `MainViewModel`. Verified with `--render`.
- [x] 7.4 `FanCard` at 92 px (name, 40 px RPM, bar). The `RingGauge` "LOAD" label and value are centred as one block, with condensed text. Verified with `--render` and `ControlRenderTests`.
- [x] 7.5 `PanelLayoutRenderTests` updated:
  - 24 / 40 px thresholds;
  - Run sizes;
  - main-value tag;
  - run-by-run ink;
  - realistic power worst case.

  Verified that `dotnet test` passes (144 tests).
- [x] 7.6 README description and `docs/panel.png` updated. LM Studio is no longer listed as shown.
- [x] 7.7 Revision 2b (feedback: gauges and stats still too small):
  - 160 px gauges with 56 px values;
  - 44 px stats in a 2×2 grid (CPU: 2 stats);
  - whole watts;
  - GPU cards 380 px, DISKS 176 px.

  Verified with `--render` (mock and worst case) and `dotnet test` (144 tests passing).
- [x] 7.8 Revision 2c (feedback: remove the storage card, bigger load gauge):
  - storage card removed;
  - cards 416 / 414 / 414;
  - 206 px gauges with 72 px values;
  - RAM/VRAM unit moved into the label;
  - test also catches text cut off by its own box.

  Verified with `--render` (mock and worst case), a deliberate overflow that the test catches, and `dotnet test` (144 tests passing).

- [x] 7.9 Revision 2d (feedback: more stylish):
  - background gradient;
  - colour header rule;
  - accent pill and tint on cards and fans;
  - pill bars;
  - gauge glow.

  Verified with `--render`, live on the bar screen, and `dotnet test` (144 tests passing).

- [x] 7.10 Revision 2e (feedback: group the fans with their card):
  - fan strips inside the cards (CPU: AIO pump, CPU, CPU OPT; GPU n: its fan + one chassis fan);
  - `FanCard.Framed` / `Inset`;
  - `GpuCardModel` case fan.

  Verified with `--render` (mock and worst case), live on the bar screen, and `dotnet test` (144 tests passing).

## 6. Integration check

- [ ] 6.1 Build and run the panel on the bar screen (turned to fit, as today). Read every value from 1 m or more and confirm that every value kept in the proposal is shown. Check live values for one minute (no text jumping out of place as values change length), then check with the sensor service stopped (`--` everywhere, notice shown, no overlap).

## Workflow follow-up

- Decide with the user what to do about LM Studio. Either remove `LmStudioClient` and the `lm-studio-status` capability, or show the model again. It is polled but no longer displayed.
- `CardHeader`, `StatCell`, `ValueUnit` and `InlineStat` are no longer used by the panel. Remove them, or keep them for a later second page.

- When archiving, update the `sensor-panel-display` purpose line: it should no longer say the panel "matches the reference AIDA64 design".
- `fit-panel-to-monitor` and `remember-screen-orientation` also edit `MainWindow.xaml.cs`. Archive or apply them first, or merge the F12 removal by hand.
