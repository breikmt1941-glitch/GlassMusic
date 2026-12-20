namespace GlassMusic.Models;
public sealed record TrackInfo(string Title, string Artist, string Album, Uri? ArtworkUri, TimeSpan Duration)
{
    public static TrackInfo Empty { get; } = new("Нет воспроизведения", "Откройте Яндекс Музыку", "", null, TimeSpan.Zero);
}
