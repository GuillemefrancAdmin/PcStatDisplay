# Proposal

## Why

The panel has no title bar, no taskbar entry and no visible controls, so today the only way to move it, put it on another
monitor, or restart it or the sensor service is to drag it blind, kill processes, or open an elevated PowerShell. It
also forgets where it was put: after a reboot it goes back to the automatic placement, which today lands on the primary
monitor because the 1280×400 screen isn't detected. A right-click menu gives these everyday actions a home.

## What Changes

- Right-clicking anywhere on the panel opens a menu, styled like the panel, with:
  - **Lock position**: a check item. While locked, dragging and double-clicking don't move the panel.
  - **Move to monitor**: a submenu listing every connected monitor (number, resolution, primary), plus **Automatic**
    (the 1280×400 monitor, today's behaviour). Choosing a monitor places the panel at that monitor's top-left corner.
  - **Restart panel**: closes the panel and starts it again with the same switches (peaks reset, as on any restart).
  - **Restart sensor service**: stops and starts `PcStatDisplaySensors` without a UAC prompt. The panel shows the
    usual "not running" notice and reconnects by itself.
  - **Close panel**: there is currently no way to close it without Task Manager.
- The lock, the chosen monitor and a dragged position are saved per user and restored when the panel starts, as long
  as that monitor is still connected.
- `install-service.ps1` grants the logged-on Windows user the right to start and stop this one service (no other
  rights, no other service), so the panel can restart it while running unelevated.

## Capabilities

### New Capabilities

- `panel-controls`: the panel's right-click menu and manual window control: lock, monitor choice, dragging, restart
  of the panel and the sensor service, close, and the saved per-user layout.

### Modified Capabilities

- `display-hosting`: "Target monitor placement" changes. A saved position or chosen monitor takes priority over
  automatic detection of the 1280×400 monitor, which becomes the fallback.
- `sensor-service`: adds a requirement that the user the service is installed for can start and stop it without
  administrator rights, while other standard users cannot.

## Impact

- **Panel** (`src/PcStatDisplay`):
  - `MainWindow.xaml(.cs)`: the context menu, the lock, and saving the position.
  - `Hosting/MonitorPlacement.cs`: monitor device names, and placement on a chosen monitor or at a saved position.
  - A new per-user settings file: `%LocalAppData%\PcStatDisplay\panel-settings.json`.
  - A new service-control helper.
  - New package: `System.ServiceProcess.ServiceController`.
- **Install:** `scripts/install-service.ps1` adds one entry to the service's security descriptor. The service must be
  reinstalled (or the script re-run) before the menu's service restart works. `uninstall-service.ps1` needs no change,
  since deleting the service removes its descriptor.
- **Docs:** the README gets a section on the menu, replacing the drag and double-click lines.
- No change to the pipe protocol or to the service code.
