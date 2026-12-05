using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using HairDoctor.Models;
using HairDoctor.Services;

namespace HairDoctor.Views;

public partial class MediaViewerWindow : Window
{
    readonly List<MediaFile> _items;
    int _index;
    readonly DispatcherTimer _timer;
    bool _dragging;
    bool _playing;

    public MediaViewerWindow(List<MediaFile> items, int index)
    {
        InitializeComponent();
        _items = items;
        _index = index;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => UpdatePosition();

        Loaded += (_, _) => ShowCurrent();
        Closed += (_, _) => { _timer.Stop(); Player.Close(); };
    }

    void ShowCurrent()
    {
        if (_items.Count == 0) { Close(); return; }
        var m = _items[_index];

        Player.Stop();
        Player.Source = null;
        Zoom.ScaleX = Zoom.ScaleY = 1;

        InfoText.Text = $"{m.Stage}  •  {m.AddedAt:yyyy/MM/dd}  •  {_index + 1} من {_items.Count}";
        CaptionText.Text = m.Caption;

        if (!File.Exists(m.FullPath))
        {
            ViewImage.Source = null;
            CaptionText.Text = "الملف غير موجود على الجهاز";
        }

        if (m.IsVideo)
        {
            ViewImage.Visibility = Visibility.Collapsed;
            Player.Visibility = Visibility.Visible;
            VideoBar.Visibility = Visibility.Visible;
            if (File.Exists(m.FullPath))
            {
                Player.Source = new Uri(m.FullPath);
                Player.Play();
                _playing = true;
                PlayIcon.Text = "";
                _timer.Start();
            }
        }
        else
        {
            _timer.Stop();
            Player.Visibility = Visibility.Collapsed;
            VideoBar.Visibility = Visibility.Collapsed;
            ViewImage.Visibility = Visibility.Visible;
            ViewImage.Source = Helpers.LoadImage(m.FullPath);
        }

        PrevBtn.IsEnabled = _index > 0;
        NextBtn.IsEnabled = _index < _items.Count - 1;
    }

    // ============ تنقل ============
    void Prev_Click(object sender, RoutedEventArgs e) { if (_index > 0) { _index--; ShowCurrent(); } }
    void Next_Click(object sender, RoutedEventArgs e) { if (_index < _items.Count - 1) { _index++; ShowCurrent(); } }

    void Window_KeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Left: Prev_Click(null, null); break;
            case Key.Right: Next_Click(null, null); break;
            case Key.Escape: Close(); break;
            case Key.Space: if (_items[_index].IsVideo) PlayPause_Click(null, null); break;
        }
    }

    void OpenExternal_Click(object sender, RoutedEventArgs e) => Helpers.OpenUrl(_items[_index].FullPath);

    // ============ تكبير ============
    void SetZoom(double z)
    {
        z = Math.Clamp(z, 0.5, 5);
        Zoom.ScaleX = Zoom.ScaleY = z;
    }

    void ZoomIn_Click(object sender, RoutedEventArgs e) => SetZoom(Zoom.ScaleX * 1.25);
    void ZoomOut_Click(object sender, RoutedEventArgs e) => SetZoom(Zoom.ScaleX / 1.25);

    void Content_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_items[_index].IsImage) SetZoom(Zoom.ScaleX * (e.Delta > 0 ? 1.15 : 1 / 1.15));
    }

    // ============ فيديو ============
    void PlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (_playing) { Player.Pause(); PlayIcon.Text = ""; }
        else { Player.Play(); PlayIcon.Text = ""; }
        _playing = !_playing;
    }

    void Player_MediaOpened(object sender, RoutedEventArgs e)
    {
        if (Player.NaturalDuration.HasTimeSpan)
            PosSlider.Maximum = Player.NaturalDuration.TimeSpan.TotalSeconds;
        PosSlider.Value = 0;
    }

    void Player_MediaEnded(object sender, RoutedEventArgs e)
    {
        Player.Stop();
        _playing = false;
        PlayIcon.Text = "";
        PosSlider.Value = 0;
    }

    void Player_MediaFailed(object sender, ExceptionRoutedEventArgs e) =>
        Helpers.Warn("تعذر تشغيل الفيديو داخل البرنامج. جرّب زر «فتح بالبرنامج الافتراضي».\n" + e.ErrorException?.Message);

    void UpdatePosition()
    {
        if (_dragging || !Player.NaturalDuration.HasTimeSpan) return;
        PosSlider.Value = Player.Position.TotalSeconds;
        TimeText.Text = $"{Player.Position:mm\\:ss} / {Player.NaturalDuration.TimeSpan:mm\\:ss}";
    }

    void PosSlider_DragStarted(object sender, DragStartedEventArgs e) => _dragging = true;

    void PosSlider_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        _dragging = false;
        Player.Position = TimeSpan.FromSeconds(PosSlider.Value);
    }

    void PosSlider_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) Player.Position = TimeSpan.FromSeconds(PosSlider.Value);
    }
}
