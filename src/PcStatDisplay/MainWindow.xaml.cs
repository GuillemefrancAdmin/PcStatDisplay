using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using PcStatDisplay.Hosting;
using PcStatDisplay.Controls;
using PcStatDisplay.Layout;
using PcStatDisplay.Theme;
using PcStatDisplay.Services;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay;

/// <summary>
/// Borderless, non-resizable panel window with no taskbar or Alt-Tab entry, placed in physical pixels by
/// <see cref="PanelLayout"/> from the per-user <see cref="PanelSettings"/>, sized to fit its monitor and turned 90° on a
/// portrait one. The panel is scaled to the window by a Viewbox, so any size or DPI scale still fills it. Unless locked,
/// drag with the left mouse button to move it (it keeps its size while dragged, then fits the monitor it is dropped on;
/// the position is saved) and double-click to put it back on its assigned monitor. Right-click opens the one menu:
/// Canvas (the right-clicked card, cell or placeholder's actions, lock — position and layout, locking saves it —,
/// layouts and bars), monitor choice (disabled while locked), identify monitors (number and name on each screen for 10 s), rotation of the
/// Windows monitor the panel is on (remembered per monitor and put back at start if Windows lost it), the turn
/// direction on portrait screens, reset, restart of the panel or the sensor service, close. While unlocked, Canvas
/// changes cards, free cells, placeholders and bars, and dragging a card moves it on the grid; those edits show at
/// once but are only saved when the panel is locked.
/// </summary>
public partial class MainWindow : Window
{
    readonly bool _topmost;
    readonly string _settingsPath;
    PanelSettings _settings;
    bool _dragging;
    PanelFit _fit = PanelFit.Unscaled;   // the size and turn last applied
    string? _lastLayoutWarning;
    readonly MenuItem _lockItem = new() { Header = "Lock panel", IsCheckable = true, ToolTip = "Lock the panel and save the card layout" };
    /// <summary>The single entry point for canvas changes: the right-clicked element's actions, lock, layouts, bars.</summary>
    readonly MenuItem _canvasItem = new() { Header = "Canvas" };
    readonly MenuItem _defaultLayoutItem = new() { Header = "Default layout" };
    readonly MenuItem _blankItem = new() { Header = "Blank canvas" };
    /// <summary>Canvas ▸ Layout presets: one ready-made layout per use (see <see cref="LayoutPresets"/>).</summary>
    readonly MenuItem _presetsItem = new() { Header = "Layout presets" };
    /// <summary>Canvas ▸ My layouts: slots the user saves layouts in (saved at once) and loads them from (unlocked).</summary>
    readonly MenuItem _myLayoutsItem = new() { Header = "My layouts" };
    readonly MenuItem _undoItem = new() { Header = "Undo", InputGestureText = "Ctrl+Z" };
    readonly MenuItem _redoItem = new() { Header = "Redo", InputGestureText = "Ctrl+Y" };
    /// <summary>Canvas ▸ Fill empty space with ▸ a reading group: a card for each of its readings not on the canvas yet.</summary>
    readonly MenuItem _fillSpaceItem = new() { Header = "Fill empty space with" };
    /// <summary>Canvas ▸ Flip layout ▸ Left ↔ right / Top ↔ bottom: the canvas mirrored.</summary>
    readonly MenuItem _flipItem = new() { Header = "Flip layout" };
    /// <summary>What the last right-click hit (null: the background); decides the first section of Canvas.</summary>
    CanvasTarget? _menuTarget;
    /// <summary>The card grid on screen, edited while unlocked; <see cref="PanelSettings.Grid"/> is the one saved at the last lock.</summary>
    CardGrid _editGrid;
    /// <summary>Canvas ▸ Cell size: Extra small / Small / Medium / Large / Extra large (the grid's cells and free-cell placeholders).</summary>
    readonly MenuItem _cellSizeItem = new() { Header = "Cell size" };
    readonly MenuItem _monitorItem = new() { Header = "Move to monitor" };
    readonly MenuItem _rotateItem = new() { Header = "Rotate screen" };
    readonly MenuItem _turnLeftItem = new() { Header = "Turn panel left on portrait screens", IsCheckable = true };
    /// <summary>Canvas ▸ Temperatures in °F: a display setting, saved at once and not tied to the lock.</summary>
    readonly MenuItem _fahrenheitItem = new() { Header = "Temperatures in °F", IsCheckable = true };
    /// <summary>Canvas ▸ Network in Mbit/s: a display setting, saved at once and not tied to the lock.</summary>
    readonly MenuItem _megabitsItem = new() { Header = "Network in Mbit/s", IsCheckable = true };
    /// <summary>Canvas ▸ Show peak markers: a display setting, saved at once and not tied to the lock.</summary>
    readonly MenuItem _peaksItem = new() { Header = "Show peak markers", IsCheckable = true };
    /// <summary>Canvas ▸ 24-hour clock: a display setting, saved at once and not tied to the lock.</summary>
    readonly MenuItem _clock24Item = new() { Header = "24-hour clock", IsCheckable = true };
    /// <summary>Canvas ▸ Brightness ▸ 100 / 75 / 50 / 25 %: dims the whole panel; a display setting, saved at once.</summary>
    readonly MenuItem _brightnessItem = new() { Header = "Brightness" };
    readonly MenuItem _restartServiceItem = new() { Header = "Restart sensor service" };
    readonly ServiceRestarter _restarter = new();
    readonly MonitorIdentifier _identifier = new();
    readonly DispatcherTimer _noticeTimer = new() { Interval = MainViewModel.ActionNoticeDuration };

