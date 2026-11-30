using KeyPulse.Core.Models;

namespace KeyPulse.Core.Engine;

public enum InputEventKind
{
    KeyDown,
    KeyUp,
    MouseButtonDown,
    MouseButtonUp,
    MouseMove,
    MouseWheel
}

public readonly record struct RawInputEvent(
    InputEventKind Kind,
    KeyCode Key = KeyCode.Unknown,
    int MouseX = 0,
    int MouseY = 0,
    int WheelDelta = 0,
    string ActiveProcessName = "");

public sealed class KeyStrokeEntry
{
    public KeyStrokeEntry(KeyCode code, DateTime timestampUtc)
    {
        Code = code;
        PressedCount = 1;
        LastPressedAtUtc = timestampUtc;
    }

    public KeyCode Code { get; }
    public int PressedCount { get; set; }
    public DateTime LastPressedAtUtc { get; set; }
    public bool IsModifier => KeyMapRegistry.IsModifierKey(Code);
}

public sealed class KeyGroup
{
    public string Id { get; } = Guid.NewGuid().ToString("N")[..8];
    public List<KeyStrokeEntry> Keys { get; } = [];
    public DateTime CreatedAtUtc { get; init; }
    public DateTime? ArchivedAtUtc { get; set; }
    public string? MatchedCaption { get; set; }
    public string? ActiveProcessName { get; set; }
}

public sealed class MouseRuntimeState
{
    public int X { get; set; }
    public int Y { get; set; }
    public KeyCode? PressedButton { get; set; }
    public int WheelDirection { get; set; } // +1 up, -1 down, 0 idle
    public DateTime? LastScrollAtUtc { get; set; }
    public DateTime? LastClickAtUtc { get; set; }
    public KeyCode? LastClickButton { get; set; }
    public bool IsDragging { get; set; }
    public (int X, int Y)? DragStart { get; set; }
}

public sealed class KeyVisualizationEngine
{
    private const double ScrollLingerMs = 320.0;
    private readonly AppSettings _settings;
    private readonly List<KeyCode> _pressedKeys = [];
    private readonly List<KeyGroup> _groups = [];
    private readonly MouseRuntimeState _mouse = new();
    private DateTime _lastToggleTriggerUtc = DateTime.MinValue;
    private bool _settingsStudioOpen;

    public KeyVisualizationEngine(AppSettings settings)
    {
        _settings = settings;
    }

    public IReadOnlyList<KeyCode> PressedKeys => _pressedKeys;
    public IReadOnlyList<KeyGroup> Groups => _groups;
    public MouseRuntimeState Mouse => _mouse;
    public bool IsStudioOpen
    {
        get => _settingsStudioOpen;
        set => _settingsStudioOpen = value;
    }

    /// <summary>
    /// Increments whenever the visible key groups or pressed keys change. Pure pointer
    /// movement leaves it alone, so renderers can skip rebuilding keycaps on mouse moves.
    /// </summary>
    public int KeyStateVersion { get; private set; }

    public event Action? StateChanged;
    public event Action? ToggleShortcutTriggered;
    public event Action<KeyCode, bool>? SoundTriggerRequested;

    public void ProcessEvent(RawInputEvent ev, DateTime utcNow)
    {
        switch (ev.Kind)
        {
            case InputEventKind.KeyDown:
                HandleKeyDown(ev.Key, ev.ActiveProcessName, utcNow, emitSound: true);
                break;
            case InputEventKind.KeyUp:
                HandleKeyUp(ev.Key, utcNow, emitSound: true);
                break;
            case InputEventKind.MouseMove:
                HandleMouseMove(ev.MouseX, ev.MouseY, ev.ActiveProcessName, utcNow);
                break;
            case InputEventKind.MouseButtonDown:
                HandleMouseButtonDown(ev.Key, ev.MouseX, ev.MouseY, ev.ActiveProcessName, utcNow);
                break;
            case InputEventKind.MouseButtonUp:
                HandleMouseButtonUp(ev.Key, utcNow);
                break;
            case InputEventKind.MouseWheel:
                HandleMouseWheel(ev.WheelDelta, ev.ActiveProcessName, utcNow);
                break;
        }
    }

