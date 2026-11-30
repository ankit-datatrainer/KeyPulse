using System.Windows;
using System.Windows.Interop;
using KeyPulse.Core.Engine;
using KeyPulse.Core.Models;
using KeyPulse.Windows;

namespace KeyPulse.App.Windows;

public partial class OverlayWindow : Window
{
    private IntPtr _hwnd;
    public MonitorInfoModel Monitor { get; private set; }

    public OverlayWindow(MonitorInfoModel monitor)
    {
        Monitor = monitor;
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        InputHookService.MakeWindowClickThroughOverlay(_hwnd);
        ApplyMonitorBounds(Monitor);
    }

    public void ApplyMonitorBounds(MonitorInfoModel monitor)
    {
        Monitor = monitor;
        if (_hwnd == IntPtr.Zero) return;

        InputHookService.PositionWindowPhysicalPixels(
            _hwnd,
            monitor.WorkArea.X,
            monitor.WorkArea.Y,
            monitor.WorkArea.Width,
            monitor.WorkArea.Height);
    }

    public void RenderState(IReadOnlyList<KeyGroup> groups, IReadOnlyList<KeyCode> pressedKeys, AppSettings settings)
    {
        VisualizerPanel.RenderGroups(groups, pressedKeys, settings, isPreviewMode: false);
    }

    public void ResetAnimationCache() => VisualizerPanel.ResetSeenCache();
}
