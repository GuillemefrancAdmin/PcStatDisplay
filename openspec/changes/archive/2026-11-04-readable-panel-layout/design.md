# Design

> **Revision 2 (2026-11-03): large layout.** The first version below (13–21 px text, every value kept) was implemented and found still too small from 1 m. The section "Revision 2" at the end replaces its size scale, grid and card contents. The rest (control size properties, overlay removal, layout test approach) still applies.

## Context

- `PanelView.xaml` is a `Canvas` with fixed 1280×400 logical coordinates copied from `gen_panel.py`. The window's `Viewbox` scales it, and `fit-panel-to-monitor` turns it on the 400×1280 bar screen, so on that screen 1 logical px = 1 physical px. The screen is about 190×60 mm (≈170 DPI), so a 10.7 px label is about 1.6 mm tall.
- Today's sizes (`Theme/Fonts.xaml`, px = pt × 4/3): labels and headings Pt8 = 10.7 px, storage read/write Pt7 = 9.3 px, StatCell values Pt10 = 13.3 px, section titles Pt11 = 14.7 px, card titles Pt14 = 18.7 px, fan RPM 18.7 px, uptime/clock Pt20 = 26.7 px. Bars are 6 px (`MeterBar` default height) and the gauge is 64 px.
- The controls hard-code reference sizes: `CardHeader` subtitle at y + 24 and Pt9; `RingGauge` unit label Pt8 and offsets scaled from G = 100; `StatCell` label Pt8, value at +12; `InlineStat` label Pt8; `ValueUnit.UnitWidth = 46`; `FanCard` geometry (title bars, divider at 19, value at 23, bar at 47).
- Wasted space: the GPU cards end at y ≈ 170 of 271. The header centre is empty except for notices (520–1000).
- `--render out.png` (`PanelRenderer`) draws the mock panel off-screen at 96 DPI. `ControlRenderTests` already renders controls in an STA thread and checks pixels.

## Goals / Non-Goals

**Goals:**
- Every value shown today stays on screen, at the minimum sizes of the spec (13.33 / 16 / 21 px).
- Space shared by content, with nothing clipped or overlapping for worst-case values, checked by a test.
- Same structure, palette, gauges, thresholds and peak marks, so the panel still looks like the same panel.

**Non-Goals:**
- A second "classic" layout or a layout switch.
- Pages, rotation between views, or hiding values.
- Changing the canvas size, window placement or the fit/turn rules.
- Removing the values the AI card repeats from the GPU cards (kept on purpose).

## Decisions

### Size scale
`Fonts.xaml` keeps the pt-named keys but drops `Pt7`, `Pt8` and `Pt9`, so a tiny size can't be reintroduced by accident. Roles:

| Role | Size | Today |
|---|---|---|
| Labels, muted lines, headings (LOAD, TEMPERATURE…), units, gauge "%" | Pt10 = 13.33 px | 9.3–12 px |
| Secondary values (drive %, free GB, read/write, limits, fan name) | Pt12 = 16 px / Pt11 = 14.67 px for fan names | 9.3–12 px |
| Section titles (MEMORY, STORAGE, VRAM, POWER…), card titles | Pt14 = 18.67 px | 14.7 / 18.7 px |
| Main values (temps, W, MB used, RPM) | Pt16 = 21.33 px | 13.3–18.7 px |
| Gauge value, uptime, clock | Pt18 = 24 px (CPU gauge), Pt20 = 26.67 px | 18.7 / 26.7 px |

Card titles stay 18.67 px: "Asus ProArt X870E-Creator" has to fit in 380 px with its colour bars.

### Grid
Canvas 1280×400:
- Header y 0–36, divider at y 37. "SYSTEM MONITOR" Pt15, UPTIME label Pt10 + value Pt20, date Pt11 muted, clock Pt20. The notice keeps the centre area.
- Cards y 40–344 (304 tall), x: system 10–390, GPU 1 398–702, GPU 2 710–1014, AI 1022–1270.
- Fans y 350–396 (46 tall), x = 10 + round(i·181.43), width 171 (as today).

