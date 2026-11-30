using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using KeyPulse.Core.Models;
using Brushes = System.Windows.Media.Brushes;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using Control = System.Windows.Controls.Control;
using Orientation = System.Windows.Controls.Orientation;
using WpfButtonBase = System.Windows.Controls.Primitives.ButtonBase;

namespace KeyPulse.App.Views;

public sealed class InteractiveKeyboardControl : StackPanel
{
    private readonly List<KeyCode> _allowedKeys;
    private readonly Action _onChanged;
    private readonly Dictionary<KeyCode, Button> _buttons = [];
    private bool _darkMode;

    private static readonly KeyCode[][] MainRows =
    [
        [KeyCode.Escape, KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6, KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.F10, KeyCode.F11, KeyCode.F12],
        [KeyCode.BackQuote, KeyCode.Digit1, KeyCode.Digit2, KeyCode.Digit3, KeyCode.Digit4, KeyCode.Digit5, KeyCode.Digit6, KeyCode.Digit7, KeyCode.Digit8, KeyCode.Digit9, KeyCode.Digit0, KeyCode.Minus, KeyCode.Equal, KeyCode.Backspace],
        [KeyCode.Tab, KeyCode.KeyQ, KeyCode.KeyW, KeyCode.KeyE, KeyCode.KeyR, KeyCode.KeyT, KeyCode.KeyY, KeyCode.KeyU, KeyCode.KeyI, KeyCode.KeyO, KeyCode.KeyP, KeyCode.LeftBracket, KeyCode.RightBracket, KeyCode.BackSlash],
        [KeyCode.CapsLock, KeyCode.KeyA, KeyCode.KeyS, KeyCode.KeyD, KeyCode.KeyF, KeyCode.KeyG, KeyCode.KeyH, KeyCode.KeyJ, KeyCode.KeyK, KeyCode.KeyL, KeyCode.SemiColon, KeyCode.Quote, KeyCode.Return],
        [KeyCode.ShiftLeft, KeyCode.KeyZ, KeyCode.KeyX, KeyCode.KeyC, KeyCode.KeyV, KeyCode.KeyB, KeyCode.KeyN, KeyCode.KeyM, KeyCode.Comma, KeyCode.Dot, KeyCode.Slash, KeyCode.ShiftRight],
        [KeyCode.ControlLeft, KeyCode.WinLeft, KeyCode.AltLeft, KeyCode.Space, KeyCode.AltRight, KeyCode.WinRight, KeyCode.ContextMenu, KeyCode.ControlRight]
    ];

    private static readonly KeyCode[][] ExtraRows =
    [
        [KeyCode.PrintScreen, KeyCode.ScrollLock, KeyCode.Pause, KeyCode.Insert, KeyCode.Home, KeyCode.PageUp, KeyCode.Delete, KeyCode.End, KeyCode.PageDown],
        [KeyCode.UpArrow, KeyCode.LeftArrow, KeyCode.DownArrow, KeyCode.RightArrow],
        [KeyCode.NumLock, KeyCode.NumpadDivide, KeyCode.NumpadMultiply, KeyCode.NumpadMinus, KeyCode.Numpad7, KeyCode.Numpad8, KeyCode.Numpad9, KeyCode.NumpadPlus, KeyCode.Numpad4, KeyCode.Numpad5, KeyCode.Numpad6, KeyCode.Numpad1, KeyCode.Numpad2, KeyCode.Numpad3, KeyCode.Numpad0, KeyCode.NumpadDecimal, KeyCode.NumpadReturn],
        [KeyCode.VolumeMute, KeyCode.VolumeDown, KeyCode.VolumeUp, KeyCode.MediaPrev, KeyCode.MediaPlayPause, KeyCode.MediaNext, KeyCode.MouseLeft, KeyCode.MouseMiddle, KeyCode.MouseRight, KeyCode.MouseBack, KeyCode.MouseForward, KeyCode.MouseDrag, KeyCode.ScrollUp, KeyCode.ScrollDown]
    ];

    public InteractiveKeyboardControl(List<KeyCode> allowedKeys, Action onChanged, bool darkMode = true)
    {
        _allowedKeys = allowedKeys;
        _onChanged = onChanged;
        _darkMode = darkMode;
        Orientation = Orientation.Vertical;
        BuildLayout();
    }

    public void RefreshStates()
    {
        foreach (var (code, btn) in _buttons)
        {
            ApplyVisual(btn, _allowedKeys.Contains(code), _darkMode);
        }
    }

    private void BuildLayout()
    {
        Children.Clear();
        _buttons.Clear();

        foreach (var row in MainRows)
        {
            Children.Add(BuildRow(row));
        }

        Children.Add(new TextBlock
        {
            Text = "NAVIGATION, NUMPAD, MEDIA & MOUSE INPUTS (Hold Ctrl + Click to toggle entire category)",
            Foreground = new SolidColorBrush(_darkMode ? Color.FromRgb(0xB9, 0xB1, 0xA5) : Color.FromRgb(0x3A, 0x39, 0x39)),
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(2, 12, 0, 5)
        });

        foreach (var row in ExtraRows)
        {
            Children.Add(BuildRow(row));
        }

        RefreshStates();
    }

