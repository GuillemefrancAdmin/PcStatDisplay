# Proposal

## Why

The panel always has a fixed header (uptime, network, date, clock) above the card grid, and it starts with a ready-made layout. The user wants two things:
- to start from a **blank canvas** (only empty placeholders) and build the panel from there;
- the **whole 1280×400 surface** to be free. Header-like strips become optional bars, and their placeholders are filled with cards like the rest of the panel.

## What Changes

- **Blank canvas by default:** on first start, and after **Reset panel**, the panel is empty and unlocked. It shows only dashed placeholders covering the whole surface: no header, no cards.
- **No fixed header:** the header is removed. Uptime, date and clock become single readings ("Clock" and "Date" are added; "Uptime" and "Net ▼/▲" exist), so they can go anywhere.
- **Optional bars**, combinable and each with its own placeholders:
  - **Header bar:** a 48 px strip at the top with 6 placeholders.
  - **Footer bar:** the same strip at the bottom.
  - **Vertical bar:** a 150 px column on the left or right, between the header and footer bars, with one placeholder per ~100 px of height.
  - **Bar contents:** right-clicking a bar placeholder (while unlocked) opens the single-reading catalogue and **Empty**.
  - **How bar cards look:** in the header and footer, a reading shows as one line (name, then value). The clock and date show only their value. In the vertical bar, readings show as the usual 1×1 tile.
  - **Locked:** empty bar placeholders are blank, and a thin colour rule separates each bar from the grid.
- **The grid fills the rest:** the number of columns and rows depends on the space the bars leave.
  - Cells stay ≥ 130 px wide and ≥ 105 px tall, up to 9 × 3.
  - **Examples:** no bars gives 9 × 3 taller cells. A header bar gives today's 9 × 3. Header and footer give 9 × 2. A vertical bar gives 8 columns.
  - Turning a bar on can make cards stop fitting. Those cards are shrunk to fit at their place, or removed if their top-left cell disappears, and each is logged.
- **Layout submenu** (unlocked only):
  - **Default layout:** today's look, with a header bar (uptime, net ▼, net ▲, date, clock) and the default cards.
  - **Blank canvas:** no bars, no cards.
  - **Header bar** and **Footer bar** (check items).
  - **Vertical bar** ▸ None / Left / Right.

  This replaces "Restore default cards" and "Remove all cards".
- **Saving:** bars and their placeholder contents are saved on lock with the grid.
- **Notices:** a notice (e.g. sensor service not running) shows as a banner across the top of the panel, since there's no header to hold it.
- **Moving the panel:** dragging a bar, a free cell or the background moves the panel window. Before, the header did this.

Assumptions (minor, recorded here):
- **Bar placeholder sizes:** 6 in the header and footer (≈ 203 px each). The vertical bar is 150 px wide and gets 3 placeholders without header/footer, or 2 with both.
- **Bar contents:** single readings only, not overviews or groups.
- **Upgrade from earlier versions:** a saved grid without bars loads as before, with no bars (so no header). **Layout ▸ Default layout** brings back the header bar.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-card-layout`:
  - "Card grid": the grid's area and size come from the bars.
  - "Adding, changing and removing cards": the Layout submenu changes.
  - "Layout saved on lock": the default is the blank canvas, and bars are saved.
  - **Added:** "Panel bars" and "Blank canvas".
- `panel-controls`:
  - "Right-click menu": Layout items.
  - "Manual positioning": what drags the panel.
  - "Reset panel": resets to the blank canvas.
- `sensor-panel-display`:
  - "Panel structure": no fixed header; bars, grid and notice banner.
  - "Readable layout": the grid and bars replace the header and fixed cards.

## Impact

- **New `Layout/PanelBars.cs`:** which bars are on, their slots, and the default header bar.
- **New `Layout/CanvasGeometry.cs`:** bar and grid rectangles, columns and rows, from the bars.
- **`GridGeometry`:** becomes an instance (area, columns, rows).
- **`CardGrid`:** its column and row counts become instance values, plus `WithBounds`.
- **`SensorCatalog`:** adds `sys.clock` and `sys.date`.
- **New controls:** `Controls/BarView.cs` (bar strip, slot cells, one-line `BarItem`).
- **Changed controls:** `CardView` and `CardVisuals` use the instance geometry.
- **`PanelView`:**
  - the header XAML is removed;
  - a notice banner is added;
  - `Apply(grid, bars, …)`.
- **`MainWindow`:** Layout submenu, bar slot menus, save and reset.
- **`PanelSettings`:** gains `Bars`. A null `Grid` now means the blank canvas.
- **Tests:** geometry, bars, `WithBounds`, editing (bars, blank canvas, reset), and render tests for every bar combination, with worst-case values.
- **`README.md`:** layout section and screenshot.
