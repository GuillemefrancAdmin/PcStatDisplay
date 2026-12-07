# PcStatDisplay

A 1280×400 system-monitor panel for a small bar screen, in WPF. It reads sensors with LibreHardwareMonitor,
and tracks peaks itself.

![The panel](docs/panel.png)

It started as a pixel copy of an AIDA64 SensorPanel (`docs/reference-panel.png`). It has since been redesigned to
be read from 1 m or more on the 7.9" screen, so it shows fewer values, in larger text: labels are 24 px, secondary
values 28 px and main values 40 px (Bahnschrift SemiCondensed). The whole surface is yours: movable horizontal and
vertical lines between cells, plus a grid of cards you choose and size — see [Building your layout](#building-your-layout). On
first start it is a **blank canvas**; **Layout ▸ Default layout** gives the panel in the screenshot:
- a horizontal separator with uptime, network down/up, date and clock;
- a CPU card (load, temperature, package power, RAM used) with the AIO pump, CPU and CPU OPT fans under it;
- a card per GPU (load, GPU and VRAM temperatures, board power, power-limit %, VRAM used) with its fan, a chassis fan
  (Chassis 3, Chassis 5) and a drive temperature (990 PRO, MP700 PRO) under it.

`PanelLayoutRenderTests` checks these sizes and that no text overlaps or leaves its card, for every content at every
size where it changes, including with worst-case values.

## Building your layout

The panel starts as a **blank canvas**: unlocked, with only dashed placeholders ("Click to add", or "+") over the whole
1280×400 surface. **Click any empty placeholder** to add a card to that free cell. Lines sit in the gaps between cells,
so they use no cells and have no placeholders. Everything else is a **right-click**: on a card, a gauge, a stat, a reading, a line or a free cell you get **only that element's options** (and **Panel menu…** at the bottom); on the background, or while locked, the **panel menu**: Lock panel, Undo, Redo, **Layout ▸**, **Display ▸**, **Screen ▸**, then restart, reset and close.
Its first section holds the actions for what you right-clicked (a card, a free cell or a placeholder); below come
**Lock panel**, the layouts and the cell size.

- **Movable lines**, horizontal and vertical, as many as you like: right-click a free cell ▸ **Add horizontal
  line** or **Add vertical line**. A line sits in a gap between cells and takes no space from cards or placeholders.
  Lines keep their own lengths and can cross one another. Right-click a line ▸ **Extend to next line or edge**
  changes only that line, ending it at the next perpendicular line or the grid edge. Drag its middle to move it to
  another gap; drag either end to change its length. You can also make it full length or remove it. Older saved layouts
  with separators that contain readings remain supported; they no longer show empty-cell placeholders.
- **Margin** (Layout ▸ **Margin** ▸ Default (10 px) / 0 / 20 / 40 / 60 px): the space left around the grid, the same on
  all four sides. The grid shrinks or grows to fill the area inside it, and cards and lines move to the nearest cells.
  It is part of the layout: saved on lock, and Undo puts it back.
- **The card grid** fills the rest with nearly square cells. Their size is set in Layout ▸ **Cell size**:

  | Cell size | Minimum cell | Grid | Smallest card |
  |---|---|---|---|
  | Extra small | 36 px | 30 × 9 | 4×2 |
  | Small | 48 px | 23 × 7 | 3×2 |
  | **Medium** (default) | 62 px | 18 × 5 | 2×1 |
  | Large | 80 px | 14 × 4 | 2×1 |
  | Extra large | 104 px | 11 × 3 | 2×1 |

  On Medium cells (about 64 × 73 px) the grid is 18 × 5. Cards use cells; lines sit in the gaps. The smallest card is 2×1
  Medium cells (a reading needs about 130 px of width to stay readable).
  All the sizes below in cells (2×1, 6×4…) are Medium cells. On another cell size each one becomes the fewest cells
  covering the same pixels, so every card stays readable: on Extra large cells the full CPU card is 4×3, and on Small
  and Extra small cells the smallest card is 3×2 and 4×2. On Extra small cells every reading card, the CPU and GPU cards
  (their load) and the text card go smaller: name over value at 2×2, or "Tctl 105°C" on one line at 3×1. A name too
  long for them (such as "MP700 PRO") is hidden: the card shows the value alone, and the name appears when you hover
  it. A unit with no room beside the value is dropped ("9999" rather than "9999 rpm"), so the number stays whole; only
  long text (the clock, date, uptime or model name in a 2×2) ends with "…". Choosing another cell size moves every card to the nearest cells, at about the same
  place and size. A card that would then overlap another is removed (written to the log).

Every card is the same kind of thing: it covers a rectangle of cells and shows one content:

- **Overviews**: CPU, GPU 1, GPU 2 (load gauge and big stats), Fans, Storage, Network.
- **Drive overview (3×7)**: 21 individually selectable reading placeholders in three columns and seven rows. Add it
  from **Overviews** with Small or Extra small cells and at least 3×7 free cells. It initially shows usage, free space,
  temperature, read and write for both drives; click a slot to change or clear it. Choices are saved with the layout.
- **Single readings**: any value the sensor service sends (fans, temperatures including Tctl, board, VRM and drives,
  loads, power, memory, drive usage and rates, network), plus clock, date, uptime and the LM Studio model.

**Cards adapt to their size.** A CPU or GPU card shows its load as a compact tile at 2×1, the load tile at 2×2, load
and temperature at 4×2, the gauge with temperature and power at 4×3, and the full card (gauge, all stats, RAM/VRAM)
at 6×4. Made bigger than that, it keeps its head at the normal size and the **leftover area is made of the canvas
cells**, each a dashed "+" while unlocked: click one (or right-click it) to place any reading there, 2×1; then
**resize it from its edges and corners** like a card on the canvas (red where it would cover the head or another
reading), or right-click it to change it or **Empty** it. Free cells are hidden once the panel is locked. The **stats in the head** are placeholders too (dashed while
unlocked): click CPU TEMP, POWER or RAM MB (on a GPU card: temperature, memory, power, limit, VRAM) — or right-click it —
and pick any reading, **Empty** to clear it, or **Default (…)** to put the original back; the load gauge stays. Empty **every** stat it shows and the head shrinks to the gauge alone: the stats' columns become free "+" cells, lined up with the canvas, for readings of your own (**Show head stats again** on the card or its gauge puts them back). A single reading is
a compact tile (name over value) at 2×1, a tile at 2×2, scaled up beyond that, and a percentage (load, usage, power
limit) becomes a gauge from 4×3. Fans, Storage and Network show one item per 2×2 block (2×1 in a single row); when
they don't all fit, the last block says "+N".

To change it:

1. Right-click the panel's background → uncheck **Lock panel**. Free cells appear as dashed outlines.
2. Right-click a **free cell** (a small dashed square with "+") → **Add card** ▸ Overviews or a reading
   group. The card takes its usual size (6×4 for CPU/GPU, 8×4 for Fans and Storage, 4×2 for Network, 2×2 for a
   reading), or the largest size that fits there, down to 2×1; if not even 2×1 fits, nothing is added.
3. **Resize a card** by dragging any of its edges or corners (the cursor changes over them; a small mark sits in the
   bottom-right corner): the outline snaps to the cells, in the card's colour where it fits, red where it would overlap
   another card; release to apply, Esc to cancel. Dragging the left or top edge also moves the card.
   Right-click a **card** → **Rename labels…** to change any text it draws: its title, stat labels
   (CPU TEMP, POWER, RAM MB, shown in capitals), the gauge's LOAD, or a reading's name. **Originals** puts them back.
   **Overviews ▸ Text** adds a **text card**: right-click it → **Edit text…** to write your own text (Enter for a new
   line); it is shown as large as fits.
   Right-click a CPU / GPU card's **load gauge** → **Gauge style** → **Ring** or **Bar** (on a percentage reading card: the card's **Gauge style**):
   the card's gauges (readings placed in it included) are drawn as rings or as a value over a bar. Memory (RAM, VRAM), loads, fans and drive use offer it too, at any size: right-click the card → **Gauge style** → **Ring** (memory then shown in GB) or **Bar**. **Rings / Bars on every card**
   changes them all at once.
   Right-click a sensor card → **Show maximum** to show its value against its maximum ("62 / 95°C", "1200 / 2500 rpm").
   The maximums are the parts' rated ones (Ryzen 9 9950X3D 95 °C and 230 W, RTX 5060 Ti 87 °C and 180 W, 990 PRO and
   MP700 PRO 70 °C and their read / write speeds) or the reading's range (fans, loads, drive use); **Set maximum…**
   types your own. A reading with no known maximum (board, VRM, GPU memory, network, free space) asks for one. With a
   ring or a bar, the gauge ends at the maximum and shows it at its end, like a scale mark: under the ring's end, at
   the bar's right end ("1080 rpm … 2500"). Without one, it follows the value; on a narrow card it gets shorter
   ("/2500 rpm", then "/2500"), and a card still too narrow shows the value only. A card filled with stats (like the Drives card) offers **Show maximum on
   this card** and **Show total memory on this card** when you right-click one of its stats.
   A card showing RAM or VRAM (a memory card, a CPU / GPU card's RAM / VRAM stat, or readings placed in it) offers
   **Show total memory**: the value then reads used and total in GB ("11.6 / 64 GB"; "/64 GB" under a ring's value).
   Right-click a **card** → **Plain (no background)** to drop its box and tint (its readings sit straight
   on the panel), **Duplicate** (a copy in the next free place of the same size), **Show** (another content, same size), **Size** (1 row … 5 rows ▸ W×H from 2×1; sizes that
   would overlap another card or leave the grid are greyed out) or **Remove**.
   In a big CPU / GPU card, right-click a **placeholder** (dashed outline or a tile in it) to choose its
   reading.
4. **Drag a card** with the left mouse button to move it: an outline snaps to the cells, in the card's colour where
   it fits, red where it doesn't; a drop that doesn't fit is ignored. Drag from the middle of a card (its edges resize
   it). Dragging a free cell or the background moves the whole panel.
5. **Layout** ▸ **Default layout** (a top separator and the cards in the screenshot), **Blank canvas** to start over, or
   **Layout presets** ▸ a ready-made layout for one use (hover an item for its description). Presets and the default
   layout are made for Medium cells, unless the table says otherwise. On another cell size they are converted to it,
   and cards that no longer fit are left out. On Extra small cells the default layout also shows Tctl, Board and VRM
   beside the CPU card, and each drive's used, free, read and write beside GPU 1 and GPU 2. The other sizes have no
   room for them.

   | Preset | For |
   |---|---|
   | **Gaming** | GPU 1 up front with its fans, the CPU card, GPU load gauge, cooling fans |
   | **Streaming** | CPU and GPU 1 for encoding, network card with upload, the recording drive |
   | **AI server** | both GPUs (VRAM, power), the loaded LM Studio model, drive reads, GPU fans |
   | **Rendering** | a big CPU card with Tctl, VRM and its fans, GPU 1, drives being written |
   | **Overclocking** | the three overview cards, every temperature in the header, every power and limit in a footer |
   | **Thermals** | every fan and every temperature, with loads and power in a row |
   | **Storage** | the Storage card, both drives' usage gauges and temperatures, the network |
   | **Downloads** | big download and upload speeds, drive writes and free space |
   | **Desk clock** | a big clock with date and uptime, CPU / GPU load and temperature, RAM (no separators) |
   | **Dashboard** | the three overview cards, the standard header, fans and drive temperatures in a footer |
   | **Local AI** | every cell used, made on Extra small cells: clock, date, uptime and network in a top strip; a drives card (both drives, board temperature, CPU and GPU loads, GPU temperatures and power limits, power); the CPU card with the loaded LM Studio model; both GPU cards with VRAM; GPU memory temperatures and RAM on the right; temperatures and fans in a bottom strip |
   | **Full stats** | every reading but the per-core loads, every cell used, made on Extra small cells: the CPU card with Tctl, Board, VRM and its clock; both GPU gauges with memory temperature, clock, power limit, VRAM and the fans under them; clock, date, uptime, LM Studio, network, CCD temperatures and a column per drive on the right. The 16 core loads don't fit legibly beside the rest; add them from **Add card ▸ Load** |
   | **Workstation** | made on Extra small cells from a user's own layout, every cell used, with lines between the columns: clock, date, uptime, LM Studio and network on top; both drives' read, write and temperature on the left; a column each for the CPU, GPU 1 and GPU 2 with load and memory rings (maximum and total shown) and their power, temperatures, clocks, fans and power limits under them; VRM, CCD temperatures and case fans at the bottom |

   **Layout ▸ Flip layout** ▸ Left ↔ right / Top ↔ bottom mirrors the whole canvas.
   **Layout ▸ Fill empty space with** ▸ a group (Fans, Temperatures…) adds a card for each of its readings not on the
   canvas yet, in the free cells, until it's full.
   **Layout ▸ My layouts** keeps up to 3 layouts of your own: **Save current layout here** stores the canvas (cards,
   lines, legacy separator readings, styles and cell size) in a slot at once, even while locked. Enter an optional name
   when saving; it appears in the slot menu and can be changed when saving again. **Load** brings it back (unlocked)
   and **Clear** empties the slot. **Export current layout to file…** / **Import layout from file…** save a layout to a
   JSON file and read it back, to keep a copy or move it to another PC.
   **Layout ▸ Create overview from zone** (unlocked) makes your own overview out of cards on the canvas. Drag across
   the cards: the outline snaps to the cells and grows to take every card it touches whole (lines and separators are
   left out). A red outline means the zone holds no card. Release, then name it ("Overview 1" is suggested; names
   must be unique). It is saved at once, and its cards become one **zone overview card**; **Undo** brings back the
   separate cards. Esc or a right click cancels the tool.
   Your overviews are in the card catalogue's **My overviews** group (**Add card**, a click on a free cell, **Show**).
   Picking one places a copy with its top-left at that cell, converted to the current cell size, if it fits there.
   **Layout ▸ My overviews** ▸ an overview ▸ **Rename…** / **Delete** manage them at once, even while locked. Copies
   already on the canvas are their own cards and don't change. **Reset panel** removes your overviews.
   A **zone overview card** moves, duplicates and is removed as one card, and is as big as its cards (it has no resize
   grips). A right-click anywhere on it shows its name, then **Rename…** (this card only), **Plain (no background)**,
   **Duplicate**, **Ungroup** (its cards become separate cards at the same cells) and **Remove**.
   A preset replaces the whole layout (lines, cards, legacy readings placed in separators) at once; adjust it as you like, then
   lock to save it. Until you lock, restarting the panel brings back the last saved layout.
6. **Display ▸ Temperatures in °F** shows every temperature in °F, **Network in Mbit/s** shows network speeds in
   megabits rather than KB/s, and **Show peak markers** turns the peak marks on
   gauges and RAM / VRAM bars on or off, **Show edit outlines** shows or hides the dashed boxes drawn around head
   stats and free cells while the panel is unlocked, **24-hour clock** shows 13:05:09 instead of 1:05:09 PM, and **Brightness** ▸
   100 / 75 / 50 / 25 % dims the whole panel, for a dark room (all saved at once, and they work while locked).
   **Layout ▸ Cell size** ▸ Extra small / Small / Medium / Large / Extra large changes the size of the grid's cells (and of the
   dashed "+" placeholders) at once. Cards keep about the same place and size.
   Keyboard: click a card to select it, then the **arrow keys** move it one cell, **Delete** removes it
   and **Ctrl+D** duplicates it.
   Made a mistake? The panel menu's **Undo** (Ctrl+Z) and **Redo** (Ctrl+Y) step through your last 30 canvas changes.
7. Check **Lock panel** in the panel menu: the layout is saved — lines, cell size, cards and any legacy separator readings.
   Free cells and empty card placeholders disappear.

Changes made while unlocked show at once but are **only saved when you lock** the panel: if it restarts while
unlocked, it comes back with the last locked layout. The layout lives in `panel-settings.json` with the other panel
settings; **Reset panel** (or deleting the file) brings back the blank canvas on Medium cells. A layout saved before
cell sizes existed loads on Medium cells, unchanged. A grid saved on the former large cells
(9 × 3) is converted once when loaded: columns doubled, rows scaled to the new grid, contents kept. A grid saved by the previous version
loads without a header: use **Layout ▸ Default layout** or add a horizontal line. Empty separators saved by older
versions load as movable gap lines; separators with readings remain as reading strips without empty-cell placeholders.

## How it fits together

| Part | Runs as | Does |
| --- | --- | --- |
| **PcStatDisplay Sensor Service** (`PcStatDisplaySensors`, `PcStatDisplay.Service.exe`) | Windows service, LocalSystem, starts at boot | Reads the hardware once per second (LibreHardwareMonitor, ASUS EC, drives, network) and publishes each snapshot on the local pipe `\\.\pipe\PcStatDisplay.Sensors` |
| **Panel** (`PcStatDisplay.exe`) | Normal user app, starts at logon | Connects to the pipe and draws the panel; also the clock, uptime and peaks |

The panel needs no administrator rights and shows no UAC prompt. If the service isn't running, the sensor tiles show
`--` with "Sensor service not running", and the panel reconnects by itself when the service comes back.

The pipe only accepts local connections and is read-only for clients: the panel can't send anything to the service.

## Install on a new computer

Copy `PcStatDisplay-Setup-<version>.exe` to the computer and run it. It asks for administrator rights once, then:

- installs the **.NET 10 Desktop Runtime** if it is missing (through winget, or downloaded from Microsoft; this step
  needs internet). If neither works, setup stops without changing anything and links to the download page;
- installs the **PawnIO** driver if it is missing, from the official PawnIO installer bundled in setup.exe (no internet
  needed). If that fails, setup finishes anyway and the CPU, motherboard and fan tiles show `--` until PawnIO is
  installed (`winget install namazso.PawnIO`);
- installs the panel and the sensor service in `C:\Program Files\PcStatDisplay` and registers the service, exactly
  like `install-service.ps1` below, and adds the panel to your logon start. Tick **Keep the panel above other
  windows** to start it with `--topmost`.

The last page offers **Start the panel now** and **Show this computer's sensor list**. On different hardware (another
motherboard or GPU), use that list to adapt `sensors.json`; see [Mapping tiles](#mapping-tiles-sensorsjson).

setup.exe isn't code-signed, so Windows SmartScreen warns on first run: click **More info**, then **Run anyway**.

Running a newer setup.exe upgrades in place and keeps your `sensors.json` and the panel's saved layout. It also takes
over an installation made by `install-service.ps1`. Setup stops the service and closes every panel first and waits
for them to exit - a hung service is killed after Windows' 60 second stop timeout - so no file is replaced while it
is still locked. For a scripted install (no questions; add `/TASKS=topmost` for `--topmost`):

```powershell
.\PcStatDisplay-Setup-1.0.0.exe /VERYSILENT /SUPPRESSMSGBOXES
```

To uninstall, use **Settings → Apps → Installed apps → PcStatDisplay → Uninstall**. That removes the service, the
logon entry and `C:\Program Files\PcStatDisplay` (including `sensors.json`; copy it first if you want to keep it). The
.NET runtime, PawnIO and the logs stay.

### Building setup.exe

Needs the .NET 10 SDK and Inno Setup 6 (`winget install JRSoftware.InnoSetup`). The version comes from
`Directory.Build.props`.

```powershell
.\scripts\build-setup.ps1        # -> artifacts\setup\PcStatDisplay-Setup-<version>.exe
```

It publishes both projects, downloads the pinned PawnIO installer to `installer\redist\` (checked against its SHA-256;
the build fails on a mismatch), then compiles `installer\PcStatDisplay.iss`. PawnIO is GPL-2.0-or-later and is
bundled unmodified; its license and a source link are installed in `C:\Program Files\PcStatDisplay\PawnIO\`.

## Requirements (development)

- .NET 10: the SDK to build (`winget install Microsoft.DotNet.SDK.10`); the .NET 10 Desktop Runtime to run.
- **PawnIO** (`winget install namazso.PawnIO`): the kernel driver LibreHardwareMonitor uses for the CPU, the Nuvoton
  SuperIO and the ASUS embedded controller. Without it those tiles show `--`. Some antivirus tools flag it.

## Build, test, publish

```powershell
dotnet build PcStatDisplay.sln
dotnet test PcStatDisplay.sln
dotnet publish src/PcStatDisplay.Service -p:PublishProfile=FolderProfile   # -> publish\Service\
dotnet publish src/PcStatDisplay -p:PublishProfile=FolderProfile           # -> publish\Panel\
```

## Developer install and uninstall

To install straight from a build without making setup.exe, from an **elevated** PowerShell after publishing:

```powershell
.\scripts\install-service.ps1                  # add -PanelArgs "--topmost" to keep the panel above other windows
Get-Service PcStatDisplaySensors               # Running, Automatic
```

The script (the service steps are in `scripts\register-service.ps1`, which setup.exe uses too):

1. Copies both parts to `C:\Program Files\PcStatDisplay\{Service,Panel}`. A service running as LocalSystem must not run
   from a folder the user can write to.
2. Registers and starts the service: automatic start, restarted by Windows if it stops unexpectedly.
3. Lets the user logged on at the console start and stop this one service without administrator rights, so the
   panel's **Restart sensor service** works without a UAC prompt. It grants no right to reconfigure or delete the
   service. Pass `-User DOMAIN\name` to give it to another account instead.
4. Removes the old elevated "PcStatDisplay" logon task.
5. Sets `HKCU\...\Run\PcStatDisplay` so the panel starts at logon.

Re-running it upgrades in place and keeps your `sensors.json`. To start the panel right away, run
`explorer.exe "C:\Program Files\PcStatDisplay\Panel\PcStatDisplay.exe"` (going through Explorer starts it as yourself,
not elevated).

```powershell
.\scripts\uninstall-service.ps1 -KeepConfig    # removes the service, the logon entry and the Program Files folder;
                                               # -KeepConfig first saves sensors.json to the current folder
.\scripts\install-service.ps1 -Config .\sensors.json   # later: reinstall with the saved mapping
```

## Finding sensor identifiers: `--dump`

From an elevated PowerShell (it works while the service is running):

```powershell
& "C:\Program Files\PcStatDisplay\Service\PcStatDisplay.Service.exe" --dump
```

It prints every hardware item and sensor as `name (type) identifier = value`, plus the ASUS embedded-controller
values (`/asus-ec/...`) on the ProArt X870E-Creator. It also writes `sensors-dump.txt` next to the exe, then exits.

## Mapping tiles: `sensors.json`

`C:\Program Files\PcStatDisplay\Service\sensors.json` maps each panel tile to a sensor identifier from the dump:

```json
"board.temp": "/lpc/nct6701d/0/temperature/2",
"gpu1.temp":  "/gpu-nvidia/0/temperature/0",
```

- Edit it as administrator, then run `Restart-Service PcStatDisplaySensors`. Neither a rebuild nor a panel restart is
  needed. `//` comments are allowed.
- `null`, a missing key, or an identifier that matches no sensor shows `--` on that tile. Identifiers that match no
  sensor are logged.
- A missing or unreadable file still starts the service; every mapped tile shows `--`.
- GPU 1 / GPU 2 follow the mapping, not detection order (GPU 1 = Asus = `/gpu-nvidia/0` on this PC; check with
  `nvidia-smi --query-gpu=index,pci.sub_device_id --format=csv`: subsystem `…1043` is ASUS, `…1458` Gigabyte).
- `network.adapter`: pin the NETWORK row to one adapter by its Windows name (e.g. `"Ethernet"`); `null` follows the
  busiest connected adapter.
- `gpu.enabled`: `false` stops the service reading the GPU at all (the GPU tiles show `--`); it defaults to `true`.
  The service also writes this switch itself after repeated crashes — see [If the service stops by itself](#if-the-service-stops-by-itself).
- `storage.enabled`: `false` stops the service reading the drives at all (the drive tiles show `--`); it defaults to
  `true`. Drive readings are refreshed on their own thread, so a drive that takes seconds to re-read never delays
  the other tiles.
- `/asus-ec/...` identifiers (CPU and VRM temperatures, CPU OPT fan) are read by the service itself from the ASUS
  embedded controller, and only on the ProArt X870E-Creator.
- A tile can list several identifiers as an array. The tile then shows their average, skipping those with no value.
  The per-core load tiles `cpu.core1.load` … `cpu.core16.load` each list their core's two threads (LHM names the
  32 threads "CPU Core #1" … "#32", at `/amdcpu/0/load/2` … `/load/33`):

  ```json
  "cpu.core1.load": ["/amdcpu/0/load/2", "/amdcpu/0/load/3"],
  ```
- `cpu.clock` (average core clock), `gpu1.clock` / `gpu2.clock` (GPU core clock), `cpu.ccd1.temp` / `cpu.ccd2.temp`
  (CCD die temperatures): the **Clocks** and **Temperatures** cards in Add card.

Units are converted per sensor type: Data (GB) → MB, storage throughput (B/s) → MB/s, Clock (MHz) → GHz, network → KB/s.

The service and the panel speak protocol version 2. Install both from the same setup.exe: a panel and service with
different versions show a version notice instead of readings.

## Logs

| Log | Location |
| --- | --- |
| Service | `%ProgramData%\PcStatDisplay\service.log` |
| Panel | `%LocalAppData%\PcStatDisplay\panel.log` |
| Service state (crash ledger) | `%ProgramData%\PcStatDisplay\service-state.json` |

Each rotates at 1 MB to `*.log.1`.

## Panel switches

| Switch | Effect |
| --- | --- |
| `--topmost` | Keep the panel above other windows. |
| `--mock` | Show mock values; no service connection. |
| `--render out.png` | Draw the mock panel to a PNG, then exit (layout checks without the bar screen). |
| `--move-to <target>` | Move the panel to a monitor: `primary`, `auto` (the automatic placement), a number as in **Move to monitor** (`1`, `2`…) or a device name (`DISPLAY3`). If the panel is running it moves at once and this command exits, printing the result (exit code 0 when done, 1 if the monitor isn't found); otherwise the panel starts there. Works while the panel is locked. Example: `"C:\Program Files\PcStatDisplay\Panel\PcStatDisplay.exe" --move-to primary`. |

## Right-click menu

Right-click anywhere on the panel, or click the panel's **tray icon** (a small ring gauge in the notification area).
The tray icon opens the same menu, so everything stays reachable when the panel is on a screen you can't easily get
to. Double-click the icon to bring the panel to the front, and hover it to see which monitor the panel is on.

| Item | Does |
| --- | --- |
| **Right-click menus** | While unlocked, a right-click on a **card**, its **load gauge**, a **head stat**, a **placed reading** or its placeholder, a **line** or a **free cell** shows only that element's options, then **Panel menu…**. On the background (or anything while locked) the **panel menu** opens: **Lock panel** (while checked the panel can't be moved or changed; checking it **saves the layout**), **Undo** / **Redo**, **Layout ▸** (Default layout, Blank canvas, Layout presets, My layouts, Create overview from zone, My overviews, Fill empty space with, Flip layout, Cell size, Margin; greyed out while locked), **Display ▸** (Brightness, °F, Mbit/s, 24-hour clock, peak markers), **Screen ▸** (Move to monitor, Identify monitors, Rotate screen, portrait turn). See [Building your layout](#building-your-layout). |
| **Move to monitor** | Puts the panel at the top-left corner of the chosen monitor, scaled to the largest size that fits it without distortion (e.g. 1920×600 on a 1920×1080 screen; the rest of the screen stays desktop), and remembers it. On a portrait monitor the panel is turned 90° to fit. **Automatic** goes back to the 1280×400 monitor, else a 400×1280 one (turned), or 1280×400 on the primary monitor if there is neither. Monitors are numbered left to right. |
| **Identify monitors** | Shows a label on every monitor for 10 seconds with its number (the same as in **Move to monitor**), its model name (or `DISPLAYn` if Windows doesn't report one) and its resolution. The labels don't take focus or block clicks, and work while the position is locked. |
| **Rotate screen** | **90° right** / **90° left** turns the Windows orientation of the monitor the panel is on (as in Settings → Display → Display orientation), clockwise or counter-clockwise. The panel remembers it for that monitor and puts it back at start if Windows lost it (e.g. after a driver update); the other item turns it back. Works while locked. If the panel says the driver doesn't support the orientation, that monitor can't be rotated from Windows. |
| **Turn panel left on portrait screens** | On a portrait monitor the panel is turned clockwise; check this to turn it counter-clockwise instead (it depends on how the screen is mounted). Saved; works while locked. |
| **Reset panel** | **Reset layout, position and settings** puts everything back to the defaults, as if `panel-settings.json` were deleted: the blank canvas, unlocked, automatic monitor placement, clockwise turn on portrait screens, no remembered screen orientations. The screen's Windows orientation isn't changed. Works while locked; the second click in the submenu is the confirmation. |
| **Restart panel** | Closes the panel and starts it again with the same switches. Peaks start over. |
| **Restart sensor service** | Stops and starts `PcStatDisplaySensors`, without a UAC prompt. If it says the restart was denied, re-run `install-service.ps1` as administrator. |
| **Close panel** | Exits the panel; the sensor service keeps running. |

When unlocked, drag the panel with the left mouse button to move it: it keeps its size while dragged, then fits the
monitor it is dropped on, with its top-left corner where you let go. Double-click puts it back on its monitor. When a
monitor's resolution or orientation changes, the panel fits itself to it again.

The lock, the chosen monitor, the dragged position, the portrait turn direction and each monitor's screen orientation are saved in `%LocalAppData%\PcStatDisplay\panel-settings.json`
as soon as they change, so they survive a reboot or a crash, and are restored at the next start. If that monitor is no longer connected, the panel uses the automatic placement and
says so in the panel log. Screen orientations are remembered per monitor (by its hardware identity, so a monitor
renumbered by Windows is still recognised): the one the panel is on is recorded the first time the panel runs there,
then whenever it is turned with **Rotate screen** or in Windows Settings while the panel runs. At start the panel turns
any remembered monitor back to its saved orientation if Windows changed it, and logs it. To reset the layout (and forget
the orientations), close the panel, delete the file, then start the panel again:

```powershell
Remove-Item "$env:LOCALAPPDATA\PcStatDisplay\panel-settings.json"
```

## Debugging the service

Stop the installed service, then run the build output in the foreground from an elevated console; Ctrl+C stops it:

```powershell
Stop-Service PcStatDisplaySensors
dotnet run --project src/PcStatDisplay.Service
```

A panel started from the build output connects to it like it would to the service. While the service isn't installed,
the panel accepts any local server on the pipe; once it is installed, the panel only accepts the service's own
process.

### If the service stops by itself

The service keeps a ledger in `%ProgramData%\PcStatDisplay\service-state.json`: `running` (true while a run is in
progress — a run that leaves `false` behind ended abruptly), `uncleanStreak` (how many runs in a row ended that way),
`gpuDisabled` (whether the next run may read the GPU), and the `pid` and `startedAt` of the run that is going.

Two abrupt runs in a row switch the GPU off, because on this PC the only thing that takes the process down without
writing a word to the log is the NVIDIA driver call. It stays off until one run survives **10 minutes**, so a driver
that fails at once isn't retried every few seconds. The GPU tiles show `--` while it is off, and `service.log` says
why:

```
Skipping the GPU sensors after 2 service runs in a row that ended without a stop. The GPU tiles show "--"
until the cause is fixed; set "gpu.enabled": true in sensors.json to retry it.
```

- Only one service process runs at a time. A second one exits straight away, logging
  `Another sensor service process already holds the service lock file; this one (pid …) exits` — so a debug run, a
  panel restart and a Windows restart action can no longer leave two processes publishing to the panel at once.
- A forced kill (an upgrade that can't stop the service politely) counts as an abrupt run. If that switches the GPU
  off, clear the ledger and start the service again from an elevated console:

```powershell
& "C:\Program Files\PcStatDisplay\Service\PcStatDisplay.Service.exe" --reset-crash-guard
Restart-Service PcStatDisplaySensors
```

- Keep the GPU off permanently instead by setting `"gpu.enabled": false` in `sensors.json`. On an installed computer
  that file is `C:\Program Files\PcStatDisplay\Service\sensors.json`: setup.exe keeps your copy on upgrade, so edit it
  there and restart the service.
- The crash itself isn't in `service.log` — the process dies before it can write. Look in the Windows **Application**
  log next to the service's own events for `Application Error` (a faulting module such as a NVIDIA driver DLL) and
  `.NET Runtime` entries naming `PcStatDisplay.Service.exe`; `scripts\svc-event-log.ps1` prints the service's events.
- A service that **hangs** instead of crashing is harder to see: the process stays alive, so the service manager still
  reports `Running` and the ledger never counts a run. The panel notices first — every tile falls back to `--` once no
  snapshot has arrived for 3 s, while the panel log still says `Sensor service: Connected`. The poll loop has a watchdog
  for this: `service.log` gets a line naming the stage it is stuck in, and after 90 s of no progress the process ends
  itself (exit code 5) so the service manager restarts it and the ledger counts it like any other abrupt run.

  ```
  Sensor poll stuck: no snapshot for 21 s, last stage "update GPU 0".
  ```

  Drives are the exception: their S.M.A.R.T. table can take tens of seconds per drive to re-read, so they are refreshed
  on their own thread and the poll loop never waits for them. A slow drive therefore shows up as drive tiles that update
  late, not as a blank panel, and `service.log` names the cost once per drive:

  ```
  /nvme/1 takes 11.4 s to refresh; the drive tiles update that often.
  ```

  If even that is disruptive, set `"storage.enabled": false` in `sensors.json` to leave the drives out entirely.

## Retiring AIDA64

Once the new panel is verified, `.\scripts\disable-aida64-tasks.ps1` (elevated) offers to **disable** (not delete) the
"AIDA64 SensorPanel" and "AIDA64 Peak Helper" tasks. It asks before changing anything.

## Rolling back to the single elevated app

The pre-service build is kept in `legacy\`. From an elevated PowerShell:

```powershell
.\scripts\uninstall-service.ps1
.\legacy\install-task.ps1 -ExePath .\legacy\publish\PcStatDisplay.exe
```
