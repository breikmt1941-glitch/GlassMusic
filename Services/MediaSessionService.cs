
using System.IO;
using Windows.Media.Control;
using Windows.Storage.Streams;
using GlassMusic.Models;

namespace GlassMusic.Services;

/// <summary>Reads and controls the Windows GSMTC session. It deliberately filters for Yandex instead of taking the system's arbitrary current session.</summary>
public sealed class MediaSessionService : IDisposable
{
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _disposed;
    public event EventHandler<PlayerSnapshot>? SnapshotChanged;
    public PlayerSnapshot Current { get; private set; } = PlayerSnapshot.Disconnected("Яндекс Музыка не обнаружена");

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.SessionsChanged += OnSessionsChanged;
            await SelectYandexSessionAsync(ct);
        }
        catch (Exception ex) { Publish(PlayerSnapshot.Disconnected($"Не удалось получить медиасессии Windows: {ex.Message}")); }
    }

    private async void OnSessionsChanged(GlobalSystemMediaTransportControlsSessionManager sender, SessionsChangedEventArgs args)
        => await SelectYandexSessionAsync();

    private async Task SelectYandexSessionAsync(CancellationToken ct = default)
    {
        if (_manager is null || _disposed) return;
        await _gate.WaitAsync(ct);
        try
        {
            var candidate = _manager.GetSessions().FirstOrDefault(IsYandexSession);
            if (candidate is null)
            {
                _session = null;
                Publish(PlayerSnapshot.Disconnected("Яндекс Музыка недоступна. Откройте приложение и начните воспроизведение."));
                return;
            }
            if (!ReferenceEquals(candidate, _session))
            {
                if (_session is not null) Unsubscribe(_session);
                _session = candidate;
                _session.MediaPropertiesChanged += OnMediaChanged;
                _session.PlaybackInfoChanged += OnPlaybackChanged;
                _session.TimelinePropertiesChanged += OnTimelineChanged;
            }
            await RefreshAsync(ct);
        }
        finally { _gate.Release(); }
    }

    private static bool IsYandexSession(GlobalSystemMediaTransportControlsSession s)
    {
        var id = s.SourceAppUserModelId ?? "";
        return id.Contains("yandex", StringComparison.OrdinalIgnoreCase) || id.Contains("music", StringComparison.OrdinalIgnoreCase) && id.Contains("yandex", StringComparison.OrdinalIgnoreCase);
    }

    private async void OnMediaChanged(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) => await RefreshAsync();
    private async void OnPlaybackChanged(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) => await RefreshAsync();
    private async void OnTimelineChanged(GlobalSystemMediaTransportControlsSession s, TimelinePropertiesChangedEventArgs e) => await RefreshAsync();

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        var s = _session;
        if (s is null) return;
        try
        {
            var props = await s.TryGetMediaPropertiesAsync().AsTask(ct);
            var playback = s.GetPlaybackInfo();
            var timeline = s.GetTimelineProperties();
            Uri? artwork = null;
            if (props.Thumbnail is not null)
            {
                using var stream = await props.Thumbnail.OpenReadAsync().AsTask(ct);
                var bytes = new byte[checked((int)stream.Size)];
                using var reader = new DataReader(stream);
                await reader.LoadAsync((uint)stream.Size);
                reader.ReadBytes(bytes);
                var ext = stream.ContentType.Contains("png", StringComparison.OrdinalIgnoreCase) ? ".png" : ".jpg";
                var cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassMusic", "artwork" + ext);
                Directory.CreateDirectory(Path.GetDirectoryName(cache)!);
                await File.WriteAllBytesAsync(cache, bytes, ct);
                artwork = new Uri(cache);
            }
            var track = new TrackInfo(props.Title ?? "Неизвестный трек", props.Artist ?? "", props.AlbumTitle ?? "", artwork,
                timeline.EndTime - timeline.StartTime);
            var info = playback.Controls;
            Publish(new PlayerSnapshot(track, playback.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing,
                timeline.Position, info.IsPlayPauseToggleEnabled || info.IsPauseEnabled || info.IsPlayEnabled,
                info.IsNextEnabled, info.IsPreviousEnabled, s.SourceAppUserModelId ?? "", "Подключено к Яндекс Музыке"));
        }
        catch (Exception ex) { Publish(PlayerSnapshot.Disconnected($"Сессия временно недоступна: {ex.Message}")); }
    }

    public async Task TogglePlayPauseAsync() { if (_session is null) return; await _session.TryTogglePlayPauseAsync(); await RefreshAsync(); }
    public async Task NextAsync() { if (_session is null || !Current.CanNext) return; await _session.TrySkipNextAsync(); await RefreshAsync(); }
    public async Task PreviousAsync() { if (_session is null || !Current.CanPrevious) return; await _session.TrySkipPreviousAsync(); await RefreshAsync(); }
    public async Task SeekAsync(TimeSpan position) { if (_session is null) return; await _session.TryChangePlaybackPositionAsync(checked(Math.Max(0L, position.Ticks))); await RefreshAsync(); }

    private void Publish(PlayerSnapshot value) { Current = value; SnapshotChanged?.Invoke(this, value); }
    private void Unsubscribe(GlobalSystemMediaTransportControlsSession s)
    {
        s.MediaPropertiesChanged -= OnMediaChanged;
        s.PlaybackInfoChanged -= OnPlaybackChanged;
        s.TimelinePropertiesChanged -= OnTimelineChanged;
    }
    public void Dispose()
    {
        _disposed = true;
        if (_manager is not null) _manager.SessionsChanged -= OnSessionsChanged;
        if (_session is not null) { _session.MediaPropertiesChanged -= OnMediaChanged; _session.PlaybackInfoChanged -= OnPlaybackChanged; _session.TimelinePropertiesChanged -= OnTimelineChanged; }
        _gate.Dispose();
    }
}
