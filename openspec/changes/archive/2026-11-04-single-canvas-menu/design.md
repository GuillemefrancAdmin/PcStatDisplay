# Design

## Context

Today (from `blank-canvas-and-bars`):
- **Element menus:** `PanelView.Apply` takes `cardMenu`, `cellMenu`, `slotMenu` and `barSlotMenu`, and sets them as `ContextMenu` on cards, free cells and placeholders while unlocked. WPF opens the nearest element's menu, otherwise the window's.
- **Window menu:** `MainWindow.BuildMenu()` has "Lock panel" and "Layout" (Default layout, Blank canvas, Header bar, Footer bar, Vertical bar) at the top level.

## Decisions

### Targets instead of element menus
`Layout/CanvasTarget.cs` defines what a right-click hit:
```csharp
public abstract record CanvasTarget
{
    public sealed record Card(int Index) : CanvasTarget;
    public sealed record Cell(int Col, int Row) : CanvasTarget;
    public sealed record CardSlot(int Index, int Slot) : CanvasTarget;
    public sealed record BarSlot(BarKind Kind, int Slot) : CanvasTarget;
}
```
`PanelView`, `CardView` and `BarView` set `Tag` to a target on each element: the `CardView` itself, slot tiles and free placeholders inside a card, grid `FreeCell`s, and bar slot elements. `Apply` keeps only `onMove`; its menu parameters are removed. Tiles get a transparent background so a right-click anywhere on them finds their target.

### One Canvas submenu
- **Top level:** `BuildMenu()` puts `_canvasItem` ("Canvas") first, followed by the panel items; "Lock panel" and "Layout" move inside Canvas.
- **Finding the target:** `MainWindow.ContextMenuOpening` (raised before the window's menu opens, with `e.OriginalSource` the element under the pointer) walks up the visual tree to the first `FrameworkElement` whose `Tag` is a `CanvasTarget`, and keeps it as `_menuTarget` (null for the background). Logical parents are used for `Run`s.
- **`FillCanvasMenu()`:** runs from the menu's `Opened` handler, and rebuilds Canvas:
  1. if unlocked and there is a target: a disabled heading item ("<Label> card", "Free cell", "Placeholder"), the target's items (built by the existing helpers: `AddCatalogue`, the size submenus, `ReadingMenu` items), then a separator;
  2. Lock panel (the existing check item);
  3. a separator, then Default layout and Blank canvas;
  4. a separator, then Header bar, Footer bar and Vertical bar.

  Items 3 and 4 are disabled while locked.
- **`ReadingMenu`:** now adds its items to a parent `ItemsControl` instead of returning a `ContextMenu`.
- **Test hook:** an internal `MenuItem CanvasMenuFor(DependencyObject? source)` sets the target from an element, fills Canvas and returns it. `ContextMenuOpening` uses the same target lookup.

### Tests
`LayoutEditingTests` opens the Canvas menu "on" an element (`CanvasMenuFor(card)` / free cell / placeholder / bar slot / null) and clicks items in it, checking that:
- locked: no element section, layout and bar items disabled;
- the background shows no element section;
- the card heading names the card.

Render tests don't depend on menus.

## Risks / Trade-offs

- [One more click for element actions (Canvas ▸ Show instead of Show)] → the user asked for a single entry point. The element section is first inside Canvas, so it's one level deeper than before.
