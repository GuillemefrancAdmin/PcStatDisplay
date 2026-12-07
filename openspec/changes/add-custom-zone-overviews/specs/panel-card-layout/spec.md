# Spec Delta

## MODIFIED Requirements

### Requirement: Canvas menu
The panel menu's **Canvas** submenu SHALL be the single place for every change to the canvas. It SHALL contain, in this order:
1. while the panel is unlocked and the menu was opened on an element, a section for that element, headed by its name:
   - **a card** (e.g. "GPU 1 card"): **Show ▸** the catalogue, **Size ▸** (see "Resizing cards"), **Plain (no background)** (see "Plain cards"), **Duplicate**, **Remove**;
   - **a zone overview card** (headed by its name): **Rename…**, **Plain (no background)**, **Duplicate**, **Ungroup**, **Remove** (see `custom-overviews`);
   - **a free cell** ("Free cell"): **Add card ▸** the catalogue (with its **My overviews** group), **Add horizontal separator**, **Add vertical separator**;
   - **a separator** (e.g. "Horizontal separator"): **Fill with ▸**, **Clear readings**, **Size ▸**, **Plain (no colour line)**, **Duplicate**, **Remove**;
   - **a placeholder in a card or a separator, or a reading in a separator** ("Placeholder"): one submenu per single-reading group (the current reading checked) and, for a filled one, **Empty**;
2. **Lock panel** (see `panel-controls`, "Position lock"), **Undo** and **Redo** (see "Undo and redo");
3. **Default layout**, **Blank canvas**, **Layout presets ▸** (see "Layout presets"), **My layouts ▸** (see "My layouts"), **Create overview from zone** and **My overviews ▸** (see `custom-overviews`), **Fill empty space with ▸** (see "Filling empty space") and **Flip layout ▸** (see "Flipping the layout");
4. **Cell size ▸** Extra small / Small / Medium / Large / Extra large (see "Cell size"), **Temperatures in °F** (see "Temperature unit"), **Network in Mbit/s** (see "Network speed unit"), **Show peak markers** (see "Peak markers"), **24-hour clock** (see "Clock format") and **Brightness ▸** (see "Brightness").

The element section SHALL reflect the element under the pointer when the menu was opened. Opening the menu on the background or with the panel locked SHALL show no element section. Every item SHALL act at once, as described in the requirements below. While locked, items 3 and 4 SHALL be disabled, except Temperatures in °F, Network in Mbit/s, Show peak markers, 24-hour clock, Brightness, My overviews and My layouts (where only Load is disabled).

#### Scenario: Card actions
- **WHEN** the panel is unlocked and the user right-clicks a Tctl card
- **THEN** Canvas starts with "Tctl card" followed by Show, Size, Plain (no background), Duplicate and Remove, then Lock panel, the layouts and the cell size

#### Scenario: Free cell
- **WHEN** the panel is unlocked and the user right-clicks a free cell
- **THEN** Canvas starts with "Free cell", Add card, Add horizontal separator and Add vertical separator

#### Scenario: Background
- **WHEN** the user right-clicks the panel background
- **THEN** Canvas shows Lock panel, Undo, Redo, Default layout, Blank canvas, Layout presets and Cell size, with no element section

#### Scenario: Zone overview card actions
- **WHEN** the panel is unlocked and the user right-clicks a zone overview card named "GPU 1 cooling"
- **THEN** the menu is headed "GPU 1 cooling" and offers Rename…, Plain (no background), Duplicate, Ungroup and Remove
