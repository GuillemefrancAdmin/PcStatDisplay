# Tasks

## 1. Model

- [x] 1.1 `ResizeEdge`, `GridGeometry.Resize` (snap to cell lines, min 2×1, clamp to the grid) and `CardGrid.Reframe`. Verify with `GridResizeTests` and `CardGridTests`.

## 2. Resize grips

- [x] 2.1 `PanelView`: eight grips per card while unlocked (cursors, corner mark), resize drag with a snapped preview (accent / red), Esc and lost capture cancel, `onResize`. Add test hooks. `MainWindow` passes `onResize` (Reframe). Verify with `LayoutEditingTests`: right edge accepted; top-left corner moves the card; a drop over a neighbour is refused; no grips while locked.

## 3. Responsive overviews

- [x] 3.1 `CardView`: an overview bigger than its head always shows its placeholders (empty or filled), head at scale 1. Verify with `LayoutEditingTests` (`Big_overview_cards_always_show_their_placeholders`).
- [x] 3.2 No "Add placeholder" item (revised after user feedback: placeholders stay visible). Emptying the last reading keeps the placeholders.

## 4. Tests and docs

- [x] 4.1 `PanelLayoutRenderTests`: "+slots" cases cover big overviews. Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 4.2 Update `README.md` (resize grips, placeholders always shown). Verify the text matches the specs.

## 4b. Click to add (added after user feedback)

- [x] 4.3 `MainWindow.AddMenuFor`: a left click on an empty placeholder (free cell, empty card or bar slot) opens the catalogue / readings at the pointer; "Click to add" text. Verify with `LayoutEditingTests.Clicking_an_empty_placeholder_opens_what_can_go_there`.

## 5. Integration check

- [ ] 5.1 On the bar screen:
  1. resize cards from every edge and corner (outline, refusal over a neighbour, Esc);
  2. grow a CPU card to 9×5: placeholders appear in the new area;
  3. fill one;
  4. empty it again (placeholder stays);
  5. click a free "+" and place a card; click an empty placeholder and fill it;
  6. lock and restart.

## Workflow follow-up

- Archive `finer-square-grid` before this change.