Card contents (y relative to the card):

| Card | Layout |
|---|---|
| All cards | Title at 2 (Pt14), subtitle at 24 (Pt10), divider at 44 |
| System 380 | Gauge 80 px at (16, 50), value Pt18. TEMPERATURE heading at (112, 50); 4 StatCells (CPU, Tctl, Board, VRAM) 63 px apart at y 70: label Pt10, value Pt16 at +16. Divider 134. MEMORY line 138: title Pt14, then "65536 MB · DDR5" muted Pt10 after it, used MB Pt16 right-aligned; bar 10 px at 166. Divider 182. STORAGE title 186 (Pt14). Per drive (rows at 208 and 246): line 1 at Pt12: name, usage bar 8 px (x 96–176), "%", free "GB", temperature "°C"; line 2 at Pt10: "Read x MB/s", "Write y MB/s". Divider 284. NETWORK line 286: title Pt14, ▼ and ▲ values Pt12. Ends ≤ 304 |
| GPU 316 | Gauge 96 px at (16, 52), value Pt20. Right column x 128–300, 2 columns 86 px apart. TEMPERATURE heading 50, cells GPU / VRAM at 68 (value Pt16). POWER heading 112, cell Board at 130 (value Pt16). Divider 176. VRAM line 182: title Pt14, used MB Pt16 right-aligned. "Total 16384 MB · GDDR7" Pt10 at 210. Bar 10 px at 232 with peak line. Ends ≈ 250; the rest is padding |
| AI 224 | MODEL label Pt10 at 50; name Pt12 bold at 66, wrapping, max 2 lines (`TextWrapping=Wrap`, `MaxHeight` = 2 lines, `TextTrimming=CharacterEllipsis`). Divider 108. Per GPU (blocks at 112 and 170): "GPU n" Pt12 in GPU colour with power W Pt12 right-aligned; then VRAM bar 8 px + MB Pt12; then load bar 8 px + % Pt12. Divider 228. POWER title Pt14 at 232; CPU StatCell (value Pt16) at 252; "GPU 1 limit x%" and "GPU 2 limit y%" Pt10 labels / Pt12 values at 284 |
| Fan 171 × 46 | Name Pt11 bold in accent colour, left at x 10; RPM Pt16 Bahnschrift right-aligned with " RPM" muted Pt10; both on line y 4. Bar 8 px at y 32 from x 10 to w − 10. The title colour bars and the divider are dropped (no room); the coloured name keeps the accent |

The numbers are the starting grid. During implementation they may move by a few px after rendering, as long as the layout test passes and the spec sizes hold.

### Changes during implementation
The grid above was the starting point. Rendering it and running the layout test changed these:
- **Card widths:** GPU cards are 304 px (not 316) and the AI card is 248 px (not 224). At 224 px the AI card's "GPU 1 limit 100%" and "GPU 2 limit 100%" don't fit side by side, and the GPU cards had spare width. The limits row is 224 px wide (x 12–236), 4 px wider than the card's other rows on each side.
- **Card headers:** the subtitle sits at y + 22 and the divider at y 42 in every card (2 px higher than planned).
- **System card:** the memory total moves into the subtitle ("AMD Ryzen 9 9950X3D · 16C/32T · 64 GB DDR5"; 64 GB = 65536 MB, so nothing is lost). The MEMORY bar (8 px) sits on the title line between "MEMORY" and the used MB. The LOAD gauge is 68 px with a Pt16 value. STORAGE and NETWORK titles are Pt12. Rows: temperatures 64, MEMORY 134, STORAGE 166, drives 187 / 231 (read/write at +21), NETWORK 280. Without these changes the card was about 20 px too short.
- **AI card:** blocks per GPU at 96 and 166 (name + W, then VRAM and Load rows with 80 px bars). POWER (title, then CPU W at Pt16, right-aligned) at 240, limits at 272. MODEL is one text block: a muted "MODEL" run plus the name, wrapping to two 21 px lines.
- **GPU card:** gauge 96 at (16, 64); temperatures at x 128 / 210; POWER at 116 / 134; VRAM divider at 194, title 200, total 228, bar 10 px at 256.

