# Tasks

## 1. Monitor identity and orientation API

- [x] 1.1 Add `MonitorPlacement.MonitorInfos()` (GDI name → friendly name and `monitorDevicePath`, from the existing `QueryDisplayConfig` walk) and make `FriendlyNames()` use it; verify with a test that on this PC every connected monitor has a non-empty device path and the paths are distinct, and the existing friendly-name tests still pass
- [x] 1.2 Add `ScreenRotation.Current(device)` and `SetOrientation(device, orientation, out description)` (absolute, swaps width/height only when the parity changes) and re-base `Rotate` on them; verify existing `ScreenRotationTests` pass, plus a test that `Current` returns 0–3 for every monitor here and that `SetOrientation` to the current orientation under `CDS_TEST` is accepted

## 2. Saved orientations

- [x] 2.1 Add `SavedOrientation` and `PanelSettings.Orientations`; verify with `PanelSettingsTests`: a round trip keeps the entries, and an older file without the property loads with no entries and the rest of the layout intact
- [x] 2.2 Add `OrientationMemory.Plan` and `Record`; verify with unit tests: matching only by device path (a renumbered `DISPLAYn` still matches, a different monitor with the same `DISPLAYn` doesn't), apply only when different, missing monitors reported and kept, `Record` adds or replaces one entry

## 3. Panel integration and docs

- [x] 3.1 In `MainWindow`: re-apply at start before the first layout (log, `ShowNotice` on failure, log missing monitors), record the panel's monitor when it has no entry, record after a successful "Rotate screen", and record changed remembered monitors on `DisplaySettingsChanged`; verify the solution builds and `dotnet test PcStatDisplay.sln` passes
- [x] 3.2 Update `README.md`: orientations are saved in `panel-settings.json` and re-applied at start, how deleting the file forgets them, and the "Rotate screen" row; verify the text matches the behaviour

## 4. Integration check

- [ ] 4.1 Deploy and run the panel: check `panel-settings.json` records the bar screen at 270° on first start; set the bar screen to 0° while the panel is closed (e.g. with Windows Settings), start the panel and check it turns it back to 270° and logs it; change the orientation in Windows Settings while the panel runs and check the new value is saved and kept at the next start
