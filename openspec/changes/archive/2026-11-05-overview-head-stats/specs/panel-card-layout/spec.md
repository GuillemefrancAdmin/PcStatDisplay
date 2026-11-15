# Spec Delta

## ADDED Requirements

### Requirement: Head stats of overview cards
Each stat in the head of a CPU or GPU overview card SHALL be a placeholder that can show any single reading:
- **CPU:** stat 1 temperature, 2 power, 3 RAM (by default CPU, CPU package, RAM used).
- **GPU:** stat 1 temperature, 2 memory temperature, 3 power, 4 power limit, 5 VRAM (by default that GPU's readings).
- **Gauge variant:** stats 1 and 2 (CPU), or 1 and 3 (GPU).
- **Load gauge:** it SHALL stay the card's load.

An emptied stat SHALL show nothing while locked, and a dashed placeholder ("Click to add" or "+") while unlocked. A stat showing its default reading SHALL look as before. A stat showing another reading SHALL show it as a compact tile (name, value with unit) in the stat's area.

While the panel is unlocked:
- each head stat SHALL be outlined with dashes;
- a left click on it, or Canvas opened on it, SHALL offer the single-reading catalogue (the shown reading checked), **Empty** and **Default (<reading>)**;
- a choice SHALL apply at once.

Pressing a head stat SHALL NOT start moving the card. The choices SHALL be saved on lock with the card, and SHALL go back to the defaults when the card shows another content. An unknown saved reading SHALL show the default and be logged.

In a tile too narrow for its value, the number SHALL stay whole first: the unit moves to the name line, and the name ends with "…". The value SHALL be cut with "…" only when the number alone does not fit at 28 px.

#### Scenario: Choose a head stat
- **WHEN** the panel is unlocked and the user clicks POWER on a 6×4 CPU card and chooses Fans ▸ AIO pump
- **THEN** that stat shows the AIO pump speed; CPU TEMP and RAM MB are unchanged

#### Scenario: Back to default
- **WHEN** the user opens Canvas on that stat and chooses Default (CPU package)
- **THEN** it shows POWER as before

#### Scenario: Clear a head stat
- **WHEN** the user clicks CPU TEMP on a CPU card and chooses Empty, then locks the panel
- **THEN** the stat's area is a dashed placeholder while unlocked and blank once locked; the choice is kept after a restart

#### Scenario: Kept on lock
- **WHEN** the user locks the panel and restarts it
- **THEN** the card shows the chosen head stats

#### Scenario: Narrow GPU stat
- **WHEN** a GPU head stat (half width) shows Download at 125000 KB/s
- **THEN** it shows "125000" whole, with KB/s on the name line and the name shortened with "…"