### Controls get size properties instead of reference constants
- `CardHeader`: new `SubtitleY` (default 24). Defaults become `TitlePt = 14`, `SubtitlePt = 10`.
- `RingGauge`: `ValueFontSize` stays; new `UnitPt` (default 10). The unit label is placed below the value using the measured value height, not `14·k`, so it doesn't collide at larger sizes.
- `StatCell`: new `LabelPt` (default 10), and the value offset is computed from the label height. `ValuePt` default becomes 16.
- `InlineStat`: `LabelPt` default 10, `Pt` default 12.
- `ValueUnit`: `UnitWidth` becomes a settable property (default 46). At Pt16 " MB" is ≈ 34 px, so 46 still fits.
- `MeterBar`: default `Height` 8; the peak line keeps "3 px beyond the bar" (computed from `ActualHeight`).
- `FanCard`: re-laid out as described above. `CardHeight` = 46.

Alternative: one global `LayoutTransform` scale (e.g. ×1.25) with cards reflowed. Rejected: the canvas is already full width, so scaling needs a new layout anyway, and per-role sizes give more where it matters (labels +25–43 %, main values +14–60 %).

### Header notice
Unchanged position (centred, 480 px, ellipsis), Pt11 bold. It sits between the uptime (ends ≈ 430) and the date (starts ≈ 1010).

### Removing the reference overlay
Remove `ReferenceOverlay` (PanelView.xaml), `ShowReference` (PanelView.xaml.cs), the F12 handler (MainWindow.xaml.cs), `--overlay` (App.xaml.cs, `PanelRenderer.Run(path)`), the `<Resource>` for `reference-panel.png` (csproj), and the GDI-offset comments that refer to it. `RingGauge.ValueYOffset` and `CardHeader.TextYOffset` were tuned against the reference and now default to 0. Centring is purely by measurement.

`--render out.png` stays. `MockData` stays as the mock values (its comment no longer says "the reference").

### Layout test
`tests/PcStatDisplay.Tests/PanelLayoutRenderTests.cs` (STA, like `ControlRenderTests`):
- Builds `PanelView` with `MainViewModel` mock data, and with a worst-case view model (every sensor null; or max values: 65536 MB used, 16384 MB VRAM, 100 % loads, 9999 RPM, 999.99 W, `12d 23:59:59`, a 60-character model name). Then it measures and arranges at 1280×400.
- Walks the visual tree:
  - every `TextBlock` has `FontSize ≥ 13.33`;
  - every text's bounds (via `TransformToAncestor(view)`) are inside the canvas and inside the card `Border` that contains it;
  - no two text bounds intersect, ignoring a value/unit pair in the same `ValueUnit`.
- Custom-drawn text (CardHeader, RingGauge) is checked through its size properties (`TitlePt`, `SubtitlePt`, `UnitPt`, `ValueFontSize`) and by its bounds inside its card.
- Writes the renders to the test output folder (as `Write_contact_sheet` does) for review.

The worst cases use the existing public `MainViewModel.ApplySnapshot`, `ApplyModel` and `ApplyClock`. No new view-model API is needed.

### Spec purpose
The `sensor-panel-display` purpose line ("matches the reference AIDA64 design") is out of date after this change. Update it when the change is archived/synced. Delta specs can't change it.

## Risks / Trade-offs

