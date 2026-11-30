using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Threading;
using KeyPulse.App.Windows;
using KeyPulse.Audio;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Core.Storage;
using KeyPulse.Windows;
using Application = System.Windows.Application;

namespace KeyPulse.App.Services;

public sealed class AppController : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _tickTimer;
    private readonly DispatcherTimer _saveDebounceTimer;
    private readonly Dictionary<string, OverlayWindow> _overlayWindows = new(StringComparer.OrdinalIgnoreCase);
    private MouseCursorWindow? _mouseWindow;
    private NotifyIcon? _trayIcon;
    private ToolStripMenuItem? _toggleActiveItem;
    private ToolStripMenuItem? _toggleSoundItem;
    private ToolStripMenuItem? _monitorsSubMenu;
    private string? _lastActiveWindowMonitor;
    private bool _disposed;

    // Latest unprocessed pointer position, packed as (x << 32) | y. Mouse moves arrive far
    // faster than the screen refreshes, so they are coalesced into one UI update each.
    private long _pendingMove;
    private int _movePending;
    private int _lastRenderedKeyVersion = -1;
    private bool _mouseVisualShown;

    private const int ActiveTickMs = 75;
    private const int ForegroundPollMs = 500;

    public AppSettings Settings { get; private set; }
    public KeyVisualizationEngine Engine { get; private set; }
    public PolyphonicSoundEngine SoundEngine { get; }
    public DisplayMonitorService MonitorService { get; }
    public InputHookService HookService { get; }
    public IReadOnlyList<MonitorInfoModel> AvailableMonitors { get; private set; } = [];
    public ObservableCollection<string> RecentDiagnostics { get; } = [];

    /// <summary>The event log is only filled while the Studio window is on screen to read it.</summary>
    public bool CaptureDiagnostics { get; set; }

    public event Action? SettingsUpdated;
    public event Action? MonitorsUpdated;
    public event Action? OpenStudioRequested;

    /// <summary>Forwards the current engine's StateChanged, surviving engine replacement on import/reset.</summary>
    public event Action? EngineStateChanged;

    public AppController(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        Settings = SettingsStore.LoadOrDefault();
        MonitorService = new DisplayMonitorService();
        SoundEngine = new PolyphonicSoundEngine();
        HookService = new InputHookService { AutoPauseOnPasswordApps = Settings.General.AutoPauseOnPasswordApps };
        HookService.SetPrivateApps(Settings.General.PrivateApps);
        Engine = CreateEngine(Settings);

        RefreshMonitors(ensureSelection: true);
        MonitorService.MonitorsChanged += () => _dispatcher.BeginInvoke(() => RefreshMonitors(ensureSelection: false));
        HookService.InputReceived += OnRawInputReceived;

        // Runs only while something on screen can expire (see UpdateTickTimer); idle means zero wakeups.
        _tickTimer = new DispatcherTimer(DispatcherPriority.Normal, _dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(ActiveTickMs)
        };
        _tickTimer.Tick += OnTick;

        _saveDebounceTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _saveDebounceTimer.Tick += (_, _) =>
        {
            _saveDebounceTimer.Stop();
            SettingsStore.Save(Settings);
        };
    }

    public void Start()
    {
        InitializeTrayIcon();
        SyncStartupState();
        SyncOverlayWindows();
        HookService.Start();
        if (Settings.Sound.Enabled)
        {
            SoundEngine.Prewarm(Settings.Sound.Profile);
        }
        UpdateTickTimer();
    }

    public void SaveAndApplySettings()
    {
        HookService.AutoPauseOnPasswordApps = Settings.General.AutoPauseOnPasswordApps;
        HookService.SetPrivateApps(Settings.General.PrivateApps);
        _saveDebounceTimer.Stop();
        _saveDebounceTimer.Start();
        SyncOverlayWindows();
        RefreshTrayMenuState();
        RenderAllOverlays(force: true);
        SettingsUpdated?.Invoke();
    }

    public void ReplaceSettings(AppSettings updated)
    {
        Settings = updated;
        Engine = CreateEngine(Settings);
        SaveAndApplySettings();
    }

    public void RefreshMonitors(bool ensureSelection)
    {
        AvailableMonitors = MonitorService.GetMonitors();

        if (ensureSelection && Settings.Display.SelectedMonitorIds.Count == 0 && AvailableMonitors.Count > 0)
        {
            var primary = MonitorResolver.GetPrimaryOrFirst(AvailableMonitors);
            Settings.Display.SelectedMonitorIds.Add(primary.DeviceName);
            SettingsStore.Save(Settings);
        }

        SyncOverlayWindows();
        RefreshTrayMenuState();
        MonitorsUpdated?.Invoke();
    }

    public IReadOnlyList<MonitorInfoModel> GetCurrentTargetMonitors()
    {
        return MonitorResolver.ResolveOverlayTargetMonitors(
            Settings.Display,
            AvailableMonitors,
            Engine.Mouse.X,
            Engine.Mouse.Y,
            _lastActiveWindowMonitor);
    }

    public void ToggleVisualizerActive()
    {
        Settings.General.VisualizerEnabled = !Settings.General.VisualizerEnabled;
        if (!Settings.General.VisualizerEnabled)
        {
            Engine.ClearOverlay();
        }
        SaveAndApplySettings();
    }

    public void ToggleSoundEnabled()
    {
        Settings.Sound.Enabled = !Settings.Sound.Enabled;
        SaveAndApplySettings();
    }

    public void TogglePrivacyPause()
    {
        Settings.General.PrivacyModePaused = !Settings.General.PrivacyModePaused;
        if (Settings.General.PrivacyModePaused)
        {
            Engine.ClearOverlay();
        }
        SaveAndApplySettings();
    }

    public void IdentifyMonitors()
    {
        var targets = GetCurrentTargetMonitors().Select(m => m.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var mon in AvailableMonitors)
        {
            var badge = new MonitorBadgeWindow(mon, targets.Contains(mon.DeviceName));
            badge.Show();
        }
    }

    public void SimulateKeyCombo(params KeyCode[] keys)
    {
        var now = DateTime.UtcNow;
        foreach (var k in keys)
        {
            Engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyDown, k, ActiveProcessName: "KeyPulse.Studio"), now);
        }
        foreach (var k in keys)
        {
            Engine.ProcessEvent(new RawInputEvent(InputEventKind.KeyUp, k), now);
        }
    }

    private KeyVisualizationEngine CreateEngine(AppSettings settings)
    {
        var eng = new KeyVisualizationEngine(settings);
        eng.StateChanged += () =>
        {
            RenderAllOverlays(force: false);
            EngineStateChanged?.Invoke();
        };
        eng.ToggleShortcutTriggered += () => _dispatcher.BeginInvoke(ToggleVisualizerActive);
        eng.SoundTriggerRequested += (key, isDown) => SoundEngine.PlayKeySound(key, isDown, Settings.Sound);
        return eng;
    }

    private void OnRawInputReceived(RawInputEvent ev)
    {
        if (ev.Kind == InputEventKind.MouseMove)
        {
            Interlocked.Exchange(ref _pendingMove, ((long)ev.MouseX << 32) | (uint)ev.MouseY);
            if (Interlocked.Exchange(ref _movePending, 1) == 0)
            {
                _dispatcher.BeginInvoke(DispatcherPriority.Render, FlushPendingMove);
            }
            return;
        }

        _dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
        {
            if (_disposed) return;

            // Keep ordering: a move that arrived before this event is applied first.
            FlushPendingMove();

            if (CaptureDiagnostics)
            {
                var label = ev.Kind switch
                {
                    InputEventKind.KeyDown => $"DOWN {KeyMapRegistry.Get(ev.Key).Label} ({ev.ActiveProcessName})",
                    InputEventKind.KeyUp => $"UP   {KeyMapRegistry.Get(ev.Key).Label}",
                    InputEventKind.MouseButtonDown => $"CLICK {KeyMapRegistry.Get(ev.Key).Label} @ ({ev.MouseX},{ev.MouseY})",
                    InputEventKind.MouseButtonUp => $"REL   {KeyMapRegistry.Get(ev.Key).Label}",
                    InputEventKind.MouseWheel => $"WHEEL {(ev.WheelDelta > 0 ? "UP" : "DOWN")} ({ev.WheelDelta})",
                    _ => ev.Kind.ToString()
                };
                RecentDiagnostics.Insert(0, $"[{DateTime.Now:HH:mm:ss.fff}] {label}");
                while (RecentDiagnostics.Count > 35)
                {
                    RecentDiagnostics.RemoveAt(RecentDiagnostics.Count - 1);
                }
            }

            ProcessInput(ev);
        });
    }

    private void FlushPendingMove()
    {
        if (Interlocked.Exchange(ref _movePending, 0) == 0 || _disposed) return;

        var packed = Interlocked.Read(ref _pendingMove);
        int x = (int)(packed >> 32), y = (int)(packed & 0xFFFFFFFF);
        // By now the pointer has settled; use its true position rather than the hook's raw one.
        if (InputHookService.TryGetCursorPosition(out var cx, out var cy))
        {
            x = cx;
            y = cy;
        }
        ProcessInput(new RawInputEvent(InputEventKind.MouseMove, MouseX: x, MouseY: y));
    }

    private void ProcessInput(RawInputEvent ev)
    {
        var followCursor = Settings.Display.MonitorMode == MonitorTargetingMode.FollowCursor &&
                           ev.Kind is InputEventKind.MouseMove or InputEventKind.MouseButtonDown;

        var prevMonitor = followCursor
            ? MonitorResolver.ResolveMonitorAtPoint(AvailableMonitors, Engine.Mouse.X, Engine.Mouse.Y)?.DeviceName
            : null;

        Engine.ProcessEvent(ev, DateTime.UtcNow);

        if (followCursor)
        {
            var nextMonitor = MonitorResolver.ResolveMonitorAtPoint(AvailableMonitors, Engine.Mouse.X, Engine.Mouse.Y)?.DeviceName;
            if (!string.Equals(prevMonitor, nextMonitor, StringComparison.OrdinalIgnoreCase))
            {
                SyncOverlayWindows();
            }
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_disposed) return;

        if (Settings.Display.MonitorMode == MonitorTargetingMode.FollowActiveWindow)
        {
            var fgMonitor = MonitorService.GetForegroundMonitorDeviceName();
            if (!string.IsNullOrWhiteSpace(fgMonitor) &&
                !string.Equals(fgMonitor, _lastActiveWindowMonitor, StringComparison.OrdinalIgnoreCase))
            {
                _lastActiveWindowMonitor = fgMonitor;
                SyncOverlayWindows();
            }
        }

        Engine.Tick(DateTime.UtcNow);
        UpdateTickTimer();
    }

    /// <summary>
    /// The timer exists to expire lingering keys and scroll state, and to notice foreground-window
    /// changes in Follow Active Window mode. When none of that is pending it is stopped outright,
    /// so an idle KeyPulse does not wake the CPU at all.
    /// </summary>
    private void UpdateTickTimer()
    {
        if (_disposed) return;

        var hasExpiringState = Engine.Groups.Count > 0 || Engine.Mouse.LastScrollAtUtc.HasValue;
        var pollForeground = Settings.Display.MonitorMode == MonitorTargetingMode.FollowActiveWindow &&
                             Engine.ShouldVisualizeCapture();

        if (!hasExpiringState && !pollForeground)
        {
            if (_tickTimer.IsEnabled) _tickTimer.Stop();
            return;
        }

        var interval = TimeSpan.FromMilliseconds(hasExpiringState ? ActiveTickMs : ForegroundPollMs);
        if (_tickTimer.Interval != interval) _tickTimer.Interval = interval;
        if (!_tickTimer.IsEnabled) _tickTimer.Start();
    }

    private void SyncOverlayWindows()
    {
        var active = Engine.ShouldVisualizeCapture();
        var targets = active ? GetCurrentTargetMonitors() : [];
        var targetMap = targets.ToDictionary(m => m.DeviceName, StringComparer.OrdinalIgnoreCase);

        // Close windows no longer targeted
        foreach (var existingId in _overlayWindows.Keys.ToList())
        {
            if (!targetMap.ContainsKey(existingId))
            {
                _overlayWindows[existingId].Close();
                _overlayWindows.Remove(existingId);
            }
        }

        // Create or update targeted monitor windows
        foreach (var monitor in targets)
        {
            if (_overlayWindows.TryGetValue(monitor.DeviceName, out var win))
            {
                win.ApplyMonitorBounds(monitor);
                if (!win.IsVisible) win.Show();
            }
            else
            {
                var newWin = new OverlayWindow(monitor);
                _overlayWindows[monitor.DeviceName] = newWin;
                newWin.Show();
                _lastRenderedKeyVersion = -1;
            }
        }

        // Mouse indicator overlay
        var needMouse = active && (Settings.Mouse.ShowClicks || Settings.Mouse.ShowIndicator);
        if (needMouse)
        {
            if (_mouseWindow is null)
            {
                _mouseWindow = new MouseCursorWindow();
                _mouseWindow.Show();
            }
            else if (!_mouseWindow.IsVisible)
            {
                _mouseWindow.Show();
            }
        }
        else if (_mouseWindow is not null && _mouseWindow.IsVisible)
        {
            _mouseWindow.Hide();
        }
    }

    private void RenderAllOverlays(bool force)
    {
        var capturing = Engine.ShouldVisualizeCapture();

        // Keycaps only need redrawing when keys changed. Pointer movement raises the same
        // event but leaves the key version untouched, so it skips straight to the cursor visual.
        var keyVersion = capturing ? Engine.KeyStateVersion : -2;
        if (force || keyVersion != _lastRenderedKeyVersion)
        {
            _lastRenderedKeyVersion = keyVersion;
            foreach (var win in _overlayWindows.Values)
            {
                if (capturing)
                {
                    win.RenderState(Engine.Groups, Engine.PressedKeys, Settings);
                }
                else
                {
                    win.RenderState([], [], Settings);
                }
            }
        }

        if (capturing)
        {
            RenderMouseVisual(force);
        }

        UpdateTickTimer();
    }

    private void RenderMouseVisual(bool force)
    {
        if (_mouseWindow is null || !(Settings.Mouse.ShowClicks || Settings.Mouse.ShowIndicator)) return;

        var mouse = Engine.Mouse;
        var settings = Settings.Mouse;

        // With nothing drawn around the cursor there is no reason to move a window on every mouse move.
        var hasSomethingToShow =
            (settings.ShowClicks && settings.KeepHighlight) ||
            (settings.ShowIndicator && settings.KeepIndicator) ||
            mouse.PressedButton is not null ||
            mouse.WheelDirection != 0 ||
            mouse.IsDragging ||
            (mouse.LastClickAtUtc is { } clickedAt && (DateTime.UtcNow - clickedAt).TotalMilliseconds < 700);

        if (!force && !hasSomethingToShow && !_mouseVisualShown) return;
        _mouseVisualShown = hasSomethingToShow;

        // Optionally restrict mouse cursor visual to overlay monitors if requested
        if (!Settings.Display.MouseIndicatorFollowsCursorMonitor)
        {
            var cursorMonitor = MonitorResolver.ResolveMonitorAtPoint(AvailableMonitors, mouse.X, mouse.Y);
            var targets = GetCurrentTargetMonitors();
            var allowed = cursorMonitor is not null &&
                          targets.Any(m => string.Equals(m.DeviceName, cursorMonitor.DeviceName, StringComparison.OrdinalIgnoreCase));
            if (!allowed)
            {
                if (_mouseWindow.IsVisible) _mouseWindow.Hide();
                return;
            }
            if (!_mouseWindow.IsVisible) _mouseWindow.Show();
        }

        _mouseWindow.UpdatePositionAndVisual(mouse, settings);
    }

    private void SyncStartupState()
    {
        StartupManager.SetEnabled(Settings.General.LaunchOnStartup);
    }

    private void InitializeTrayIcon()
    {
        Icon? icon = null;
        try
        {
            var streamInfo = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
            if (streamInfo is not null)
            {
                icon = new Icon(streamInfo.Stream);
            }
        }
        catch
        {
            // ignore
        }
        icon ??= SystemIcons.Application;

        var menu = new ContextMenuStrip();
        var openItem = new ToolStripMenuItem("Open KeyPulse Studio", null, (_, _) => _dispatcher.BeginInvoke(() => OpenStudioRequested?.Invoke()))
        {
            Font = new Font(System.Drawing.SystemFonts.MenuFont ?? Control.DefaultFont, System.Drawing.FontStyle.Bold)
        };
        _toggleActiveItem = new ToolStripMenuItem("Visualizer Active", null, (_, _) => _dispatcher.BeginInvoke(ToggleVisualizerActive));
        _toggleSoundItem = new ToolStripMenuItem("Keystroke Sound", null, (_, _) => _dispatcher.BeginInvoke(ToggleSoundEnabled));
        _monitorsSubMenu = new ToolStripMenuItem("Target Monitors");
        var identifyItem = new ToolStripMenuItem("Identify Monitors", null, (_, _) => _dispatcher.BeginInvoke(IdentifyMonitors));
        var quitItem = new ToolStripMenuItem("Quit KeyPulse", null, (_, _) => _dispatcher.BeginInvoke(() => Application.Current.Shutdown()));

        menu.Items.Add(openItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_toggleActiveItem);
        menu.Items.Add(_toggleSoundItem);
        menu.Items.Add(_monitorsSubMenu);
        menu.Items.Add(identifyItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(quitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = icon,
            Text = "KeyPulse Pro — Keystroke & Sound Visualizer",
            Visible = true,
            ContextMenuStrip = menu
        };
        _trayIcon.DoubleClick += (_, _) => _dispatcher.BeginInvoke(() => OpenStudioRequested?.Invoke());

        RefreshTrayMenuState();
    }

    private void RefreshTrayMenuState()
    {
        if (_trayIcon is null) return;

        if (_toggleActiveItem is not null)
        {
            _toggleActiveItem.Checked = Settings.General.VisualizerEnabled && !Settings.General.PrivacyModePaused;
            _toggleActiveItem.Text = Settings.General.VisualizerEnabled ? "Visualizer: Active (Click to Pause)" : "Visualizer: Paused (Click to Activate)";
        }

        if (_toggleSoundItem is not null)
        {
            _toggleSoundItem.Checked = Settings.Sound.Enabled;
            _toggleSoundItem.Text = $"Sound Effects ({Settings.Sound.Profile})";
        }

        if (_monitorsSubMenu is not null)
        {
            _monitorsSubMenu.DropDownItems.Clear();

            var allItem = new ToolStripMenuItem("All Monitors")
            {
                Checked = Settings.Display.MonitorMode == MonitorTargetingMode.AllMonitors
            };
            allItem.Click += (_, _) => _dispatcher.BeginInvoke(() =>
            {
                Settings.Display.MonitorMode = MonitorTargetingMode.AllMonitors;
                SaveAndApplySettings();
            });
            _monitorsSubMenu.DropDownItems.Add(allItem);

            var cursorItem = new ToolStripMenuItem("Follow Mouse Cursor")
            {
                Checked = Settings.Display.MonitorMode == MonitorTargetingMode.FollowCursor
            };
            cursorItem.Click += (_, _) => _dispatcher.BeginInvoke(() =>
            {
                Settings.Display.MonitorMode = MonitorTargetingMode.FollowCursor;
                SaveAndApplySettings();
            });
            _monitorsSubMenu.DropDownItems.Add(cursorItem);

            var winItem = new ToolStripMenuItem("Follow Active Window")
            {
                Checked = Settings.Display.MonitorMode == MonitorTargetingMode.FollowActiveWindow
            };
            winItem.Click += (_, _) => _dispatcher.BeginInvoke(() =>
            {
                Settings.Display.MonitorMode = MonitorTargetingMode.FollowActiveWindow;
                SaveAndApplySettings();
            });
            _monitorsSubMenu.DropDownItems.Add(winItem);

            _monitorsSubMenu.DropDownItems.Add(new ToolStripSeparator());

            foreach (var mon in AvailableMonitors)
            {
                var isChecked = Settings.Display.MonitorMode == MonitorTargetingMode.SelectedMonitors &&
                                Settings.Display.SelectedMonitorIds.Contains(mon.DeviceName, StringComparer.OrdinalIgnoreCase);
                var mItem = new ToolStripMenuItem(mon.DisplayLabel) { Checked = isChecked };
                mItem.Click += (_, _) => _dispatcher.BeginInvoke(() =>
                {
                    Settings.Display.MonitorMode = MonitorTargetingMode.SelectedMonitors;
                    Settings.Display.SelectedMonitorIds.Clear();
                    Settings.Display.SelectedMonitorIds.Add(mon.DeviceName);
                    SaveAndApplySettings();
                });
                _monitorsSubMenu.DropDownItems.Add(mItem);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _tickTimer.Stop();
        if (_saveDebounceTimer.IsEnabled)
        {
            _saveDebounceTimer.Stop();
            SettingsStore.Save(Settings);
        }
        HookService.Dispose();
        MonitorService.Dispose();
        SoundEngine.Dispose();

        foreach (var w in _overlayWindows.Values)
        {
            w.Close();
        }
        _overlayWindows.Clear();
        _mouseWindow?.Close();

        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
    }
}
