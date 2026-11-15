# Tasks

## 1. Model
- [x] 1.1 `HeadStats`, `GridCard.Head` and `HeadAt`, `CardGrid.SetHead`, `Show` resets the head, `Normalise` handles unknown readings, `CanvasTarget.HeadSlot`. Verify with `HeadStatTests`.

## 2. Visuals
- [x] 2.1 `CardVisuals`: head stats through `HeadStat` (default look or compact tile, hit zone, dashed outline while unlocked), for the head and gauge variants. `StatTile` narrow-tile fallbacks. Verify with the render cases `+headN` (`dotnet test`).

## 3. Interaction
- [x] 3.1 Canvas section "<card> stat" (the readings plus Default (…)); a click on a head stat opens the same; a press on a head stat doesn't drag the card. Verify with `LayoutEditingTests.Head_stats_of_cpu_and_gpu_cards_are_placeholders`.

## 3b. Empty (added after user feedback)
- [x] 3.2 Empty for head stats (`HeadStats.Cleared`): a dashed placeholder while unlocked, blank once locked, kept on save. Verify with `LayoutEditingTests`, `HeadStatTests` and the render cases `+headempty`.

## 4. Docs
- [x] 4.1 README: head stats are placeholders.

## 5. Integration check
- [ ] 5.1 On the bar screen:
  1. click CPU TEMP and choose another reading;
  2. right-click ▸ Canvas on RAM and choose another reading;
  3. Empty one, then use Default to put one back;
  4. lock and restart.
