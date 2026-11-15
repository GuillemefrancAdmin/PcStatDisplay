# Tasks

## 1. Monitor names and label text

- [x] 1.1 Add `QueryDisplayConfig` / `GetDisplayConfigBufferSizes` / `DisplayConfigGetDeviceInfo` interop and `MonitorPlacement.FriendlyNames()` (GDI device name → model name, empty map on any failure, logged); verify by running the panel on this PC and checking the log/debugger shows the real model names for each `\\.\DISPLAYn`
- [x] 1.2 Add `MonitorPlacement.DisplayName(MonitorRect, string?)` (model name, else device name without `\\.\`) and `IdentifyText(number, MonitorRect, string?)` ("2 · DELL U2720Q · 2560×1440"); verify with new tests in `tests/PcStatDisplay.Tests/PanelLayoutTests.cs` (`MonitorLabelTests`) covering a named monitor, a null/blank name fallback and the numbering matching `Numbered()`, and `dotnet test` passes

## 2. Overlay windows

- [x] 2.1 Create `Hosting/IdentifyOverlay.cs`: borderless transparent topmost window, no activation, `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT`, card styled with the theme brushes and font in a `Viewbox`, placed centred on its monitor with SetWindowPos at min(560, 60 % width) × min(240, 60 % height) physical pixels; verify it renders via a render test in `ControlRenderTests.cs` (or a manual check if the window can't be created headless) and that the size math is covered by a unit test
- [x] 2.2 Create `Hosting/MonitorIdentifier.cs` with `Show()` (close old overlays, open one per monitor, restart a 10 s `DispatcherTimer`) and `Close()`, and constant `IdentifyDuration = 10 s`; verify by manual run that calling `Show()` twice leaves one set of labels and they vanish 10 s after the last call

## 3. Menu integration and docs

- [x] 3.1 In `MainWindow.BuildMenu()` add "Identify monitors" right after "Move to monitor", always enabled (not tied to the lock), calling `MonitorIdentifier.Show()`; close the overlays in the window's `Closed` handler; update the class summary comment; verify the menu shows the six items in order, with the item enabled while locked
- [x] 3.2 Add an **Identify monitors** row to the menu table in `README.md` (number, name and resolution on every monitor for 10 s, same numbers as **Move to monitor**); verify the table renders and the text matches the behaviour

## 4. Integration check

- [x] 4.1 Build and run the panel on the multi-monitor setup: choose "Identify monitors" and check each monitor shows its label with the number matching "Move to monitor", the labels disappear after 10 s, clicks and typing in another app work while they are shown, the panel doesn't move (locked and unlocked), and "Close panel" while labels are shown removes them; `dotnet test` passes for the whole solution