- [The system card is the tightest (content ends ≈ 300 of 304)] → the layout test catches overflow. If it doesn't fit, the first fallback is the gauge at 76 px and the MEMORY bar at 8 px. NETWORK stays in the card.
- [The fan names "Chassis 3" / "CPU OPT" with "1466 RPM" leave about 10 px spare in 171 px] → the RPM unit is a smaller muted size, and the test checks no overlap with 4-digit RPM.
- [Losing the pixel reference makes regressions harder to see] → the layout test plus `--render` PNGs replace it. The README screenshot is updated to the new design.
- [The AI card at 224 px is narrow for its values] → values are Pt12 (≥ 16 px), and the test checks "16384 MB" and "100%" fit.
- [Another change edits the same files] → `fit-panel-to-monitor` (MainWindow, F12 handler nearby) and `remember-screen-orientation` touch `MainWindow.xaml.cs`. Only the F12 lines overlap; apply after or merge by hand.

## Revision 2: large layout

### Decision
At 1 m+ the user wants labels ~24 px and main values ~40 px. That fits about half of the ~60 values. Options were pages that alternate, dropping duplicates, or dropping values. The user chose one page with fewer values and picked what stays (see proposal).

### Sizes and font
| Role | Size | Style |
|---|---|---|
| Labels, units, card titles | Pt18 = 24 px | `Lbl` / `Title` / `UnitRun` |
| Secondary values (network, disk rates, limit %) | Pt21 = 28 px | `Val2` |
| Uptime | Pt24 = 32 px | `Val` + size |
| Main values (temps, W, RAM/VRAM MB, clock, RPM, gauge values) | Pt30 = 40 px | `Val` (Tag "main") |

All panel text is Bahnschrift with `FontStretch=SemiCondensed` (Windows exposes it as a stretch of the Bahnschrift family; line spacing 1.2). A value and its unit are one TextBlock with two Runs: the number in the value size and the unit in `UnitRun` (24 px, muted). Power uses one decimal (`Fmt` "1").

### Grid
- **Header 0–48:**
  - UPTIME label (12, 12), value (92, 4);
  - network ▼ at x 330 and ▲ at x 600;
  - date and clock right-aligned 12 px from the edge.
  - The notice is a 560 px TextBlock at x 320 with the panel background, shown only when `Notice` is set, so it covers the network values meanwhile.
- **Cards y 52–298 (246 tall):** CPU x 10 (300), GPU 1 x 318 (370), GPU 2 x 696 (370), DISKS x 1074 (196).
- **CPU and GPU cards:**
  - title at (14, 3);
  - gauge 124 px at (10, 36), value 40 px, "LOAD" under it;
  - right column at x 146: labels at 36 / 114, values at 62 / 140;
  - the GPU second column is at x 258 for VRAM TEMP and x 288 for LIMIT;
  - RAM / VRAM row: label at y 206, 10 px bar at y 215, value right-aligned at y 192.
- **DISKS:** title "DISKS" + "MB/s"; per drive a name (Title style, white) and Read / Write rows, values right-aligned to x 182.
- **Fans y 304–396:** name at the top, value at 28, 8 px bar at 78.

### Gauge text
The value and the "LOAD" label are placed as one block centred on the ring: from the value's cap height to the label's baseline, with a 4 px gap, using 0.72 em as Bahnschrift's cap height. The label is condensed so it stays inside the ring's bottom opening.

### Layout test
The test is the same as in the first version, with these changes:
- the thresholds are 24 / 40 px;
- every Run is checked as well as each TextBlock;
- a TextBlock tagged "main" must be ≥ 40 px;
- ink is built run by run (`FormattedText.SetFontSize` / `SetFontWeight`), so a unit and a value in one TextBlock are measured as drawn;
- the header box is 0–50.

The tests run on one STA thread that owns an `Application` with the App.xaml dictionaries: the panel's XAML resolves its resources from the application.

