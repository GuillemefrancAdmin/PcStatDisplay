# Proposal: Head stats of CPU / GPU cards are placeholders

## Why

The head of a CPU or GPU card shows fixed stats: CPU TEMP, POWER and RAM MB (GPU: temperature, memory temperature, power, power limit, VRAM). The user wants to choose what each one shows, the same way as any other placeholder on the canvas.

## What Changes

- **Head stats become placeholders:** each stat in the head of a CPU / GPU card can show any single reading.
  - CPU: 0 temperature, 1 power, 2 RAM.
  - GPU: 0 temperature, 1 memory temperature, 2 power, 3 power limit, 4 VRAM.
  - The gauge variant (4×3) shows stats 0 and 1 (CPU) or 0 and 2 (GPU).
  - The gauge itself (load) is unchanged.
- **Choosing a reading:**
  - While unlocked, each head stat is outlined with dashes.
  - A **click** on it, or right-click ▸ **Canvas**, opens the single-reading catalogue (the shown reading checked), **Empty** (clears the stat: a dashed placeholder while unlocked, blank once locked) and **Default (…)**, which puts the stat's reading back.
  - The default reading keeps today's look; another reading shows as a compact tile in the stat's area.
- **Saving:** the choices are saved on lock with the card (`head` in panel-settings.json, only the stats that differ from the default). They go back to the defaults when the card shows another content.
- **Very narrow tiles** (the GPU head's half-width stats):
  - the whole number comes first: the unit moves to the name line, and the name ends with "…" if needed;
  - the value itself is cut with "…" only as a last resort.

## Capabilities

### Modified Capabilities
- `panel-card-layout`: new requirement "Head stats of overview cards"; "Canvas menu" gains the head stat section.

## Impact

- **Model:**
  - `GridCard.Head` and `HeadAt`;
  - `HeadStats` (defaults per content);
  - `CardGrid.SetHead`; `Show` resets the head; `Normalise` drops unknown readings;
  - `CanvasTarget.HeadSlot`.
- **Visuals:** `CardVisuals.OverviewHead` and `OverviewGauge` draw each stat through `HeadStat`. `StatTile` gets the narrow-tile fallbacks.
- **Window:**
  - `MainWindow`: the Canvas section for a head stat and `AddMenuFor` for head stats;
  - `PanelView`: a press on a head stat doesn't start a card drag.
- **Tests:** `HeadStatTests`, `LayoutEditingTests.Head_stats_of_cpu_and_gpu_cards_are_placeholders`, and render cases `+headN` (every reading in every stat position, worst case).
