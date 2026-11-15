# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking anywhere on the panel SHALL open a menu at the pointer with the items "Lock position", "Move to monitor", "Identify monitors", "Restart panel", "Restart sensor service" and "Close panel", styled to match the panel's dark theme. Pressing Esc or clicking elsewhere SHALL close it without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks a tile on the panel
- **THEN** the menu opens at the pointer with the six items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

## ADDED Requirements

### Requirement: Identify monitors
"Identify monitors" SHALL show, on every connected monitor, a label with that monitor's number (as in "Move to monitor"), its name and its resolution, for 10 seconds. The name SHALL be the monitor's model name when Windows reports one, otherwise its display device name. The labels SHALL not take focus or block clicks, and SHALL NOT move the panel.

#### Scenario: Show the labels
- **WHEN** two monitors are connected and the user chooses "Identify monitors"
- **THEN** each monitor shows a label such as "2 · DELL U2720Q · 2560×1440", whose number matches that monitor's entry in "Move to monitor"

#### Scenario: Labels go away
- **WHEN** the labels have been shown for 10 seconds
- **THEN** they all disappear without any user action

#### Scenario: Chosen again while shown
- **WHEN** the labels are shown and the user chooses "Identify monitors" again
- **THEN** a single set of labels stays on screen and they disappear 10 seconds after the second choice

#### Scenario: No model name
- **WHEN** Windows reports no model name for a monitor
- **THEN** its label shows the display device name, such as "DISPLAY3", instead

#### Scenario: Works while locked
- **WHEN** "Lock position" is checked and the user chooses "Identify monitors"
- **THEN** the labels are shown and the panel stays where it is

#### Scenario: Other apps keep working
- **WHEN** the labels are shown and the user clicks or types in another application
- **THEN** that application receives the input and keeps focus
