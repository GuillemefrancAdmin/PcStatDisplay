# Tasks

## 1. Targets

- [x] 1.1 `CanvasTarget`, with `Tag` targets on cards, card placeholders, grid free cells and bar placeholders. Remove the element `ContextMenu`s and the menu parameters of `PanelView.Apply` / `CardView` / `BarView`. Verify that the solution builds and the render tests pass.

## 2. Canvas menu

- [x] 2.1 `MainWindow`:
  - "Canvas" at the top level, with "Lock panel" and the Layout items moved into it;
  - `ContextMenuOpening` finds the target, and `FillCanvasMenu` builds the element section (card / free cell / placeholder) plus the lock, layout and bar items, with layout and bar items disabled while locked;
  - `CanvasMenuFor` for tests.

  Verify with `LayoutEditingTests`, rewritten to use Canvas: card, free cell, placeholder and bar slot sections; background; locked.

## 3. Docs

- [x] 3.1 Update `README.md` (menu table: Canvas; "Building your layout": every change goes through Canvas). Verify the text matches the specs.

## 4. Integration check

- [ ] 4.1 On the bar screen:
  1. right-click a card, a free cell, a placeholder, a bar and the background, and check Canvas each time;
  2. lock (Canvas shows only Lock plus disabled items);
  3. unlock again.