    public MainWindow(bool topmost = false, string? settingsPath = null)
    {
        _topmost = topmost;
        _settingsPath = settingsPath ?? PanelSettings.DefaultPath;
        _settings = PanelSettings.Load(_settingsPath);
        _editGrid = LoadGrid(_settings);
        Units.Fahrenheit = _settings.Fahrenheit;
        Units.Megabits = _settings.NetMegabits;
        Display.ShowPeaks = !_settings.HidePeaks;
        Display.Clock24h = _settings.Clock24h;
        InitializeComponent();
        ApplyBrightness();
        _undoItem.Click += (_, _) => Undo();
        _redoItem.Click += (_, _) => Redo();
        KeyDown += (_, e) =>
        {
            if (Keyboard.FocusedElement is CardView card && CardKey(card.Index, e.Key, Keyboard.Modifiers)) { e.Handled = true; return; }
            if (Keyboard.Modifiers != ModifierKeys.Control) return;
            if (e.Key == Key.Z) e.Handled = Undo();
            else if (e.Key == Key.Y) e.Handled = Redo();
        };
        Topmost = topmost;
        ApplyCards();

        SourceInitialized += (_, _) =>
        {
            MonitorPlacement.MakeToolWindow(Hwnd);
            RestoreOrientations();   // before the layout, so the panel is placed on the screen as it should be
            ApplyLayout();
            RememberOrientation(PanelMonitor(), onlyIfNew: true);
        };
        // Moving onto a monitor with another DPI makes WPF resize the window: while dragging keep its current size in
        // physical pixels where it is, otherwise put it back where the layout says.
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            if (_dragging) MonitorPlacement.KeepPanelSize(Hwnd, _fit.Width, _fit.Height);
            else ApplyLayout();
        });
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        Closed += (_, _) =>
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _identifier.Close();   // no labels left behind by "Close panel" or "Restart panel"
        };

        MouseLeftButtonDown += (_, e) =>
        {
            if (_settings.Locked) return;
            // A click on an empty placeholder (a free cell or an empty slot in an overview card) opens what can go there.
            if (OpenAddMenu(e.OriginalSource as DependencyObject))
            {
                e.Handled = true;
                return;
            }
            if (e.ClickCount == 2)
            {
                Update(_settings with { Position = null });
                ApplyLayout();
                return;
            }
            var before = MonitorPlacement.Position(Hwnd);
            _dragging = true;
            try { DragMove(); }
            finally { _dragging = false; }
            var after = MonitorPlacement.Position(Hwnd);
            if (after != before)
            {
                // Remember the monitor it was dropped on too: the position is restored relative to that monitor, and
                // the panel is fitted to it, keeping the drop point as its top-left corner.
                var monitor = PanelLayout.MonitorUnder(after.X, after.Y, MonitorPlacement.Monitors(), _fit.Width, _fit.Height);
                Update(_settings with
                {
                    Position = new SavedPoint(after.X, after.Y),
                    Monitor = monitor is { } m ? PanelLayout.ToSaved(m) : _settings.Monitor,
                });
                ApplyLayout();
            }
        };

        ContextMenu = BuildMenu();
        // Before the menu opens: remember which card, cell or placeholder is under the pointer.
        ContextMenuOpening += (_, e) => _menuTarget = TargetOf(e.OriginalSource as DependencyObject);
        _noticeTimer.Tick += (_, _) =>
        {
            _noticeTimer.Stop();
            (Panel.DataContext as MainViewModel)?.ClearActionNotice();
        };
    }

    nint Hwnd => new WindowInteropHelper(this).Handle;

    void OnDisplaySettingsChanged(object? sender, EventArgs e) => Dispatcher.BeginInvoke(() =>
    {
        FollowOrientationChanges();
        ApplyLayout();
    });

    void Update(PanelSettings settings)
    {
        _settings = settings;
        settings.Save(_settingsPath);
    }

    // --- right-click menu ---

    ContextMenu BuildMenu()
    {
        // Checked/Unchecked rather than Click: the menu's Opened handler also sets IsChecked from the settings.
        RoutedEventHandler onLock = (_, _) =>
        {
            if (_settings.Locked == _lockItem.IsChecked) return;
            // Locking saves the card grid; unlocking leaves the saved one alone until the next lock.
            Update(_lockItem.IsChecked
                ? _settings with { Locked = true, Grid = _editGrid, Bars = null, CellSize = _editGrid.CellSize.Key() }
                : _settings with { Locked = false });
            if (_lockItem.IsChecked)
                Log.Info($"Panel locked; layout saved ({_editGrid.Cards.Count(c => !c.IsSeparator)} cards, {_editGrid.Cards.Count(c => c.IsSeparator)} separators, {_editGrid.CellSize.Label()} cells).");
            ApplyCards();
        };
        _lockItem.Checked += onLock;
        _lockItem.Unchecked += onLock;
        // Turns the picture, doesn't move the panel's corner: not tied to the lock.
        RoutedEventHandler onTurnLeft = (_, _) =>
        {
            if (_settings.PortraitTurnLeft == _turnLeftItem.IsChecked) return;
            Update(_settings with { PortraitTurnLeft = _turnLeftItem.IsChecked });
            ApplyLayout();
        };
        _turnLeftItem.Checked += onTurnLeft;
        _turnLeftItem.Unchecked += onTurnLeft;
        RoutedEventHandler onFahrenheit = (_, _) =>
        {
            if (_settings.Fahrenheit == _fahrenheitItem.IsChecked) return;
            Update(_settings with { Fahrenheit = _fahrenheitItem.IsChecked });
            Units.Fahrenheit = _settings.Fahrenheit;
            Log.Info($"Temperatures shown in {Units.TemperatureUnit}.");
            ApplyCards();
        };
        _fahrenheitItem.Checked += onFahrenheit;
        _fahrenheitItem.Unchecked += onFahrenheit;
        RoutedEventHandler onMegabits = (_, _) =>
        {
            if (_settings.NetMegabits == _megabitsItem.IsChecked) return;
            Update(_settings with { NetMegabits = _megabitsItem.IsChecked });
            Units.Megabits = _settings.NetMegabits;
            Log.Info(Units.Megabits ? "Network speeds shown in Mbit/s." : "Network speeds shown in KB/s.");
            ApplyCards();
        };
        _megabitsItem.Checked += onMegabits;
        _megabitsItem.Unchecked += onMegabits;
        RoutedEventHandler onPeaks = (_, _) =>
        {
            if (_settings.HidePeaks != _peaksItem.IsChecked) return;
            Update(_settings with { HidePeaks = !_peaksItem.IsChecked });
            Display.ShowPeaks = !_settings.HidePeaks;
            Log.Info(Display.ShowPeaks ? "Peak markers shown." : "Peak markers hidden.");
            ApplyCards();
        };
        _peaksItem.Checked += onPeaks;
        _peaksItem.Unchecked += onPeaks;
        RoutedEventHandler onClock24 = (_, _) =>
        {
            if (_settings.Clock24h == _clock24Item.IsChecked) return;
            Update(_settings with { Clock24h = _clock24Item.IsChecked });
            Display.Clock24h = _settings.Clock24h;
            Log.Info(Display.Clock24h ? "Clock shown in 24-hour format." : "Clock shown in 12-hour format.");
            if (Panel.DataContext is MainViewModel vm) vm.TimeText = Display.Clock(DateTime.Now);   // at once, not at the next tick
        };
        _clock24Item.Checked += onClock24;
        _clock24Item.Unchecked += onClock24;
        _restartServiceItem.Click += async (_, _) =>
        {
            _restartServiceItem.IsEnabled = false;
            string? error = await _restarter.RestartAsync();
            _restartServiceItem.IsEnabled = true;
            if (error is not null) ShowNotice(error);
        };
        // Reset needs a second click in its submenu, as it can't be undone. Works while locked: it's the way out.
        var reset = new MenuItem { Header = "Reset panel" };
        var confirmReset = new MenuItem { Header = "Reset layout, position and settings" };
        confirmReset.Click += (_, _) => ResetPanel();
        reset.Items.Add(confirmReset);
        var restartPanel = new MenuItem { Header = "Restart panel" };
        restartPanel.Click += (_, _) => RestartPanel();
        var close = new MenuItem { Header = "Close panel" };
        close.Click += (_, _) =>
        {
            Log.Info("Closed from the panel menu.");
            Application.Current.Shutdown();
        };

        // Only shows labels, never moves the panel: stays enabled while locked.
        var identify = new MenuItem { Header = "Identify monitors" };
        identify.Click += (_, _) => _identifier.Show();
        // Turns the Windows monitor the panel is on, not the panel; also not tied to the lock.
        var right = new MenuItem { Header = "90° right" };
        right.Click += (_, _) => RotateScreen(clockwise: true);
        var left = new MenuItem { Header = "90° left" };
        left.Click += (_, _) => RotateScreen(clockwise: false);
        _rotateItem.Items.Add(right);
        _rotateItem.Items.Add(left);

        var menu = new ContextMenu();
        // The default layout and the presets are written with the former bars: their bars become separators, converted to
        // the current cell size.
        _defaultLayoutItem.Click += (_, _) => EditGrid(LayoutPresets.Default(_editGrid.CellSize, Log.Info));
        _blankItem.Click += (_, _) => EditGrid(CardGrid.Empty with { CellSize = _editGrid.CellSize });
        foreach (var preset in LayoutPresets.All)
        {
            var item = new MenuItem { Header = preset.Name, ToolTip = preset.Tooltip, Tag = preset.Id };
            item.Click += (_, _) =>
            {
                if (_settings.Locked) return;
                Log.Info($"Layout preset applied: {preset.Name}.");
                EditGrid(preset.On(_editGrid.CellSize, Log.Info));
            };
            _presetsItem.Items.Add(item);
        }
        foreach (var group in SensorCatalog.Groups)
        {
            var item = new MenuItem { Header = group };
            item.Click += (_, _) =>
            {
                int before = _editGrid.Cards.Count;
                EditGrid(_editGrid.FillWith(SensorCatalog.All.Where(d => d.Group == group).Select(d => d.Id)));
                Log.Info($"Filled the empty space with {_editGrid.Cards.Count - before} {group.ToLowerInvariant()} cards.");
            };
            _fillSpaceItem.Items.Add(item);
        }
        foreach (var (name, horizontal) in new[] { ("Left ↔ right", true), ("Top ↔ bottom", false) })
        {
            var item = new MenuItem { Header = name };
            item.Click += (_, _) => { Log.Info($"Layout flipped {name}."); EditGrid(_editGrid.Flip(horizontal)); };
            _flipItem.Items.Add(item);
        }
        foreach (int level in PanelSettings.BrightnessLevels)
        {
            var item = new MenuItem { Header = $"{level}%", Tag = level };
            item.Click += (_, _) => SetBrightness(level);
            _brightnessItem.Items.Add(item);
        }
        foreach (var size in CellSizes.All)
        {
            var item = new MenuItem { Header = size.Label(), Tag = size };
            item.Click += (_, _) => SetCellSize(size);
            _cellSizeItem.Items.Add(item);
        }
        foreach (var item in new Control[] { _canvasItem, _monitorItem, identify, _rotateItem, _turnLeftItem, new Separator(), reset, restartPanel, _restartServiceItem, new Separator(), close })
            menu.Items.Add(item);
        // Refresh on every open: the lock may have been loaded from disk, and monitors come and go.
        menu.Opened += (_, _) =>
        {
            _turnLeftItem.IsChecked = _settings.PortraitTurnLeft;
            _monitorItem.IsEnabled = !_settings.Locked;   // a locked panel can't be moved, not even from the menu
            FillCanvasMenu();
            _rotateItem.IsEnabled = PanelMonitor() is not null;
            FillMonitorMenu();
        };
        FillMonitorMenu();
        FillCanvasMenu();
        return menu;
    }

    // --- the Canvas menu ---

    /// <summary>The canvas target of an element: the nearest element (itself or an ancestor) carrying one in its Tag.</summary>
    static CanvasTarget? TargetOf(DependencyObject? d)
    {
        while (d is not null)
        {
            if (d is FrameworkElement { Tag: CanvasTarget t }) return t;
            d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d);
        }
        return null;
    }

    /// <summary>Opens the Canvas menu as a right-click on <paramref name="source"/> would (null: the background), for tests.</summary>
    internal MenuItem CanvasMenuFor(DependencyObject? source)
    {
        _menuTarget = TargetOf(source);
        FillCanvasMenu();
        return _canvasItem;
    }

    /// <summary>
    /// The menu a left click on <paramref name="source"/> opens while unlocked: for an empty placeholder (free cell, empty
    /// card or bar slot) or a head stat of a CPU / GPU card, the same items as its Canvas section (Add card ▸ / the
    /// readings); null for anything else.
    /// </summary>
    /// <summary>Opens <see cref="AddMenuFor"/> at the pointer; false if <paramref name="source"/> has none.</summary>
    bool OpenAddMenu(DependencyObject? source)
    {
        if (AddMenuFor(source) is not { } menu) return false;
        menu.PlacementTarget = this;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
        menu.IsOpen = true;
        return true;
    }

    internal ContextMenu? AddMenuFor(DependencyObject? source)
    {
        if (_settings.Locked) return null;
        var target = TargetOf(source);
        bool empty = target switch
        {
            CanvasTarget.Cell => true,
            CanvasTarget.HeadSlot(var i, _) => i >= 0 && i < _editGrid.Cards.Count,   // a head stat: always choosable
            CanvasTarget.InnerCell(var i, var c, var r) => i < _editGrid.Cards.Count && _editGrid.Cards[i].InnerFree(c, r),
            _ => false,
        };
        if (!empty) return null;
        var menu = new ContextMenu();
        if (!AddTargetItems(menu, target!)) return null;
        // a free cell: show the catalogue itself rather than a single "Add card" entry, then the separators
        if (target is CanvasTarget.Cell && menu.Items.OfType<MenuItem>().FirstOrDefault(i => i.Header is "Add card") is { } add)
        {
            int at = menu.Items.IndexOf(add);
            menu.Items.Remove(add);
            foreach (var item in add.Items.Cast<object>().ToList()) { add.Items.Remove(item); menu.Items.Insert(at++, item); }
            menu.Items.Insert(at, new Separator());
        }
        return menu;
    }

    /// <summary>
    /// Rebuilds Canvas: the right-clicked element's actions (only while unlocked), then Lock panel, the layouts and the
    /// cell size (disabled while locked).
    /// </summary>
    void FillCanvasMenu()
    {
        _canvasItem.Items.Clear();
        if (!_settings.Locked && _menuTarget is { } target && AddTargetItems(_canvasItem, target)) _canvasItem.Items.Add(new Separator());
        _lockItem.IsChecked = _settings.Locked;
        bool editable = !_settings.Locked;
        _undoItem.IsEnabled = !_settings.Locked && _undo.Count > 0;
        _redoItem.IsEnabled = !_settings.Locked && _redo.Count > 0;
        foreach (var item in new Control[] { _lockItem, _undoItem, _redoItem, new Separator(), _defaultLayoutItem, _blankItem, _presetsItem, _myLayoutsItem, _fillSpaceItem, _flipItem, new Separator(), _cellSizeItem, _fahrenheitItem, _megabitsItem, _peaksItem, _clock24Item, _brightnessItem })
        {
            _canvasItem.Items.Add(item);
            if (item is MenuItem m && m != _lockItem && m != _undoItem && m != _redoItem && m != _fahrenheitItem && m != _megabitsItem && m != _peaksItem && m != _clock24Item && m != _brightnessItem && m != _myLayoutsItem) m.IsEnabled = editable;
        foreach (MenuItem level in _brightnessItem.Items) level.IsChecked = Math.Abs((int)level.Tag / 100.0 - _settings.BrightnessFraction) < 0.001;
        }
        FillMyLayouts();
        _clock24Item.IsChecked = _settings.Clock24h;
        _fahrenheitItem.IsChecked = _settings.Fahrenheit;
        _megabitsItem.IsChecked = _settings.NetMegabits;
        _peaksItem.IsChecked = !_settings.HidePeaks;
        foreach (MenuItem size in _cellSizeItem.Items) size.IsChecked = (CellSize)size.Tag == _editGrid.CellSize;
    }

    static MenuItem Heading(string text) => new() { Header = text, IsEnabled = false, FontWeight = FontWeights.Bold };

    /// <summary>
    /// Canvas ▸ My layouts: one submenu per slot, named after what it holds, with <b>Save current layout here</b> (also
    /// while locked: it doesn't change the panel), <b>Load</b> (unlocked, when the slot holds a layout) and <b>Clear</b>.
    /// </summary>
    void FillMyLayouts()
    {
        _myLayoutsItem.Items.Clear();
        for (int slot = 0; slot < PanelSettings.LayoutSlots; slot++)
        {
            int s = slot;
            var saved = _settings.LayoutAt(s);
            var sub = new MenuItem { Header = SlotName(s, saved) };
            var save = new MenuItem { Header = "Save current layout here" };
            save.Click += (_, _) =>
            {
                if (AskLayoutName(saved?.Name) is { } name) SaveLayout(s, name);
            };
            var load = new MenuItem { Header = "Load", IsEnabled = saved is not null && !_settings.Locked };
            load.Click += (_, _) => LoadLayout(s);
            var clear = new MenuItem { Header = "Clear", IsEnabled = saved is not null };
            clear.Click += (_, _) => { Update(_settings.WithLayout(s, null)); Log.Info($"My layouts: slot {s + 1} cleared."); };
            foreach (var item in new[] { save, load, clear }) sub.Items.Add(item);
            _myLayoutsItem.Items.Add(sub);
        }
        _myLayoutsItem.Items.Add(new Separator());
        var export = new MenuItem { Header = "Export current layout to file…" };
        export.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.SaveFileDialog { Filter = LayoutFilter, FileName = "panel-layout.json" };
            if (dialog.ShowDialog(this) == true) ExportLayout(dialog.FileName);
        };
        var import = new MenuItem { Header = "Import layout from file…", IsEnabled = !_settings.Locked };
        import.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Filter = LayoutFilter };
            if (dialog.ShowDialog(this) == true && !ImportLayout(dialog.FileName)) ShowNotice("That file holds no layout the panel can read.");
        };
        _myLayoutsItem.Items.Add(export);
        _myLayoutsItem.Items.Add(import);
    }

    const string LayoutFilter = "Panel layout (*.json)|*.json|All files (*.*)|*.*";

    /// <summary>Writes the canvas as shown (cards, separators, readings, styles, cell size) to <paramref name="path"/>.</summary>
    internal bool ExportLayout(string path)
    {
        bool ok = new SavedLayout(_editGrid, _editGrid.CellSize.Key(), DateTime.Now).SaveTo(path);
        if (ok) Log.Info($"Layout exported to {path}.");
        return ok;
    }

    /// <summary>Shows the layout in <paramref name="path"/> (unlocked), on its own cell size; saved at the next lock. False if it can't be read.</summary>
    internal bool ImportLayout(string path)
    {
        if (_settings.Locked || SavedLayout.LoadFrom(path) is not { } layout) return false;
        Log.Info($"Layout imported from {path}.");
        EditGrid(layout.ToGrid(Log.Warn));
        return true;
    }

    static string SlotName(int slot, SavedLayout? saved) => saved is null ? $"Slot {slot + 1} (empty)"
        : $"Slot {slot + 1}: {(string.IsNullOrWhiteSpace(saved.Name) ? "" : saved.Name + " — ")}"
          + $"{saved.Grid.Cards.Count(c => !Separators.Is(c.Content))} cards, "
          + $"{(CellSizes.TryParse(saved.CellSize, out var size) ? size : CellSize.Medium).Label()}, {saved.Saved:d MMM HH:mm}";

    string? AskLayoutName(string? currentName)
    {
        var dialog = new Window
        {
            Title = "Save layout", SizeToContent = SizeToContent.Height, Width = 360,
            ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
        };
        if (IsVisible) dialog.Owner = this;
        var content = new StackPanel { Margin = new Thickness(16) };
        content.Children.Add(new TextBlock { Text = "Layout name (optional):", Margin = new Thickness(0, 0, 0, 8) });
        var name = new TextBox { Text = currentName ?? "", MaxLength = 80, MinWidth = 250 };
        content.Children.Add(name);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var save = new Button { Content = "Save", IsDefault = true, MinWidth = 75, Margin = new Thickness(0, 0, 8, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 75 };
        save.Click += (_, _) => dialog.DialogResult = true;
        buttons.Children.Add(save);
        buttons.Children.Add(cancel);
        content.Children.Add(buttons);
        dialog.Content = content;
        dialog.ContentRendered += (_, _) => { name.Focus(); name.SelectAll(); };
        return dialog.ShowDialog() == true ? name.Text.Trim() : null;
    }

    /// <summary>Saves the canvas as shown in slot <paramref name="slot"/>, at once.</summary>
    internal void SaveLayout(int slot, string name)
    {
        Update(_settings.WithLayout(slot, new SavedLayout(_editGrid, _editGrid.CellSize.Key(), DateTime.Now,
            string.IsNullOrWhiteSpace(name) ? null : name.Trim())));
        Log.Info($"My layouts: current layout saved in slot {slot + 1}.");
    }

    /// <summary>Shows the layout of slot <paramref name="slot"/> (unlocked), on its own cell size; saved at the next lock.</summary>
    internal void LoadLayout(int slot)
    {
        if (_settings.Locked || _settings.LayoutAt(slot) is not { } saved) return;
        Log.Info($"My layouts: slot {slot + 1} loaded.");
        EditGrid(saved.ToGrid(Log.Warn));
    }

    /// <summary>Adds the actions for a card, free cell or placeholder; false if the target no longer exists.</summary>
    bool AddTargetItems(ItemsControl menu, CanvasTarget target)
    {
        switch (target)
        {
            case CanvasTarget.Card(var index) when index < _editGrid.Cards.Count:
                var label = CardCatalog.Find(_editGrid.Cards[index].Content)?.Label ?? "Card";
                menu.Items.Add(Heading(_editGrid.Cards[index].IsSeparator ? label : $"{label} card"));
                AddCardItems(menu, index);
                return true;
            case CanvasTarget.Cell(var col, var row) when _editGrid.IsFree(col, row):
                menu.Items.Add(Heading("Free cell"));
                var add = new MenuItem { Header = "Add card" };
                AddCatalogue(add, null, c =>
                {
                    var next = _editGrid.Add(c.Id, col, row, c.DefaultSizeFor(_editGrid.CellSize));
                    if (ReferenceEquals(next, _editGrid) && c.Kind == CardKind.DriveOverview)
                        ShowNotice("Drive overview needs 3 columns and 7 rows of free cells. Use Small or Extra small cells.");
                    EditGrid(next);
                });
                menu.Items.Add(add);
                foreach (var (name, horizontal) in new[] { ("Add horizontal line", true), ("Add vertical line", false) })
                {
                    var line = new MenuItem { Header = name };
                    line.Click += (_, _) => EditGrid(_editGrid.AddLine(horizontal, col, row));
                    menu.Items.Add(line);
                }
                return true;
            case CanvasTarget.Line(var index) when index < (_editGrid.Lines?.Count ?? 0):
                var l = _editGrid.Lines![index];
                menu.Items.Add(Heading(l.Horizontal ? "Horizontal line" : "Vertical line"));
                var extendedGrid = _editGrid.ExtendLineToNextBoundary(index);
                var extend = new MenuItem { Header = "Extend to next line or edge", IsEnabled = extendedGrid.Lines![index] != l };
                extend.Click += (_, _) => EditGrid(extendedGrid);
                var full = new MenuItem { Header = "Full length", IsEnabled = l.Start != 0 || l.Length != (l.Horizontal ? _editGrid.Columns : _editGrid.Rows) };
                full.Click += (_, _) => EditGrid(_editGrid.SetLine(index, l with { Start = 0, Length = l.Horizontal ? _editGrid.Columns : _editGrid.Rows }));
                var removeLine = new MenuItem { Header = "Remove" };
                removeLine.Click += (_, _) => EditGrid(_editGrid.RemoveLine(index));
                menu.Items.Add(extend);
                menu.Items.Add(full);
                menu.Items.Add(removeLine);
                return true;
            case CanvasTarget.HeadSlot(var index, var stat) when index >= 0 && index < _editGrid.Cards.Count:
                menu.Items.Add(Heading($"{CardCatalog.Find(_editGrid.Cards[index].Content)?.Label ?? "Card"} stat"));
                AddHeadReadings(menu, _editGrid.Cards[index], stat, id => EditGrid(_editGrid.SetHead(index, stat, id)));
                return true;
            case CanvasTarget.InnerCell(var index, var col, var row) when index < _editGrid.Cards.Count && _editGrid.Cards[index].InnerFree(col, row):
                menu.Items.Add(Heading("Placeholder"));
                AddReadings(menu, null, id => { if (id is not null) EditGrid(_editGrid.AddInner(index, id, col, row)); });
                menu.Items.RemoveAt(menu.Items.Count - 1);   // nothing to empty yet
                return true;
            case CanvasTarget.InnerCard(var index, var item) when index < _editGrid.Cards.Count && item < (_editGrid.Cards[index].Inner?.Count ?? 0):
                menu.Items.Add(Heading("Placeholder"));
                AddReadings(menu, _editGrid.Cards[index].Inner![item].Content, id => EditGrid(_editGrid.SetInner(index, item, id)));
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// Puts every saved setting back to its default, as if panel-settings.json were deleted: the blank canvas,
    /// unlocked, automatic placement, clockwise portrait turn, no remembered orientations. The screen's Windows
    /// orientation is left as it is and recorded again.
    /// </summary>
    internal void ResetPanel()
    {
        Log.Info("Panel reset from the menu: blank canvas, unlocked, automatic placement, no remembered orientations.");
        Update(PanelSettings.Default);
        Units.Fahrenheit = false;
        Units.Megabits = false;
        Display.ShowPeaks = true;
        Display.Clock24h = false;
        ApplyBrightness();
        _undo.Clear();
        _redo.Clear();
        _editGrid = CardGrid.Empty;
        ApplyCards();
        if (Hwnd == 0) return;   // not shown yet (tests): nothing to place
        ApplyLayout();
        RememberOrientation(PanelMonitor(), onlyIfNew: true);
    }

    // --- card grid ---

    /// <summary>
    /// The layout saved in <paramref name="settings"/>, on the saved cell size (Medium when none is saved): cards on
    /// cells and lines in gaps. Old reading separators remain cards; empty separator cards become gap lines. A layout
    /// saved with the former bars (header, footer, vertical bar) is converted first. No saved layout: the blank canvas.
    /// </summary>
    static CardGrid LoadGrid(PanelSettings settings)
    {
        var size = settings.Cells;
        var bars = (settings.Bars ?? PanelBars.None).Normalise(SensorCatalog.IsKnown, Log.Warn, size).Settle(size, Log.Warn);
        // the grid the saved cards are on: what the former bars left of the surface (the whole surface without bars)
        var geometry = BarLayout.For(bars, size).Grid;
        var saved = settings.Grid ?? CardGrid.Empty;
        saved = saved with
        {
            CellSize = size,
            Columns = Math.Max(saved.Columns, geometry.Columns),
            Rows = Math.Max(saved.Rows, geometry.Rows),
        };
        if (settings.CoarseGrid) saved = saved.ConvertFromCoarse(geometry.Rows, Log.Info);   // saved on the former 9 × 3 cells
        saved = saved.Normalise(CardCatalog.IsKnown, Log.Warn).WithBounds(geometry, Log.Warn);
        if (settings.Bars is null)
            saved = saved.WithBounds(CanvasGeometry.For(size).Grid, Log.Warn);
        else
        {
            Log.Info("The bars saved by the previous version are now separators at the same place.");
            saved = BarLayout.ToSeparators(saved, bars, geometry, size, Log.Warn);
        }
        return saved.ConvertEmptySeparatorsToLines(CanvasGeometry.For(size).Grid, Log.Info);
    }

    /// <summary>Shows the current cards and separators; while unlocked, free cells and empty placeholders show and cards can be dragged.</summary>
    void ApplyCards()
    {
        if (_settings.Locked) Panel.Apply(_editGrid, locked: true);
        else Panel.Apply(_editGrid, locked: false, (i, col, row) => EditGrid(_editGrid.Move(i, col, row)),
            (i, c) => EditGrid(_editGrid.Reframe(i, c.Col, c.Row, c.W, c.H)),
            (i, k, c) => EditGrid(_editGrid.ReframeInner(i, k, c.Col, c.Row, c.W, c.H)),
            (i, line) => EditGrid(_editGrid.SetLine(i, line)));
        _editGrid = Panel.Grid;   // fitted to the surface grid
    }

    /// <summary>An edit made while unlocked, on the grid's cell size: shown at once, saved at the next lock.</summary>
    void EditGrid(CardGrid grid)
    {
        if (_settings.Locked) return;
        if (!ReferenceEquals(grid, _editGrid))   // an edit that didn't apply returns the same grid: nothing to undo
        {
            _undo.Add(_editGrid);
            if (_undo.Count > UndoSteps) _undo.RemoveAt(0);
            _redo.Clear();
        }
        var geometry = CanvasGeometry.For(grid.CellSize).Grid;
        _editGrid = grid.WithBounds(geometry, Log.Info).ConvertEmptySeparatorsToLines(geometry, Log.Info);
        ApplyCards();
    }

    /// <summary>
    /// A key pressed on the selected (focused) card or separator while unlocked: the arrow keys move it one cell where it
    /// fits, Delete removes it, Ctrl+D duplicates it. The card stays selected. False if the key does nothing.
    /// </summary>
    internal bool CardKey(int index, Key key, ModifierKeys modifiers)
    {
        if (_settings.Locked || index < 0 || index >= _editGrid.Cards.Count) return false;
        var c = _editGrid.Cards[index];
        if (modifiers == ModifierKeys.None && key is Key.Left or Key.Right or Key.Up or Key.Down)
        {
            var (col, row) = key switch
            {
                Key.Left => (c.Col - 1, c.Row), Key.Right => (c.Col + 1, c.Row), Key.Up => (c.Col, c.Row - 1), _ => (c.Col, c.Row + 1),
            };
            EditGrid(_editGrid.Move(index, col, row));
            Select(index);
            return true;
        }
        if (modifiers == ModifierKeys.None && key == Key.Delete)
        {
            EditGrid(_editGrid.Remove(index));
            return true;
        }
        if (modifiers == ModifierKeys.Control && key == Key.D)
        {
            int before = _editGrid.Cards.Count;
            EditGrid(_editGrid.Duplicate(index));
            Select(_editGrid.Cards.Count > before ? _editGrid.Cards.Count - 1 : index);   // the copy, or the card when there was no room
            return true;
        }
        return false;
    }

    /// <summary>Gives the keyboard focus to card <paramref name="index"/> (after the canvas was rebuilt).</summary>
    void Select(int index) => Panel.Cards.FirstOrDefault(v => v.Index == index)?.Focus();

    /// <summary>Canvas ▸ Brightness: dims the panel to <paramref name="percent"/> % at once (also while locked) and saves it.</summary>
    internal void SetBrightness(int percent)
    {
        if (_settings.Brightness == percent) return;
        Update(_settings with { Brightness = percent });
        Log.Info($"Brightness: {percent}%.");
        ApplyBrightness();
    }

    /// <summary>The panel faded over a black window: at less than 100 % everything, background included, is darker.</summary>
    void ApplyBrightness()
    {
        double b = _settings.BrightnessFraction;
        Panel.Opacity = b;
        if (b < 1) Background = Brushes.Black;
        else SetResourceReference(BackgroundProperty, "Bg");
    }

    /// <summary>Canvas edits that can be undone (oldest first) and redone; cleared by Reset panel.</summary>
    readonly List<CardGrid> _undo = [], _redo = [];
    const int UndoSteps = 30;

    /// <summary>Puts back the canvas as it was before the last edit (unlocked); false if there is nothing to undo.</summary>
    internal bool Undo() => Step(_undo, _redo, "Undo");

    /// <summary>Applies again the last undone edit (unlocked); false if there is nothing to redo.</summary>
    internal bool Redo() => Step(_redo, _undo, "Redo");

    bool Step(List<CardGrid> from, List<CardGrid> to, string name)
    {
        if (_settings.Locked || from.Count == 0) return false;
        to.Add(_editGrid);
        var geometry = CanvasGeometry.For(from[^1].CellSize).Grid;
        _editGrid = from[^1].WithBounds(geometry, Log.Info).ConvertEmptySeparatorsToLines(geometry, Log.Info);
        from.RemoveAt(from.Count - 1);
        Log.Info($"{name} ({from.Count} more).");
        ApplyCards();
        return true;
    }

    /// <summary>Canvas ▸ Cell size (unlocked): the cards and separators moved to the new cells (logged), shown at once, saved at the next lock.</summary>
    internal void SetCellSize(CellSize size)
    {
        if (_settings.Locked || size == _editGrid.CellSize) return;
        Log.Info($"Cell size: {size.Label()}.");
        EditGrid(_editGrid.ConvertTo(CanvasGeometry.For(_editGrid.CellSize).Grid, CanvasGeometry.For(size).Grid, Log.Info));
    }

    /// <summary>The single readings by group as submenus of <paramref name="parent"/> (the current one checked), a separator, and Empty.</summary>
    /// <summary>
    /// The readings for a head stat of an overview card: the single-reading groups (the shown reading checked), then
    /// <b>Empty</b> (clears the stat) and <b>Default (…)</b>, which puts the stat's default reading back.
    /// </summary>
    static void AddHeadReadings(ItemsControl parent, GridCard card, int stat, Action<string?> pick)
    {
        string? shown = card.HeadAt(stat), def = HeadStats.Default(card.Content, stat);
        AddReadings(parent, shown, pick);
        if (parent.Items[^1] is MenuItem empty && (string)empty.Header == "Empty")
        {
            // Empty clears the stat (stored as ""); Default puts its own reading back (stored as null)
            parent.Items.Remove(empty);
            var clear = new MenuItem { Header = "Empty", IsChecked = shown == HeadStats.Cleared };
            clear.Click += (_, _) => pick(HeadStats.Cleared);
            parent.Items.Add(clear);
        }
        var reset = new MenuItem { Header = $"Default ({SensorCatalog.Find(def)?.Label ?? "none"})", IsChecked = shown == def };
        reset.Click += (_, _) => pick(null);
        parent.Items.Add(reset);
    }

    static void AddReadings(ItemsControl parent, string? current, Action<string?> pick)
    {
        foreach (var group in SensorCatalog.Groups)
        {
            var sub = new MenuItem { Header = group, IsChecked = SensorCatalog.Find(current)?.Group == group };
            foreach (var def in SensorCatalog.All.Where(d => d.Group == group))
            {
                var item = new MenuItem { Header = def.Label, IsChecked = def.Id == current };
                item.Click += (_, _) => pick(def.Id);
                sub.Items.Add(item);
            }
            parent.Items.Add(sub);
        }
        var empty = new MenuItem { Header = "Empty", IsChecked = current is null };
        empty.Click += (_, _) => pick(null);
        parent.Items.Add(empty);
    }

    /// <summary>
    /// The catalogue as submenus of <paramref name="parent"/>: Overviews, then the single-reading groups. The current
    /// content is checked; choosing one calls <paramref name="pick"/>.
    /// </summary>
    static void AddCatalogue(ItemsControl parent, string? current, Action<CardContent> pick)
    {
        foreach (var group in CardCatalog.Groups)
        {
            var sub = new MenuItem { Header = group };
            foreach (var content in CardCatalog.All.Where(c => c.Group == group))
            {
                var item = new MenuItem { Header = content.Label, IsChecked = content.Id == current };
                item.Click += (_, _) => pick(content);
                sub.Items.Add(item);
            }
            sub.IsChecked = CardCatalog.Find(current)?.Group == group;
            parent.Items.Add(sub);
        }
    }

    /// <summary>A card's actions: Show (another content, same size), Size (by rows; sizes that don't fit disabled), Remove.</summary>
    void AddCardItems(ItemsControl menu, int index)
    {
        var card = _editGrid.Cards[index];
        var show = new MenuItem { Header = "Show" };
        AddCatalogue(show, card.Content, c =>
        {
            var next = _editGrid.Show(index, c.Id);
            if (ReferenceEquals(next, _editGrid) && c.Kind == CardKind.DriveOverview)
                ShowNotice("Drive overview needs a card at least 3 columns by 7 rows.");
            EditGrid(next);
        });
        var size = new MenuItem { Header = "Size" };
        var (minW, minH) = card.Content == "overview.drives" ? _editGrid.MinSizeOf(card) : _editGrid.MinCard;
        for (int h = minH; h <= _editGrid.Rows; h++)
        {
            var rows = new MenuItem { Header = h == 1 ? "1 row" : $"{h} rows", IsChecked = card.H == h };
            for (int w = minW; w <= _editGrid.Columns; w++)
            {
                int cw = w, ch = h;
                var item = new MenuItem
                {
                    Header = $"{w}×{h}", IsChecked = card.W == w && card.H == h,
                    IsEnabled = _editGrid.Fits(card with { W = w, H = h }, index),
                };
                item.Click += (_, _) => EditGrid(_editGrid.Resize(index, cw, ch));
                rows.Items.Add(item);
            }
            size.Items.Add(rows);
        }
        var remove = new MenuItem { Header = "Remove" };
        remove.Click += (_, _) => EditGrid(_editGrid.Remove(index));
        var plain = new MenuItem { Header = card.IsSeparator ? "Plain (no colour line)" : "Plain (no background)", IsCheckable = true, IsChecked = card.Plain };
        plain.Click += (_, _) => EditGrid(_editGrid.SetPlain(index, !card.Plain));
        var duplicate = new MenuItem { Header = "Duplicate", IsEnabled = _editGrid.DuplicatePlace(index) is not null };
        duplicate.Click += (_, _) => EditGrid(_editGrid.Duplicate(index));
        var fill = new MenuItem { Header = "Fill with", IsEnabled = card.IsSeparator && Separators.HoldsReadings(card) };
        foreach (var group in SensorCatalog.Groups)
        {
            var g = new MenuItem { Header = group };
            g.Click += (_, _) => EditGrid(_editGrid.FillSeparator(index, SensorCatalog.All.Where(d => d.Group == group).Select(d => d.Id)));
            fill.Items.Add(g);
        }
        var clear = new MenuItem { Header = "Clear readings", IsEnabled = card.Inner is { Count: > 0 } };
        clear.Click += (_, _) => EditGrid(_editGrid.ClearReadings(index));
        bool holds = card.IsSeparator || card.HasInnerArea || card.Inner is { Count: > 0 };   // separators and overview cards with a free area
        var items = card.IsSeparator ? new List<Control> { fill, clear, size, plain, duplicate, remove } : [show, size, plain, duplicate, remove];
        if (!card.IsSeparator && holds) items.Insert(1, clear);
        foreach (var item in items) menu.Items.Add(item);
    }

    void FillMonitorMenu()
    {
        _monitorItem.Items.Clear();
        var monitors = MonitorPlacement.Monitors();
        var assigned = _settings.Monitor is { } saved ? PanelLayout.Find(saved, monitors) : null;

        var automatic = new MenuItem { Header = "Automatic", IsChecked = _settings.Monitor is null };
        automatic.Click += (_, _) => MoveTo(null);
        _monitorItem.Items.Add(automatic);
        _monitorItem.Items.Add(new Separator());
        foreach (var (number, monitor) in MonitorPlacement.Numbered(monitors))
        {
            var item = new MenuItem { Header = MonitorPlacement.Label(number, monitor), IsChecked = assigned == monitor };
            item.Click += (_, _) => MoveTo(monitor);
            _monitorItem.Items.Add(item);
        }
    }

    /// <summary>Assigns the panel to a monitor (null: automatic) and moves it there. Only offered while unlocked.</summary>
    void MoveTo(MonitorPlacement.MonitorRect? monitor)
    {
        Update(_settings with { Monitor = monitor is { } m ? PanelLayout.ToSaved(m) : null, Position = null });
        ApplyLayout();
    }

    /// <summary>The monitor showing most of the panel, or null if it is on none.</summary>
    MonitorPlacement.MonitorRect? PanelMonitor()
    {
        var (x, y) = MonitorPlacement.Position(Hwnd);
        return PanelLayout.MonitorUnder(x, y, MonitorPlacement.Monitors(), _fit.Width, _fit.Height);
    }

    /// <summary>
    /// Turns the Windows orientation of the panel's monitor by 90°. Windows saves it; the DisplaySettingsChanged handler
    /// then puts the panel back on that monitor.
    /// </summary>
    void RotateScreen(bool clockwise)
    {
        if (PanelMonitor() is not { } monitor) return;
        string? error = ScreenRotation.Rotate(monitor.Device, clockwise, out string description);
        if (error is null)
        {
            Log.Info($"Rotated {description} from the panel menu.");
            RememberOrientation(monitor, onlyIfNew: false);
            return;
        }
        Log.Warn($"Couldn't rotate {(description.Length > 0 ? description : monitor.Device)}: {error}");
        ShowNotice(error);
    }

    // --- remembered screen orientations ---

    /// <summary>Connected monitors with their hardware path and current orientation (those Windows can't read are left out).</summary>
    static List<MonitorOrientation> CurrentOrientations()
    {
        var infos = MonitorPlacement.MonitorInfos();
        var list = new List<MonitorOrientation>();
        foreach (var m in MonitorPlacement.Monitors())
            if (ScreenRotation.Current(m.Device) is { } o)
                list.Add(new MonitorOrientation(infos.TryGetValue(m.Device, out var i) ? i.DevicePath : "", m.Device, o));
        return list;
    }

    /// <summary>At start: puts back every remembered orientation Windows lost (e.g. after a reboot or driver update).</summary>
    void RestoreOrientations()
    {
        if (_settings.Orientations is not { Count: > 0 }) return;
        var plan = OrientationMemory.Plan(_settings.Orientations, CurrentOrientations());
        foreach (var missing in plan.Missing)
            Log.Info($"Remembered orientation {ScreenRotation.Degrees(missing.Orientation)}° of {missing.Device} not applied: that monitor is not connected.");
        foreach (var (saved, now) in plan.Apply)
        {
            string? error = ScreenRotation.SetOrientation(now.Device, saved.Orientation, out string description);
            if (error is null)
            {
                Log.Info($"Restored {description}, the remembered orientation.");
                continue;
            }
            Log.Warn($"Couldn't restore {(description.Length > 0 ? description : now.Device)}: {error}");
            ShowNotice(error);
        }
    }

    /// <summary>Saves a monitor's current orientation; with <paramref name="onlyIfNew"/>, only if none is saved yet.</summary>
    void RememberOrientation(MonitorPlacement.MonitorRect? monitor, bool onlyIfNew)
    {
        if (monitor is not { } m) return;
        var now = CurrentOrientations().FirstOrDefault(c => c.Device.Equals(m.Device, StringComparison.OrdinalIgnoreCase));
        if (now.MonitorPath is not { Length: > 0 }) return;   // no hardware path: never remembered, never re-applied
        var saved = OrientationMemory.Find(_settings.Orientations, now.MonitorPath);
        if (saved?.Orientation == now.Orientation || (onlyIfNew && saved is not null)) return;
        Update(_settings with { Orientations = OrientationMemory.Record(_settings.Orientations, now) });
        Log.Info($"Remembering {ScreenRotation.Degrees(now.Orientation)}° for {now.Device}.");
    }

    /// <summary>A remembered monitor whose orientation changed while the panel runs was changed on purpose: follow it.</summary>
    void FollowOrientationChanges()
    {
        if (_settings.Orientations is not { Count: > 0 }) return;
        foreach (var (saved, now) in OrientationMemory.Plan(_settings.Orientations, CurrentOrientations()).Apply)
        {
            Update(_settings with { Orientations = OrientationMemory.Record(_settings.Orientations, now) });
            Log.Info($"{now.Device} was turned to {ScreenRotation.Degrees(now.Orientation)}°; remembering it.");
        }
    }

    /// <summary>Starts a new panel with the same switches, then exits; the new one picks up the saved layout.</summary>
    void RestartPanel()
    {
        Log.Info("Restarting the panel from the menu.");
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false };
        foreach (string arg in App.Args) start.ArgumentList.Add(arg);
        try
        {
            Process.Start(start);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Error("Couldn't start a new panel", ex);
            ShowNotice("Couldn't restart the panel: " + ex.Message);
            return;
        }
        Application.Current.Shutdown();
    }

    void ShowNotice(string text)
    {
        (Panel.DataContext as MainViewModel)?.ShowActionNotice(text);
        _noticeTimer.Stop();
        _noticeTimer.Start();
    }

    void ApplyLayout()
    {
        var layout = PanelLayout.Resolve(_settings, MonitorPlacement.Monitors());
        if (layout.Warning != _lastLayoutWarning)
        {
            _lastLayoutWarning = layout.Warning;
            if (layout.Warning is not null) Log.Warn(layout.Warning);
        }
        _fit = layout.Fit;
        // A layout transform, so the Viewbox scales the turned 400×1280 picture to the window.
        Panel.LayoutTransform = _fit.Turn switch
        {
            PanelTurn.Clockwise => new RotateTransform(90),
            PanelTurn.CounterClockwise => new RotateTransform(-90),
            _ => Transform.Identity,
        };
        MonitorPlacement.PlaceAt(Hwnd, layout.X, layout.Y, _fit.Width, _fit.Height, _topmost);
    }
}
