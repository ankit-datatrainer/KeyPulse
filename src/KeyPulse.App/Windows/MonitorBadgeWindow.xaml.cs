using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using KeyPulse.Core.Models;
using KeyPulse.Windows;
using Color = System.Windows.Media.Color;

namespace KeyPulse.App.Windows;

public partial class MonitorBadgeWindow : Window
{
    private readonly MonitorInfoModel _monitor;
    private readonly bool _isTarget;

    public MonitorBadgeWindow(MonitorInfoModel monitor, bool isTarget)
    {
        _monitor = monitor;
        _isTarget = isTarget;
        InitializeComponent();

        TitleText.Text = monitor.FriendlyName;
        SubtitleText.Text = $"{monitor.Bounds.Width}×{monitor.Bounds.Height} • {(int)Math.Round(monitor.ScaleFactor * 100)}% DPI" +
                            (_isTarget ? " • OVERLAY ACTIVE" : " • Inactive");
        BadgeBorder.Background = new SolidColorBrush(_isTarget ? Color.FromRgb(0xFF, 0xC7, 0x00) : Colors.White);

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            InputHookService.MakeWindowClickThroughOverlay(hwnd);
            var dpi = VisualTreeHelper.GetDpi(this);
            var w = (int)Math.Round(ActualWidth * dpi.DpiScaleX);
            var h = (int)Math.Round(ActualHeight * dpi.DpiScaleY);
            var x = _monitor.Bounds.X + (_monitor.Bounds.Width - w) / 2;
            var y = _monitor.Bounds.Y + (_monitor.Bounds.Height - h) / 2;
            InputHookService.PositionWindowPhysicalPixels(hwnd, x, y, w, h);
        };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.4) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            Close();
        };
        timer.Start();
    }
}
