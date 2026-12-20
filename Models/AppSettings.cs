namespace GlassMusic.Models;
public sealed class AppSettings
{
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = 12;
    public bool AutoConnect { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public bool HoverExpand { get; set; } = true;
    public bool HideInFullscreen { get; set; } = true;
    public double GlassOpacity { get; set; } = .88;
}
