using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GlassMusic.Models;
using GlassMusic.Services;

namespace GlassMusic.Views;
public partial class MainWindow : Window
{
    private readonly MediaSessionService _media = new();
    private readonly SettingsService _settingsService = new();
    private readonly AppSettings _settings;
    private readonly DispatcherTimer _positionTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private bool _connected, _expanded, _full, _updatingSlider;
    private DateTime _lastPositionSync = DateTime.UtcNow;
    private TimeSpan _position;

    public MainWindow()
    {
        InitializeComponent();
        _settings = _settingsService.Load();
        if (!double.IsNaN(_settings.Left)) Left = _settings.Left;
        Top = _settings.Top;
        _media.SnapshotChanged += Media_SnapshotChanged;
        _positionTimer.Tick += (_, _) => UpdateProgress();
        _positionTimer.Start();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => WindowEffects.EnableAcrylic(this);
    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        ConnectButton.IsEnabled = false; ConnectButton.Content = "Подключение..."; ConnectionStatus.Text = "Поиск медиасессии Яндекс Музыки";
        await _media.InitializeAsync();
        var s = _media.Current;
        _connected = !string.IsNullOrWhiteSpace(s.SourceAppId);
        if (_connected) { ConnectionStatus.Text = "Подключено"; ConnectionStatus.Foreground = System.Windows.Media.Brushes.LightGreen; StartButton.IsEnabled = true; ConnectButton.Content = "✓ Яндекс Музыка подключена"; }
        else { ConnectionStatus.Text = s.Status; ConnectButton.Content = "Повторить подключение"; ConnectButton.IsEnabled = true; }
    }
    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (!_connected) return;
        WelcomePanel.Visibility = Visibility.Collapsed; PlayerPanel.Visibility = Visibility.Visible;
        Width = 250; Height = 68; Left = (SystemParameters.WorkArea.Width - Width) / 2; Top = 10;
        CompactPanel.Visibility = Visibility.Visible; ExpandedPanel.Visibility = Visibility.Collapsed; FullPanel.Visibility = Visibility.Collapsed;
        Render(_media.Current);
    }
    private void Media_SnapshotChanged(object? sender, PlayerSnapshot e) => Dispatcher.Invoke(() =>
    {
        if (string.IsNullOrEmpty(e.SourceAppId) && PlayerPanel.Visibility == Visibility.Visible) TrackStatus.Text = "Яндекс Музыка недоступна";
        else Render(e);
        if (!string.IsNullOrEmpty(e.SourceAppId)) _connected = true;
    });
    private void Render(PlayerSnapshot s)
    {
        CompactTitle.Text = s.Track.Title; TrackTitle.Text = s.Track.Title; TrackArtist.Text = s.Track.Artist; TrackStatus.Text = s.Status;
        FullTitle.Text = s.Track.Title; FullArtist.Text = s.Track.Artist;
        PlayButton.Content = FullPlayButton.Content = s.IsPlaying ? "Ⅱ" : "▶";
        _position = s.Position; _lastPositionSync = DateTime.UtcNow;
        if (s.Track.ArtworkUri is { } uri)
        {
            try { var img = new BitmapImage(); img.BeginInit(); img.UriSource = uri; img.CacheOption = BitmapCacheOption.OnLoad; img.EndInit(); CompactArtwork.Source = img; ExpandedArtwork.Source = img; FullArtwork.Source = img; } catch { }
        }
        _updatingSlider = true; ProgressSlider.Maximum = Math.Max(1, s.Track.Duration.TotalSeconds); ProgressSlider.Value = Math.Clamp(s.Position.TotalSeconds, 0, ProgressSlider.Maximum); _updatingSlider = false;
    }
    private void Window_MouseEnter(object sender, MouseEventArgs e)
    {
        if (!_settings.HoverExpand || PlayerPanel.Visibility != Visibility.Visible || _full || _expanded) return;
        _expanded = true; ExpandedPanel.Visibility = Visibility.Visible; Width = 360; Height = 175;
    }
    private async void Window_MouseLeave(object sender, MouseEventArgs e)
    {
        if (!_expanded || _full) return;
        await Task.Delay(320);
        if (IsMouseOver) return;
        _expanded = false; ExpandedPanel.Visibility = Visibility.Collapsed; Width = 250; Height = 68;
    }
    private void Compact_Click(object sender, MouseButtonEventArgs e)
    {
        if (_expanded || _full) return;
        _full = true; _expanded = false; ExpandedPanel.Visibility = Visibility.Collapsed; FullPanel.Visibility = Visibility.Visible;
        Width = 790; Height = 500; Left = (SystemParameters.WorkArea.Width - Width) / 2; Top = (SystemParameters.WorkArea.Height - Height) / 2;
    }
    private void Full_Click(object sender, RoutedEventArgs e) => Compact_Click(sender, null!);
    private async void PlayPause_Click(object sender, RoutedEventArgs e) => await _media.TogglePlayPauseAsync();
    private async void Next_Click(object sender, RoutedEventArgs e) => await _media.NextAsync();
    private async void Previous_Click(object sender, RoutedEventArgs e) => await _media.PreviousAsync();
    private async void Progress_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!_updatingSlider && _full && _media.Current.Track.Duration > TimeSpan.Zero) await _media.SeekAsync(TimeSpan.FromSeconds(e.NewValue));
    }
    private void UpdateProgress()
    {
        if (!_full || _media.Current.Track.Duration <= TimeSpan.Zero || _media.Current.IsPlaying is false) return;
        var current = _position + (DateTime.UtcNow - _lastPositionSync);
        _updatingSlider = true; ProgressSlider.Value = Math.Clamp(current.TotalSeconds, 0, ProgressSlider.Maximum); _updatingSlider = false;
    }
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Escape && _full) CollapseToCompact(); }
    private void CollapseToCompact()
    {
        _full = false; FullPanel.Visibility = Visibility.Collapsed; Width = 250; Height = 68; Left = (SystemParameters.WorkArea.Width - Width) / 2; Top = 10;
    }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
    protected override void OnClosing(CancelEventArgs e)
    {
        _settings.Left = Left; _settings.Top = Top; _settingsService.Save(_settings); _positionTimer.Stop(); _media.Dispose(); base.OnClosing(e); Application.Current.Shutdown();
    }
}
