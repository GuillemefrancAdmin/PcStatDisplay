# Proposal

## Why

Canvas editing is spread over five menus:
- the panel menu has "Lock panel" and "Layout";
- a card opens Show / Size / Remove;
- a free cell opens Add card;
- each placeholder (in a card or a bar) opens the reading list.

The user wants **one menu** as the single entry point for every canvas change and setup.

## What Changes

- **One Canvas submenu:** the panel menu gets **Canvas ▸**, which holds everything about the canvas:
  - **What you right-clicked** (only while unlocked), shown first, under a heading naming it:
    - a card: **Show ▸**, **Size ▸**, **Remove**;
    - a free cell: **Add card ▸**;
    - a placeholder in a card or a bar: the reading groups ▸ and **Empty**.
  - **Lock panel** (moved here from the top level). It still locks the position, and saves the layout.
  - **Default layout**, **Blank canvas** (from the former Layout submenu).
  - **Header bar**, **Footer bar**, **Vertical bar ▸** None / Left / Right.
- **No separate menus:** right-clicking anywhere opens the same panel menu. Cards, free cells and placeholders no longer have menus of their own; what was right-clicked only changes the first section of Canvas.
- **Top level:** "Lock panel" and "Layout" leave it. It becomes: Canvas, Move to monitor, Identify monitors, Rotate screen, Turn panel left on portrait screens, Reset panel, Restart panel, Restart sensor service, Close panel.
- **While locked:** Canvas shows only **Lock panel** (checked) followed by the layout and bar items, disabled.

Assumptions (minor, recorded here):
- **Reset panel stays at the top level:** it also resets the position and monitor, not just the canvas.
- **Dragging:** works as before. Dragging a card moves it; dragging a bar, a free cell or the background moves the panel.
- **Dependency:** this change builds on `blank-canvas-and-bars` (not archived yet). Archive that one first.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-controls`: "Right-click menu" (top-level items, Canvas submenu) and "Position lock" ("Lock panel" now sits under Canvas).
- `panel-card-layout`:
  - **Added:** "Canvas menu".
  - **Modified:** "Resizing cards", "Adding, changing and removing cards", "Edit mode while unlocked", "Placeholders in overview cards" and "Panel bars" now use the Canvas menu, instead of menus on the elements.

## Impact

- **New `Layout/CanvasTarget.cs`:** what a right-click hit (card, free cell, card placeholder, bar placeholder).
- **`PanelView`, `CardView`, `BarView`:** elements carry a `CanvasTarget` in `Tag` instead of a `ContextMenu`. `Apply` loses its menu parameters.
- **`MainWindow`:** a Canvas submenu filled on every open from the target under the pointer (`ContextMenuOpening`). The old element menus are removed.
- **Tests:** `LayoutEditingTests` drives the Canvas menu for a target. Render tests are unchanged.
- **`README.md`:** menu table and "Building your layout".