    private void RaiseChanged(bool keysChanged = true)
    {
        if (keysChanged)
        {
            unchecked { KeyStateVersion++; }
        }
        StateChanged?.Invoke();
    }

    public void Tick(DateTime utcNow)
    {
        var changed = false;

        if (_mouse.LastScrollAtUtc.HasValue &&
            (utcNow - _mouse.LastScrollAtUtc.Value).TotalMilliseconds > ScrollLingerMs)
        {
            if (_pressedKeys.Contains(KeyCode.ScrollUp))
            {
                HandleKeyUp(KeyCode.ScrollUp, utcNow, emitSound: false);
                changed = true;
            }
            if (_pressedKeys.Contains(KeyCode.ScrollDown))
            {
                HandleKeyUp(KeyCode.ScrollDown, utcNow, emitSound: false);
                changed = true;
            }
            _mouse.WheelDirection = 0;
            _mouse.LastScrollAtUtc = null;
            changed = true;
        }

        if (!_settingsStudioOpen)
        {
            var lingerMs = Math.Max(200.0, _settings.General.LingerDurationSeconds * 1000.0);
            for (var i = _groups.Count - 1; i >= 0; i--)
            {
                var group = _groups[i];
                var before = group.Keys.Count;
                group.Keys.RemoveAll(entry =>
                {
                    if (group.ArchivedAtUtc is null && _pressedKeys.Contains(entry.Code))
                    {
                        return false;
                    }

                    var lastActivity = group.ArchivedAtUtc.HasValue && group.ArchivedAtUtc.Value > entry.LastPressedAtUtc
                        ? group.ArchivedAtUtc.Value
                        : entry.LastPressedAtUtc;
                    return (utcNow - lastActivity).TotalMilliseconds >= lingerMs;
                });

                if (group.Keys.Count != before)
                {
                    changed = true;
                }

                if (group.Keys.Count == 0)
                {
                    _groups.RemoveAt(i);
                    changed = true;
                }
            }
        }

        if (changed)
        {
            RaiseChanged();
        }
    }

    public void ClearOverlay()
    {
        _pressedKeys.Clear();
        _groups.Clear();
        _mouse.PressedButton = null;
        _mouse.IsDragging = false;
        _mouse.WheelDirection = 0;
        RaiseChanged();
    }

    public bool ShouldVisualizeCapture()
    {
        return _settings.General.VisualizerEnabled && !_settings.General.PrivacyModePaused;
    }

