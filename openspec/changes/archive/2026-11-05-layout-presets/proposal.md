# Proposal: Layout presets for common uses

## Why

Building a layout from the blank canvas takes many clicks. The only ready-made layout is **Default layout** (three overviews and fans). Users have typical needs, such as watching the GPU while gaming, VRAM while serving a local model, or temperatures while tuning. A ready layout per need gives a good screen in one click, which the user can then adjust.

## What Changes

- **New menu item:** Canvas ▸ **Layout presets ▸**, right after Default layout and Blank canvas. It lists 10 predefined layouts, each with a one-line tooltip:

  | # | Preset | For | Focus |
  |---|---|---|---|
  | 1 | **Gaming** | playing | GPU 1 card with its fans inside, CPU card, GPU load gauge, AIO and CPU fans |
  | 2 | **Streaming** | playing and broadcasting | CPU and GPU 1 cards, network card, upload in the header, recording drive writes |
  | 3 | **AI server** | local models (LM Studio) | both GPU cards (VRAM, power), loaded model, drive reads, GPU fans, board and VRM temperatures |
  | 4 | **Rendering** | CPU-heavy work (render, compile) | big CPU card with Tctl, VRM and fans inside, GPU 1 card, drive writes and free space |
  | 5 | **Overclocking** | tuning and stress tests | three overview cards, every temperature in the header, every power reading and limit in the footer |
  | 6 | **Thermals** | cooling and noise | Fans card, every temperature tile, loads and power in a row |
  | 7 | **Storage** | NAS and file transfers | Storage card, usage gauges for both drives, drive temperatures, network |
  | 8 | **Downloads** | network transfers | big Download and Upload tiles, drive writes and free space |
  | 9 | **Desk clock** | a glance from across the room | big clock, date and uptime, CPU / GPU load and temperature, RAM |
  | 10 | **Dashboard** | everything at once | three overview cards, standard header, fans and drive temperatures in a footer |

- **Applying a preset:**
  - It replaces the cards and bars at once, like Default layout. That includes the bars' readings, readings placed inside cards, and head stats, which go back to their defaults.
  - It is saved on lock, like any edit.
  - It is available only while unlocked.
- **Fit:** every preset fits its own bars' grid (18×5 under a header bar, 18×4 with header and footer, 18×5 with no bars). Its contents keep the readability rules (text ≥ 24 px, values ≥ 28 px, nothing overlapping or leaving its card).

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `panel-card-layout`:
  - new requirement "Layout presets";
  - "Canvas menu" gains the Layout presets item in its layouts section.

## Impact

- **Code:**
  - new `Layout/LayoutPresets.cs` (preset records: id, name, tooltip, `CardGrid`, `PanelBars`);
  - `MainWindow`: the Layout presets submenu, which applies through `EditLayout`, is disabled while locked, and is rebuilt with the Canvas menu.
- **Tests:**
  - preset validity: unique ids; every content and reading known; every card fits its bars' grid with nothing dropped by `WithBounds` or `Normalise`; no warnings;
  - render cases per preset (worst case and missing values);
  - a `LayoutEditingTests` case: the menu lists 10 presets; choosing one shows its cards and bars; it is saved on lock; it is disabled while locked.
- **Docs:** the README "Building your layout" section lists the presets.
- **Dependency:** this change builds on the active changes `finer-square-grid`, `card-resize-handles`, `overview-head-stats` and `card-inner-grid` (placed readings and the latest Canvas menu). Archive them first.
- **Out of scope:**
  - user-saved custom presets;
  - importing or exporting layouts;
  - per-monitor presets.
