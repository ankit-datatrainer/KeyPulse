using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Windows;

namespace KeyPulse.App.Windows;

public partial class MouseCursorWindow : Window
{
    private IntPtr _hwnd;

    public MouseCursorWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        InputHookService.MakeWindowClickThroughOverlay(_hwnd);
    }

    public void UpdatePositionAndVisual(MouseRuntimeState state, MouseSettings settings)
    {
        if (_hwnd != IntPtr.Zero)
        {
            // Follow the visible pointer, not the hook's pre-acceleration coordinates, and centre on
            // the window's real pixel size so it stays exact on any display scale or monitor.
            if (!InputHookService.TryGetCursorPosition(out var x, out var y))
            {
                x = state.X;
                y = state.Y;
            }
            InputHookService.CenterWindowOnPhysicalPoint(_hwnd, x, y);
        }

        MouseVisual.UpdateVisual(state, settings, isPreview: false);
    }
}
