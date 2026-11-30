using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using KeyPulse.Core.Models;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace KeyPulse.App.Views;

public sealed class MonitorMapCanvas : Canvas
{
    public event Action<MonitorInfoModel>? MonitorTileClicked;

    public MonitorMapCanvas()
    {
        Height = 200;
        ClipToBounds = true;
    }

    public void RenderTopology(
        IReadOnlyList<MonitorInfoModel> monitors,
        IReadOnlyList<MonitorInfoModel> activeTargets,
        bool darkMode)
    {
        Children.Clear();
        if (monitors.Count == 0) return;

        var width = ActualWidth > 80 ? ActualWidth : 680.0;
        var height = Height;
        var padding = 20.0;

        // Subtle backdrop dot matrix
        // Studio palette (kept in step with StudioWindow): ink outlines, flat fills, yellow accent.
        var ink = darkMode ? Color.FromRgb(0xF3, 0xEB, 0xDD) : Color.FromRgb(0x02, 0x02, 0x02);
        var muted = darkMode ? Color.FromRgb(0xB9, 0xB1, 0xA5) : Color.FromRgb(0x3A, 0x39, 0x39);
        var card = darkMode ? Color.FromRgb(0x22, 0x20, 0x1E) : Colors.White;
        var inset = darkMode ? Color.FromRgb(0x16, 0x15, 0x13) : Color.FromRgb(0xFF, 0xF6, 0xEC);
        var selected = darkMode ? Color.FromRgb(0x40, 0x35, 0x0A) : Color.FromRgb(0xFF, 0xEC, 0x99);
        var accentInk = Color.FromRgb(0x02, 0x02, 0x02);
        var mint = Color.FromRgb(0x5C, 0xF1, 0xA4);
        var dotColor = darkMode ? Color.FromArgb(65, 148, 163, 184) : Color.FromArgb(110, 148, 163, 184);
        Background = new DrawingBrush
        {
            Viewport = new Rect(0, 0, 18, 18),
            ViewportUnits = BrushMappingMode.Absolute,
            Viewbox = new Rect(0, 0, 18, 18),
            ViewboxUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.Tile,
            Drawing = new GeometryDrawing
            {
                Brush = new SolidColorBrush(dotColor),
                Geometry = new EllipseGeometry(new System.Windows.Point(9, 9), 1.1, 1.1)
            }
        };

        var minX = monitors.Min(m => m.Bounds.X);
        var minY = monitors.Min(m => m.Bounds.Y);
        var maxX = monitors.Max(m => m.Bounds.Right);
        var maxY = monitors.Max(m => m.Bounds.Bottom);

        var totalW = Math.Max(1, maxX - minX);
        var totalH = Math.Max(1, maxY - minY);
        var scale = Math.Min((width - padding * 2) / totalW, (height - padding * 2) / totalH);

        var drawnW = totalW * scale;
        var drawnH = totalH * scale;
        var offsetX = (width - drawnW) / 2.0;
        var offsetY = (height - drawnH) / 2.0;

        var targetSet = activeTargets.Select(m => m.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var mon in monitors)
        {
            var isTarget = targetSet.Contains(mon.DeviceName);
            var rx = offsetX + (mon.Bounds.X - minX) * scale;
            var ry = offsetY + (mon.Bounds.Y - minY) * scale;
            var rw = Math.Max(88, mon.Bounds.Width * scale);
            var rh = Math.Max(68, mon.Bounds.Height * scale);
            var dpiPct = (int)Math.Round(mon.ScaleFactor * 100);

            var cardBg = new SolidColorBrush(isTarget ? selected : card);

            var tile = new Border
            {
                Width = rw - 6,
                Height = rh - 6,
                CornerRadius = new CornerRadius(12),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = cardBg,
                BorderBrush = new SolidColorBrush(ink),
                BorderThickness = isTarget ? new Thickness(2, 2, 4, 4) : new Thickness(2),
                Padding = new Thickness(10, 8, 10, 8),
                ToolTip = $"{mon.DisplayLabel}\nResolution: {mon.Bounds.Width}×{mon.Bounds.Height} • DPI: {dpiPct}%\nClick to toggle this display"
            };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Top badge bar: Monitor # + Primary star on left, DPI pill on right
            var topBar = new DockPanel();
            var dpiPill = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(7, 2, 7, 2),
                Background = new SolidColorBrush(inset),
                BorderBrush = new SolidColorBrush(ink),
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = $"{dpiPct}% DPI",
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(muted)
                }
            };
            DockPanel.SetDock(dpiPill, Dock.Right);
            topBar.Children.Add(dpiPill);

            var idBadge = new TextBlock
            {
                Text = mon.IsPrimary ? $"Display #{mon.Index} (primary)" : $"Display #{mon.Index}",
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(ink),
                VerticalAlignment = VerticalAlignment.Center
            };
            topBar.Children.Add(idBadge);
            Grid.SetRow(topBar, 0);
            root.Children.Add(topBar);

            // Center resolution info
            var centerStack = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            centerStack.Children.Add(new TextBlock
            {
                Text = $"{mon.Bounds.Width} × {mon.Bounds.Height}",
                FontSize = rh > 110 ? 15 : 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(ink),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            if (rh > 105)
            {
                centerStack.Children.Add(new TextBlock
                {
                    Text = mon.IsPrimary ? "Primary Display" : "Extended Display",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(muted),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 2, 0, 0)
                });
            }
            Grid.SetRow(centerStack, 1);
            root.Children.Add(centerStack);

            // Bottom status badge
            var statusPill = new Border
            {
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 3, 9, 3),
                HorizontalAlignment = HorizontalAlignment.Center,
                Background = new SolidColorBrush(isTarget ? mint : inset),
                BorderBrush = new SolidColorBrush(ink),
                BorderThickness = new Thickness(1.5),
                Child = new TextBlock
                {
                    Text = isTarget ? "ACTIVE TARGET" : "CLICK TO TARGET",
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(isTarget ? accentInk : muted)
                }
            };
            Grid.SetRow(statusPill, 2);
            root.Children.Add(statusPill);

            tile.Child = root;
            tile.MouseLeftButtonUp += (_, _) => MonitorTileClicked?.Invoke(mon);

            SetLeft(tile, rx + 3);
            SetTop(tile, ry + 3);
            Children.Add(tile);
        }
    }
}
