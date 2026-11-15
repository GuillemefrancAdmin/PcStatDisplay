# Tasks

## 1. Orientation change

- [x] 1.1 Create `src/PcStatDisplay/Hosting/ScreenRotation.cs` with `Next(orientation, clockwise)` (clockwise = `(o + 3) % 4`, counter-clockwise = `(o + 1) % 4`) and the width/height swap; verify with new unit tests in `tests/PcStatDisplay.Tests` covering right then left returning the start, four rights returning the start, and the size swap
- [x] 1.2 Add `DEVMODE` interop and `ScreenRotation.Rotate(device, clockwise)` (`EnumDisplaySettingsEx` + `ChangeDisplaySettingsEx` with `CDS_UPDATEREGISTRY`, returns null or a readable error per `DISP_CHANGE_*` code) and `Test(device, clockwise)` (same with `CDS_TEST`); verify with a test that every monitor on this PC accepts both rotations under `CDS_TEST`, and a unit test of the error messages for each code

## 2. Menu integration and docs

- [x] 2.1 In `MainWindow.BuildMenu()` add the "Rotate screen" submenu after "Identify monitors" with "90° right" and "90° left", resolving the monitor under the panel on click, logging the change, showing failures with `ShowNotice`, disabled only when the panel is on no monitor (not tied to the lock); update the class summary comment; verify the solution builds and `dotnet test PcStatDisplay.sln` passes
- [x] 2.2 Add a **Rotate screen** row to the menu table in `README.md` (rotates the monitor the panel is on, saved by Windows, opposite item undoes it, what to do if the driver refuses); verify the text matches the behaviour

## 3. Integration check

- [x] 3.1 Build and run the panel: on the panel's monitor choose "90° right" and check the picture turns clockwise (if it turns counter-clockwise, swap the mapping in `Next()` and re-run the tests), then "90° left" restores it, four "90° right" return to the start, other monitors don't change, no UAC prompt appears, the item works while locked, and after logging off and on the orientation is kept

## Workflow follow-up

- Archive `add-monitor-identify` before archiving this change: both modify the "Right-click menu" requirement, and this one assumes "Identify monitors" is already in it.