    private void HandleKeyDown(KeyCode key, string processName, DateTime utcNow, bool emitSound)
    {
        if (key == KeyCode.Unknown) return;

        var isRepeat = _pressedKeys.Contains(key);
        if (!isRepeat)
        {
            _pressedKeys.Add(key);
        }

        // Check global Toggle Shortcut even when visualizer is paused!
        if (!isRepeat && MatchesToggleShortcut(_pressedKeys, _settings.General.ToggleShortcut))
        {
            if ((utcNow - _lastToggleTriggerUtc).TotalMilliseconds > 250)
            {
                _lastToggleTriggerUtc = utcNow;
                ToggleShortcutTriggered?.Invoke();
            }
            return;
        }

        // Audio feedback
        if (emitSound && !isRepeat && ShouldPlaySound(key))
        {
            SoundTriggerRequested?.Invoke(key, true);
        }

        if (!ShouldVisualizeCapture()) return;

        // If filter rejects current pressed keys, do not create or mutate overlay groups
        if (ShouldIgnoreEvent(_pressedKeys))
        {
            return;
        }

        var visiblePressed = GetVisiblePressedKeys(_pressedKeys);
        if (visiblePressed.Count == 0 || (_settings.General.FilterMode == FilterMode.Custom && !visiblePressed.Contains(key)))
        {
            return;
        }

        // Group creation / update logic
        if (_groups.Count > 0 &&
            _groups[^1].ArchivedAtUtc is { } archivedAt &&
            (utcNow - archivedAt).TotalMilliseconds <= 1500 &&
            visiblePressed.Count == 1 &&
            _groups[^1].Keys.Count == 1 &&
            _groups[^1].Keys[0].Code == key)
        {
            // Repeat-tap on same single key: unarchive & increment press counter (x2, x3, ...)
            var repeatGroup = _groups[^1];
            repeatGroup.ArchivedAtUtc = null;
            repeatGroup.Keys[0].PressedCount += 1;
            repeatGroup.Keys[0].LastPressedAtUtc = utcNow;
            repeatGroup.ActiveProcessName = string.IsNullOrWhiteSpace(processName) ? repeatGroup.ActiveProcessName : processName;
            repeatGroup.MatchedCaption = ResolveSmartCaption(repeatGroup.Keys, processName);
        }
        else if (_groups.Count == 0 || _groups[^1].ArchivedAtUtc is not null)
        {
            var newGroup = new KeyGroup
            {
                CreatedAtUtc = utcNow,
                ActiveProcessName = processName
            };
            foreach (var pk in visiblePressed)
            {
                newGroup.Keys.Add(new KeyStrokeEntry(pk, utcNow));
            }
            newGroup.MatchedCaption = ResolveSmartCaption(newGroup.Keys, processName);
            _groups.Add(newGroup);
        }
        else
        {
            var activeGroup = _groups[^1];
            activeGroup.ActiveProcessName = string.IsNullOrWhiteSpace(processName) ? activeGroup.ActiveProcessName : processName;

            // If a prior non-modifier key in the active group was already released while modifiers remain held
            // (e.g., Ctrl+C followed by Ctrl+V while still holding Ctrl), start a clean new chord group.
            if (activeGroup.Keys.Any(k => !k.IsModifier && !visiblePressed.Contains(k.Code)))
            {
                activeGroup.ArchivedAtUtc = utcNow;
                var nextChord = new KeyGroup
                {
                    CreatedAtUtc = utcNow,
                    ActiveProcessName = processName
                };
                foreach (var pk in visiblePressed)
                {
                    nextChord.Keys.Add(new KeyStrokeEntry(pk, utcNow));
                }
                nextChord.MatchedCaption = ResolveSmartCaption(nextChord.Keys, processName);
                _groups.Add(nextChord);
            }
            else
            {
                var existing = activeGroup.Keys.FirstOrDefault(k => k.Code == key);
                if (existing is not null)
                {
                    existing.PressedCount += 1;
                    existing.LastPressedAtUtc = utcNow;
                }
                else
                {
                    // Keep held modifiers + newly pressed key together in the current group
                    activeGroup.Keys.Add(new KeyStrokeEntry(key, utcNow));
                }

                // Cap single group size nicely if someone mashes 6+ non-modifier keys while holding nothing
                if (activeGroup.Keys.Count > 6 && activeGroup.Keys.All(k => !k.IsModifier))
                {
                    activeGroup.ArchivedAtUtc = utcNow;
                    var overflowGroup = new KeyGroup { CreatedAtUtc = utcNow, ActiveProcessName = processName };
                    overflowGroup.Keys.Add(new KeyStrokeEntry(key, utcNow));
                    overflowGroup.MatchedCaption = ResolveSmartCaption(overflowGroup.Keys, processName);
                    _groups.Add(overflowGroup);
                }
                else
                {
                    activeGroup.MatchedCaption = ResolveSmartCaption(activeGroup.Keys, processName);
                }
            }
        }

        EnforceHistoryLimit(utcNow);
        RaiseChanged();
    }

    private void HandleKeyUp(KeyCode key, DateTime utcNow, bool emitSound)
    {
        if (key == KeyCode.Unknown) return;

        var wasPressed = _pressedKeys.Remove(key);
        if (emitSound && wasPressed && _settings.Sound.PlayKeyUpSound && ShouldPlaySound(key))
        {
            SoundTriggerRequested?.Invoke(key, false);
        }

        if (_groups.Count > 0 && _groups[^1].ArchivedAtUtc is null)
        {
            // Archive active group once all held keys (or all non-modifier keys and modifiers) release
            if (_pressedKeys.Count == 0)
            {
                _groups[^1].ArchivedAtUtc = utcNow;
            }
        }

        RaiseChanged();
    }

