namespace KeyPulse.Core.Models;

public sealed record ScreenRect(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(int px, int py) => px >= X && px < Right && py >= Y && py < Bottom;
}

public sealed record MonitorInfoModel(
    string DeviceName,
    string FriendlyName,
    int Index,
    ScreenRect Bounds,
    ScreenRect WorkArea,
    uint DpiX,
    uint DpiY,
    bool IsPrimary)
{
    public double ScaleFactor => DpiX / 96.0;
    public string DisplayLabel => $"{FriendlyName} ({Bounds.Width}×{Bounds.Height}{(IsPrimary ? ", Primary" : "")})";
}
