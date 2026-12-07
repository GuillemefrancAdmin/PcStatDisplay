# Spec Delta

## Purpose

Lets the user turn a group of cards on the canvas into their own named overview, by tracing a zone around them. They can then place independent copies of it anywhere, like the built-in overviews.

## ADDED Requirements

### Requirement: Zone tool
While unlocked, Canvas ▸ **Create overview from zone** SHALL start the zone tool. The user presses and drags on the canvas to trace a rectangle, which snaps to whole cells and shows as an outline. Escape, a right click, or locking the panel SHALL cancel the tool and change nothing. While locked, the item SHALL be disabled.

#### Scenario: Trace a zone
- **WHEN** the user chooses Create overview from zone and drags from cell (2, 1) to cell (7, 3)
- **THEN** an outline covering columns 2–7 and rows 1–3 follows the pointer, snapped to the cells

#### Scenario: Cancel
- **WHEN** the zone tool is active and the user presses Escape
- **THEN** the tool ends, no outline remains, and the canvas is unchanged

### Requirement: Zone grows to whole cards
When the user releases the drag, the zone SHALL grow to the smallest rectangle that holds every card it touches, so no card is cut. Separators and lines SHALL NOT be taken into a zone. A zone that touches no card SHALL change nothing, and the panel says so.

#### Scenario: Card partly inside
- **WHEN** the traced zone covers columns 0–3 and a 2×2 card spans columns 3–4
- **THEN** the zone grows to columns 0–4 and holds that card whole

#### Scenario: Empty zone
- **WHEN** the user traces a zone over free cells only
- **THEN** nothing is created and the panel says the zone holds no card

### Requirement: Saving a custom overview
After the zone is traced, the panel SHALL ask for a name, suggesting "Overview N" (the first unused number). Confirming SHALL save the custom overview at once. On the canvas, its cards SHALL become one zone overview card covering the zone, as one undoable step. Cancelling SHALL change nothing.

#### Scenario: Save
- **WHEN** the user traces a zone around a GPU 1 load card and a GPU 1 fan card and confirms the name "GPU 1 cooling"
- **THEN** "GPU 1 cooling" is saved, the two cards become one card covering the zone, and Undo brings back the two separate cards

#### Scenario: Cancel naming
- **WHEN** the name dialog is cancelled
- **THEN** no overview is saved and the cards stay separate

### Requirement: Saved overviews are kept
Saved custom overviews SHALL be kept for the current Windows user with the panel settings. Each holds its name, its cell size, its size in cells, and each card with its zone-relative cells, content, readings, labels and styles. They are saved at once, also while locked, and stay through restarts, layout changes and Blank canvas. Reset panel SHALL remove them. Settings without custom overviews SHALL load as before.

#### Scenario: Survives a restart
- **WHEN** the user saves "GPU 1 cooling", then restarts the panel
- **THEN** "GPU 1 cooling" is still in the catalogue's My overviews group

### Requirement: Placing a custom overview
The card catalogue (Add card, click to add, Show) SHALL offer a **My overviews** group listing the saved custom overviews by name, or "(none)" disabled when there are none. Picking one SHALL place an independent copy as one card with its top-left at that cell, at its saved size, if it fits there. If it doesn't fit, nothing is added.

#### Scenario: Place a copy
- **WHEN** the user clicks a free cell with room and chooses My overviews ▸ GPU 1 cooling
- **THEN** a zone overview card with the same cards in the same arrangement appears with its top-left at that cell

#### Scenario: No room
- **WHEN** the free space at the cell is smaller than the overview
- **THEN** nothing is added

### Requirement: Copies are independent
A placed zone overview card SHALL hold its own copy of the cards. Renaming, deleting or re-saving a custom overview SHALL NOT change cards already on the canvas, and changing a placed card SHALL NOT change the saved overview.

#### Scenario: Delete the saved overview
- **WHEN** two copies of "GPU 1 cooling" are on the canvas and the user deletes it from My overviews
- **THEN** both copies stay on the canvas unchanged, and the catalogue no longer lists it

### Requirement: Managing custom overviews
Canvas ▸ **My overviews ▸** SHALL list each saved custom overview, with **Rename…** and **Delete** in its submenu, or "(none)" disabled when there are none. Both act at once, also while locked. Names SHALL be non-empty and unique; a duplicate or empty name SHALL be refused with a message.

#### Scenario: Rename
- **WHEN** the user renames "Overview 1" to "Thermals strip"
- **THEN** the catalogue's My overviews group lists "Thermals strip"

### Requirement: Zone overview card behaviour
A zone overview card SHALL be one card: it is moved, duplicated, removed and made plain as a whole, and its cards are drawn inside it at their relative cells with their own content, variant and style. Its size SHALL be fixed to its contents (no resize grips; Size shows only its size). Clicks on its cards SHALL act on the zone overview card.

#### Scenario: Move as one
- **WHEN** the user drags a zone overview card three columns to the right
- **THEN** all its cards move together, keeping their arrangement

### Requirement: Zone overview card menu
While unlocked, the menu opened on a zone overview card SHALL be headed by its name and offer **Rename…**, **Plain (no background)**, **Duplicate**, **Ungroup** and **Remove**. Rename changes only that card's name. Ungroup SHALL replace it with its cards as separate cards at the same cells, as one undoable step.

#### Scenario: Ungroup
- **WHEN** the user chooses Ungroup on a zone overview card holding a GPU 1 load card and a GPU 1 fan card
- **THEN** the two cards are separate cards on the canvas at the same cells and can be moved on their own

### Requirement: Zone overview cards in layouts
Zone overview cards SHALL be saved on lock, stored in My layouts slots, exported and imported, undone and redone like any card. When the cell size changes, or a layout from another cell size is loaded, the card and its cards SHALL be converted together like the canvas's cards. Cards that no longer fit are dropped and the conversion is logged. A zone card left with no card is removed. Flip SHALL move the card to its mirror cells and keep its contents' arrangement.

#### Scenario: Cell size change
- **WHEN** a zone overview card made on Medium cells is on the canvas and the user switches to Large cells
- **THEN** the card and its cards are shown on Large cells, keeping their arrangement as closely as the cells allow

#### Scenario: Placing on another cell size
- **WHEN** an overview saved on Medium cells is placed while the canvas is on Small cells
- **THEN** the placed copy is converted to Small cells like a layout loaded from Medium cells
