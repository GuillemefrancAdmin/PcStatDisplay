# Tasks

## 1. Model

- [x] 1.1 `GridCard.Slots`, `CardGrid.SetSlot`; `Resize`/`Show` keep slots; `Normalise` clears unknown slot ids. Verify with `CardGridTests` (grow, keep, normalise, JSON round trip).

## 2. Drawing and menus

- [x] 2.1 `CardView`: overview head at design size in its cells (no scaling), separator lines, slot cells (tile, dashed `FreeCell` while unlocked, blank while locked) with the slot menu. Verify with tests: a CPU 4×3 card has scale 1 and 6 slot cells; unlocked it shows 6 dashed placeholders; locked it shows none.
- [x] 2.2 `PanelView.Apply(..., slotMenu)` and `MainWindow.SlotMenu` (catalogue groups + Empty). Verify with `LayoutEditingTests`: fill a placeholder, Empty it, then lock and restart keeps it.

## 3. Tests and docs

- [x] 3.1 `PanelLayoutRenderTests`: big overview cards with all placeholders filled (worst case) and empty (unlocked). Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 3.2 Update `README.md` ("Building your layout": placeholders in big CPU/GPU cards). Verify the text matches the spec.

## 4. Integration check

- [ ] 4.1 On the bar screen: make a CPU card 4×3, fill placeholders by right-click, lock (empty placeholders become blank), restart (kept).