    private void HandleMouseMove(int x, int y, string processName, DateTime utcNow)
    {
        _mouse.X = x;
        _mouse.Y = y;

        if (_mouse.PressedButton == KeyCode.MouseLeft &&
            _mouse.DragStart is { } start &&
            !_mouse.IsDragging)
        {
            var dx = x - start.X;
            var dy = y - start.Y;
            var distSq = dx * dx + dy * dy;
            var thresh = Math.Max(4, _settings.Mouse.DragThresholdPx);
            if (distSq >= thresh * thresh)
            {
                _mouse.IsDragging = true;
                if (_settings.Mouse.ShowMouseEventsInOverlay && ShouldVisualizeCapture())
                {
                    // Replace LeftClick in pressed keys with MouseDrag
                    _pressedKeys.Remove(KeyCode.MouseLeft);
                    if (_groups.Count > 0 && _groups[^1].ArchivedAtUtc is null)
                    {
                        var leftEntry = _groups[^1].Keys.FirstOrDefault(k => k.Code == KeyCode.MouseLeft);
                        if (leftEntry is not null)
                        {
                            _groups[^1].Keys.Remove(leftEntry);
                        }
                    }
                    HandleKeyDown(KeyCode.MouseDrag, processName, utcNow, emitSound: false);
                }
            }
        }

        RaiseChanged(keysChanged: false);
    }

    private void HandleMouseButtonDown(KeyCode button, int x, int y, string processName, DateTime utcNow)
    {
        _mouse.X = x;
        _mouse.Y = y;
        _mouse.PressedButton = button;
        _mouse.LastClickAtUtc = utcNow;
        _mouse.LastClickButton = button;
        _mouse.DragStart = (x, y);
        _mouse.IsDragging = false;

        if (_settings.Sound.PlayMouseClickSound && ShouldPlaySound(button))
        {
            SoundTriggerRequested?.Invoke(button, true);
        }

        if (_settings.Mouse.ShowMouseEventsInOverlay && ShouldVisualizeCapture())
        {
            HandleKeyDown(button, processName, utcNow, emitSound: false);
        }
        else
        {
            RaiseChanged();
        }
    }

    private void HandleMouseButtonUp(KeyCode button, DateTime utcNow)
    {
        var wasDragging = _mouse.IsDragging;
        _mouse.PressedButton = null;
        _mouse.DragStart = null;
        _mouse.IsDragging = false;

        if (_settings.Mouse.ShowMouseEventsInOverlay)
        {
            HandleKeyUp(wasDragging ? KeyCode.MouseDrag : button, utcNow, emitSound: false);
        }
        else
        {
            RaiseChanged();
        }
    }

    private void HandleMouseWheel(int delta, string processName, DateTime utcNow)
    {
        if (delta == 0) return;

        var wheelDir = Math.Sign(delta);
        var key = wheelDir > 0 ? KeyCode.ScrollUp : KeyCode.ScrollDown;
        var opposite = wheelDir > 0 ? KeyCode.ScrollDown : KeyCode.ScrollUp;

        if (_pressedKeys.Contains(opposite))
        {
            HandleKeyUp(opposite, utcNow, emitSound: false);
        }

        _mouse.WheelDirection = wheelDir;
        _mouse.LastScrollAtUtc = utcNow;

        if (_settings.Mouse.ShowMouseEventsInOverlay && ShouldVisualizeCapture())
        {
            if (!_pressedKeys.Contains(key))
            {
                HandleKeyDown(key, processName, utcNow, emitSound: false);
            }
            else if (_groups.Count > 0)
            {
                var entry = _groups[^1].Keys.FirstOrDefault(k => k.Code == key);
                if (entry is not null)
                {
                    entry.PressedCount += 1;
                    entry.LastPressedAtUtc = utcNow;
                    RaiseChanged();
                }
            }
        }
        else
        {
            RaiseChanged();
        }
    }

    public bool ShouldIgnoreEvent(IReadOnlyList<KeyCode> keys)
    {
        if (keys.Count == 0) return true;

        return _settings.General.FilterMode switch
        {
            FilterMode.Off => false,
            FilterMode.Hotkeys => !keys.Any(KeyMapRegistry.IsModifierKey),
            FilterMode.Custom => !keys.Any(k => _settings.General.AllowedKeys.Contains(k)),
            _ => false
        };
    }

    private List<KeyCode> GetVisiblePressedKeys(IReadOnlyList<KeyCode> pressed)
    {
        if (_settings.General.FilterMode != FilterMode.Custom)
        {
            return [.. pressed];
        }

        var hasAllowedModifier = pressed.Any(k => KeyMapRegistry.IsModifierKey(k) && _settings.General.AllowedKeys.Contains(k));
        return pressed
            .Where(k => _settings.General.AllowedKeys.Contains(k) || (hasAllowedModifier && !KeyMapRegistry.IsModifierKey(k)))
            .ToList();
    }