### Risks / Trade-offs
- [Values are gone from the panel: Tctl, board and VRM temperatures, drive %, free and temperature, the LM Studio model] → user's choice. The sensor service still reads them, so they can come back later (e.g. as a second page) without service changes.
- [The LM Studio client still polls LM Studio for a model that is no longer shown] → follow-up: remove the client and the `lm-studio-status` capability, or bring the model back. To decide with the user.
- [A notice hides the network values while it is shown] → notices are rare (service down, failed action) and short (action notices clear after 10 s). When the service is down, the network shows `--` anyway.
- [The gauge label touches the ring's round caps at large values] → it stays inside the card; checked visually on `--render`.

### Revision 2b: bigger gauges and card stats
After revision 2 the user said the gauges and stats in the big cards were still too small, and the fans were fine. Changes:
- **Card widths:** GPU cards 380 px (x 318, 706), DISKS 176 px (x 1094), CPU unchanged at 300 px.
- **Gauges:** 160 px at (8, 34), value 56 px (Pt42), SemiCondensed so "100" fits inside the ring.
- **Stats beside the gauge:** 44 px (Pt33), at x 180 (and x 278 for the GPU's second column). Labels at y 34 / 114, values at y 58 / 138. The GPU temperature labels are "GPU" and "MEM" (values carry °C).
- **Power:** whole watts, so "250 W" fits a 96 px column.
- **RAM / VRAM row:** 12 px bar at y 214, value 40 px at y 194.

### Revision 2c: no storage card, bigger gauges
User feedback: "remove the storage card and make the load gauge bigger". Changes:
- **Storage card removed.** Its 184 px went to the three cards: CPU 416 px (x 10), GPU 414 px (x 434, 856).
- **Gauges:** now use the card's full height under the title: 206 px at (8, 36), value 72 px (Pt54), "LOAD" 28 px.
- **Right column at x 224:** stats at x 224 / 318 (labels at y 34 / 114, 44 px values at y 58 / 138). RAM/VRAM row: label "RAM MB" / "VRAM MB" at y 194 with a 76 × 10 px bar under it at y 226, and a 40 px number right-aligned (x 304–402) at y 192. The unit moved into the label so a 5-digit value fits.
- **Layout test:** now also fails when a TextBlock's text is wider than its own box (it would be cut off on screen).

### Revision 2d: styling
User feedback: "a bit more stylish". All sizes are unchanged. Additions:
- **Background:** vertical gradient #0C1018 → #05070A.
- **Header rule:** a 3 px line under the header (y 46), CPU → GPU 1 → GPU 2 colours, fading out at both ends.
- **Card headers:** a 5 × 21 px accent pill before each card title (title moved to x 27). An accent tint (accent → card colour, 13 % opacity, top 140 px) fades down from the top of each card. Fan cards get the same tint at 16 %.
- **Bars:** pill-shaped (radius = height / 2), with the fill clipped to the track.
- **Gauges:** a soft glow under the coloured arc: two wider strokes of the fill colour at 11 % and 22 % alpha. The colour on the arc's centre line is unchanged, so the threshold tests still hold.

### Revision 2e: fans inside their cards
User feedback: "regroup the fan cards under their main card". The user chose to put the fans inside the cards (one block per card) rather than in a row aligned under them. The CPU column has room for only 3 fans at full size, so the chassis fans go one per GPU card.
- **Card height:** 344 (y 52–396). The 6 px gap of the old fan row is absorbed.
- **Divider:** a 1 px line at y 248; fan strip at y 252.
- **CPU strip:** AIO pump, CPU, CPU OPT, 133 px each with a 6 px inset.
- **GPU strips:** "GPU fan" plus Chassis 3 (GPU 1) or Chassis 5 (GPU 2), 199 px each. The chassis fans are neutral grey (#A8B2C2).
- **Separators:** 1 px vertical lines between the fans.
- **`FanCard`:** gains `Framed` (false: no outline or tint) and `Inset`. The unit becomes lowercase " rpm" so "9999 rpm" fits 133 px.
- **`GpuCardModel`:** gains `CaseFanName` and `CaseFanRpm`.
- **Layout test:** counts 3 cards and ignores hidden borders.
