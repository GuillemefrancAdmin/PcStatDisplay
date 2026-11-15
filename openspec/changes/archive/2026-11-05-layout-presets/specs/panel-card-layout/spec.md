# Spec Delta

## ADDED Requirements

### Requirement: Layout presets
The panel SHALL offer 10 predefined layouts in Canvas ▸ **Layout presets ▸**, in this order: Gaming, Streaming, AI server, Rendering, Overclocking, Thermals, Storage, Downloads, Desk clock, Dashboard. Each item SHALL show a one-line tooltip saying what the preset is for.

While the panel is unlocked, choosing a preset SHALL replace the cards and bars at once with the preset's:
- the bars and their readings;
- the cards, at their cells;
- readings placed inside overview cards;
- head stats at their defaults.

The new layout SHALL be saved on lock, like any other edit. While locked, the presets SHALL be disabled.

Every preset SHALL fit the grid its bars leave: no card is dropped or shrunk when it is applied. Every preset SHALL use only known contents and readings. Every preset SHALL meet the readability rules with worst-case and missing values: text ≥ 24 px, values ≥ 28 px, nothing overlapping or leaving its card.

#### Scenario: Apply a preset
- **WHEN** the panel is unlocked and the user chooses Canvas ▸ Layout presets ▸ AI server
- **THEN** the panel shows the AI server bars and cards: both GPU cards, the loaded model, the GPU fans and drive reads

#### Scenario: Saved on lock
- **WHEN** the user applies Desk clock, then locks the panel and restarts it
- **THEN** the panel shows the Desk clock layout

#### Scenario: Locked
- **WHEN** the panel is locked and the user opens Canvas ▸ Layout presets
- **THEN** every preset is disabled

#### Scenario: Preset with a footer
- **WHEN** the user applies Overclocking
- **THEN** the panel shows a header with every temperature, a footer with every power reading and limit, and three overview cards on the 18 × 4 grid between them

## MODIFIED Requirements

### Requirement: Canvas menu
The panel menu's **Canvas** submenu SHALL be the single place for every change to the canvas. It SHALL contain, in this order:
1. while the panel is unlocked and the menu was opened on an element, a section for that element, headed by its name:
   - **a card** (e.g. "GPU 1 card"): **Show ▸** the catalogue, **Size ▸** (see "Resizing cards"), **Remove**;
   - **a free cell** ("Free cell"): **Add card ▸** the catalogue;
   - **a placeholder in a card or a bar** ("Placeholder"): one submenu per single-reading group (the current reading checked) and **Empty**;
2. **Lock panel** (see `panel-controls`, "Position lock");
3. **Default layout**, **Blank canvas** and **Layout presets ▸** (see "Layout presets");
4. **Header bar** and **Footer bar** (check items) and **Vertical bar ▸** None / Left / Right.

The element section SHALL reflect the element under the pointer when the menu was opened. Opening the menu on the background or with the panel locked SHALL show no element section. Every item SHALL act at once, as described in the requirements below. While locked, items 3 and 4 SHALL be disabled.

#### Scenario: Card actions
- **WHEN** the panel is unlocked and the user right-clicks a Tctl card
- **THEN** Canvas starts with "Tctl card" followed by Show, Size and Remove, then Lock panel, the layouts and the bars

#### Scenario: Free cell
- **WHEN** the panel is unlocked and the user right-clicks a free cell
- **THEN** Canvas starts with "Free cell" and Add card

#### Scenario: Background
- **WHEN** the user right-clicks the panel background
- **THEN** Canvas shows Lock panel, Default layout, Blank canvas, Layout presets and the bars, with no element section
