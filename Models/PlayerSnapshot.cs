namespace GlassMusic.Models;
public sealed record PlayerSnapshot(TrackInfo Track, bool IsPlaying, TimeSpan Position, bool CanPlayPause, bool CanNext, bool CanPrevious, string SourceAppId, string Status)
{
    public static PlayerSnapshot Disconnected(string status) => new(TrackInfo.Empty, false, TimeSpan.Zero, false, false, false, "", status);
}