    private WrapPanel BuildRow(KeyCode[] keys)
    {
        var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
        foreach (var code in keys)
        {
            var def = KeyMapRegistry.Get(code);
            var w = code switch
            {
                KeyCode.Space => 156.0,
                KeyCode.Backspace or KeyCode.Return or KeyCode.ShiftLeft or KeyCode.ShiftRight => 66.0,
                KeyCode.Tab or KeyCode.CapsLock => 56.0,
                KeyCode.ControlLeft or KeyCode.ControlRight or KeyCode.WinLeft or KeyCode.WinRight or KeyCode.AltLeft or KeyCode.AltRight => 48.0,
                _ => def.ShortLabel.Length > 3 ? 56.0 : 36.0
            };

            var btn = new Button
            {
                Content = def.ShortLabel,
                ToolTip = $"{def.Label} ({def.Category}) — Ctrl+Click toggles all {def.Category} keys",
                Width = w,
                Height = 32,
                Margin = new Thickness(2.5),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                Cursor = System.Windows.Input.Cursors.Hand,
                Padding = new Thickness(4, 2, 4, 3),
                FocusVisualStyle = null,
                Template = CreateKeycapTemplate()
            };

            btn.Click += (_, _) => OnKeyClicked(code);
            _buttons[code] = btn;
            row.Children.Add(btn);
        }
        return row;
    }

    private static ControlTemplate CreateKeycapTemplate()
    {
        var template = new ControlTemplate(typeof(Button));

        var outerFactory = new FrameworkElementFactory(typeof(Border));
        outerFactory.Name = "KeyShell";
        outerFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
        outerFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        outerFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        outerFactory.SetValue(Border.BorderThicknessProperty, new Thickness(1.5, 1.5, 1.5, 3));
        outerFactory.SetValue(Border.SnapsToDevicePixelsProperty, true);

        var topBevel = new FrameworkElementFactory(typeof(Border));
        topBevel.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
        topBevel.SetValue(Border.BorderBrushProperty, System.Windows.Media.Brushes.Transparent);
        topBevel.SetValue(Border.BorderThicknessProperty, new Thickness(0, 1, 0, 0));
        topBevel.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, System.Windows.VerticalAlignment.Center);

        topBevel.AppendChild(presenter);
        outerFactory.AppendChild(topBevel);
        template.VisualTree = outerFactory;

        var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(UIElement.OpacityProperty, 0.90, "KeyShell"));
        template.Triggers.Add(hoverTrigger);

        var pressTrigger = new Trigger { Property = WpfButtonBase.IsPressedProperty, Value = true };
        pressTrigger.Setters.Add(new Setter(Border.BorderThicknessProperty, new Thickness(1, 2, 1, 1), "KeyShell"));
        pressTrigger.Setters.Add(new Setter(UIElement.RenderTransformProperty, new TranslateTransform(0, 1.5), "KeyShell"));
        template.Triggers.Add(pressTrigger);

        return template;
    }

    private void OnKeyClicked(KeyCode code)
    {
        var ctrlHeld = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (ctrlHeld)
        {
            var category = KeyMapRegistry.Get(code).Category;
            var allInCat = KeyMapRegistry.All.Where(d => d.Category == category).Select(d => d.Code).ToList();
            var allEnabled = allInCat.All(c => _allowedKeys.Contains(c));
            if (allEnabled)
            {
                _allowedKeys.RemoveAll(c => allInCat.Contains(c));
            }
            else
            {
                foreach (var c in allInCat)
                {
                    if (!_allowedKeys.Contains(c)) _allowedKeys.Add(c);
                }
            }
        }
        else
        {
            if (_allowedKeys.Contains(code)) _allowedKeys.Remove(code);
            else _allowedKeys.Add(code);
        }

        RefreshStates();
        _onChanged();
    }

    private static void ApplyVisual(Button btn, bool enabled, bool darkMode)
    {
        var ink = darkMode ? Color.FromRgb(0xF3, 0xEB, 0xDD) : Color.FromRgb(0x02, 0x02, 0x02);
        if (enabled)
        {
            btn.Background = new SolidColorBrush(Color.FromRgb(0xFF, 0xC7, 0x00));
            btn.Foreground = new SolidColorBrush(Color.FromRgb(0x02, 0x02, 0x02));
        }
        else
        {
            btn.Background = new SolidColorBrush(darkMode ? Color.FromRgb(0x22, 0x20, 0x1E) : Colors.White);
            btn.Foreground = new SolidColorBrush(darkMode ? Color.FromRgb(0xB9, 0xB1, 0xA5) : Color.FromRgb(0x3A, 0x39, 0x39));
        }
        btn.BorderBrush = new SolidColorBrush(ink);
    }
}