    public string? ResolveSmartCaption(IReadOnlyList<KeyStrokeEntry> entries, string? activeProcessName)
    {
        if (!_settings.SmartCaptions.Enabled || entries.Count == 0) return null;

        var normalizedTokens = entries
            .Select(e => KeyMapRegistry.ToNormalizedComboToken(e.Code))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var comboKey = string.Join("+", OrderTokens(normalizedTokens));

        // 1. Prefer process-specific match first
        if (!string.IsNullOrWhiteSpace(activeProcessName))
        {
            var procMatch = _settings.SmartCaptions.Rules.FirstOrDefault(r =>
                r.Enabled &&
                !string.IsNullOrWhiteSpace(r.ProcessFilter) &&
                string.Equals(r.ProcessFilter.Trim(), activeProcessName.Trim(), StringComparison.OrdinalIgnoreCase) &&
                NormalizeComboString(r.Combo) == comboKey);
            if (procMatch is not null) return procMatch.Caption;
        }

        // 2. Fallback to global match
        var globalMatch = _settings.SmartCaptions.Rules.FirstOrDefault(r =>
            r.Enabled &&
            string.IsNullOrWhiteSpace(r.ProcessFilter) &&
            NormalizeComboString(r.Combo) == comboKey);

        return globalMatch?.Caption;
    }

    public static string NormalizeComboString(string combo)
    {
        var parts = combo
            .Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.ToUpperInvariant() switch
            {
                "CONTROL" or "CTRL" or "CONTROLLEFT" or "CONTROLRIGHT" => "Ctrl",
                "SHIFT" or "SHIFTLEFT" or "SHIFTRIGHT" => "Shift",
                "ALT" or "ALTLEFT" or "ALTRIGHT" => "Alt",
                "WIN" or "META" or "CMD" or "WINLEFT" or "WINRIGHT" => "Win",
                _ => p
            })
            .Distinct(StringComparer.OrdinalIgnoreCase);

        return string.Join("+", OrderTokens(parts));
    }

    private static IEnumerable<string> OrderTokens(IEnumerable<string> tokens)
    {
        int Rank(string t) => t switch
        {
            "Ctrl" => 0,
            "Win" => 1,
            "Alt" => 2,
            "Shift" => 3,
            _ => 4
        };
        return tokens.OrderBy(Rank).ThenBy(t => t, StringComparer.OrdinalIgnoreCase);
    }

    public static bool MatchesToggleShortcut(IReadOnlyList<KeyCode> pressed, IReadOnlyList<KeyCode> shortcut)
    {
        if (shortcut.Count == 0 || pressed.Count < shortcut.Count) return false;

        var pressedNorm = pressed.Select(KeyMapRegistry.ToNormalizedComboToken).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var shortcutNorm = shortcut.Select(KeyMapRegistry.ToNormalizedComboToken).ToHashSet(StringComparer.OrdinalIgnoreCase);

        return shortcutNorm.Count > 0 && shortcutNorm.SetEquals(pressedNorm);
    }

    private bool ShouldPlaySound(KeyCode key)
    {
        if (!_settings.Sound.Enabled || _settings.Sound.Volume <= 0.001) return false;
        if (_settings.General.PrivacyModePaused) return false;
        if (_settings.Sound.OnlyWhenOverlayActive && !_settings.General.VisualizerEnabled) return false;
        return key != KeyCode.Unknown;
    }

    private void EnforceHistoryLimit(DateTime utcNow)
    {
        if (!_settings.General.ShowEventHistory)
        {
            while (_groups.Count > 1)
            {
                _groups.RemoveAt(0);
            }
            return;
        }

        var max = Math.Clamp(_settings.General.MaxHistoryCount, 2, 12);
        while (_groups.Count > max)
        {
            _groups.RemoveAt(0);
        }

        // Mark older groups as archived if not already
        for (var i = 0; i < _groups.Count - 1; i++)
        {
            _groups[i].ArchivedAtUtc ??= utcNow;
        }
    }
}
