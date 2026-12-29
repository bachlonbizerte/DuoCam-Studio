using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using System.Windows.Threading;
using Window = System.Windows.Window;
using Rect = OpenCvSharp.Rect;

namespace DuoCamStudio.App;

public partial class MainWindow : Window
{
    private readonly CameraService _cameras = new();
    private readonly SharedFramePublisher _framePublisher = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly UserSettings _settings = UserSettings.Load();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _frames;
    private long _lastFpsTick;
    private long _framesAtLastTick;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += RenderTick;
        Loaded += async (_, _) => await RefreshCamerasAsync();
    }

    private async Task RefreshCamerasAsync()
    {
        StatusText.Text = "Preparing demo sources and scanning cameras…";
        var physicalDevices = await Task.Run(() => _cameras.Discover());
        var devices = new List<CameraDevice>
        {
            new(-1, "Demo · Color bars"),
            new(-2, "Demo · Moving target")
        };
        devices.AddRange(physicalDevices);

        _loading = true;
        Camera1Combo.ItemsSource = devices;
        Camera2Combo.ItemsSource = devices;
        Camera1Combo.SelectedItem = devices.FirstOrDefault(d => d.Index == _settings.Camera1Index)
            ?? devices.First(d => d.Index == -1);
        Camera2Combo.SelectedItem = devices.FirstOrDefault(d => d.Index == _settings.Camera2Index)
            ?? devices.First(d => d.Index == -2);
        LayoutCombo.SelectedIndex = Math.Max(0, LayoutIndex(_settings.Layout));
        PipPositionCombo.SelectedIndex = PipPositionIndex(_settings.PipPosition);
        _loading = false;

        StatusText.Text = physicalDevices.Count == 0
            ? "Demo mode ready. No physical cameras detected."
            : $"Demo mode ready · {physicalDevices.Count} physical camera(s) detected.";
        OpenSelectedCameras();
        _timer.Start();
    }

    private static int LayoutIndex(string name) => name switch
    {
        "Side by Side" => 1, "Split 70 / 30" => 2, "Camera 1 only" => 3, "Camera 2 only" => 4, "Swap cameras" => 5, _ => 0
    };

    private void OpenSelectedCameras()
    {
        _cameras.Close(1);
        _cameras.Close(2);

        if (Camera1Combo.SelectedItem is CameraDevice first)
        {
            var opened = first.Index < 0
                ? _cameras.OpenDemo(1, first.Index)
                : _cameras.Open(1, first.Index);
            if (!opened) StatusText.Text = $"Could not open {first.Name}.";
        }

        if (Camera2Combo.SelectedItem is CameraDevice second)
        {
            var opened = second.Index < 0
                ? _cameras.OpenDemo(2, second.Index)
                : _cameras.Open(2, second.Index);
            if (!opened) StatusText.Text = $"Could not open {second.Name}.";
        }

        SaveSettings();
    }

    private static int PipPositionIndex(string? position) => position switch
    {
        "Top left" => 1, "Bottom right" => 2, "Bottom left" => 3, "Center" => 4, _ => 0
    };

    private string SelectedPipPosition() => (PipPositionCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Top right";

    private void RenderTick(object? sender, EventArgs e)
    {
        using var first = _cameras.TryRead(1, out var f) ? f : null;
        using var second = _cameras.TryRead(2, out var s) ? s : null;
        if (first is null && second is null) { EmptyHint.Visibility = Visibility.Visible; return; }
        using var output = Compose(first, second, SelectedLayout(), SelectedPipPosition());
        _framePublisher.Publish(output);
        PreviewImage.Source = BitmapSourceConverter.ToBitmapSource(output);
        EmptyHint.Visibility = Visibility.Collapsed;
        _frames++;
        var elapsed = _clock.ElapsedMilliseconds;
        if (elapsed - _lastFpsTick >= 1000)
        {
            FpsText.Text = $"{(_frames - _framesAtLastTick) * 1000.0 / Math.Max(1, elapsed - _lastFpsTick):0} FPS";
            _framesAtLastTick = _frames;
            _lastFpsTick = elapsed;
        }
    }

    private string SelectedLayout() => (LayoutCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Picture in Picture";

    private static Mat Compose(Mat? a, Mat? b, string layout, string pipPosition)
    {
        var canvas = new Mat(new OpenCvSharp.Size(1920, 1080), MatType.CV_8UC3, Scalar.Black);
        var first = layout == "Swap cameras" ? b : a;
        var second = layout == "Swap cameras" ? a : b;
        if (layout == "Camera 1 only") { DrawFit(canvas, a, new Rect(0, 0, 1920, 1080)); return canvas; }
        if (layout == "Camera 2 only") { DrawFit(canvas, b, new Rect(0, 0, 1920, 1080)); return canvas; }
        if (layout == "Side by Side")
        {
            DrawFit(canvas, first, new Rect(0, 0, 960, 1080)); DrawFit(canvas, second, new Rect(960, 0, 960, 1080));
        }
        else if (layout == "Split 70 / 30")
        {
            DrawFit(canvas, first, new Rect(0, 0, 1344, 1080)); DrawFit(canvas, second, new Rect(1344, 0, 576, 1080));
        }
        else
        {
            DrawFit(canvas, first, new Rect(0, 0, 1920, 1080));
            var pip = PipRectangle(pipPosition);
            DrawFit(canvas, second, pip);
            Cv2.Rectangle(canvas, new Rect(pip.X - 3, pip.Y - 3, pip.Width + 6, pip.Height + 6), Scalar.White, 3);
        }
        return canvas;
    }

    private static Rect PipRectangle(string position)
    {
        const int width = 560, height = 315, margin = 40;
        return position switch
        {
            "Top left" => new Rect(margin, margin, width, height),
            "Bottom right" => new Rect(1920 - width - margin, 1080 - height - margin, width, height),
            "Bottom left" => new Rect(margin, 1080 - height - margin, width, height),
            "Center" => new Rect((1920 - width) / 2, (1080 - height) / 2, width, height),
            _ => new Rect(1920 - width - margin, margin, width, height)
        };
    }

    private static void DrawFit(Mat destination, Mat? source, Rect area)
    {
        if (source is null || source.Empty()) return;
        var scale = Math.Min((double)area.Width / source.Width, (double)area.Height / source.Height);
        var width = Math.Max(1, (int)(source.Width * scale));
        var height = Math.Max(1, (int)(source.Height * scale));
        using var resized = new Mat();
        Cv2.Resize(source, resized, new OpenCvSharp.Size(width, height));
        var x = area.X + (area.Width - width) / 2;
        var y = area.Y + (area.Height - height) / 2;
        using var roi = new Mat(destination, new Rect(x, y, width, height));
        resized.CopyTo(roi);
    }

    private void SaveSettings()
    {
        _settings.Camera1Index = (Camera1Combo.SelectedItem as CameraDevice)?.Index;
        _settings.Camera2Index = (Camera2Combo.SelectedItem as CameraDevice)?.Index;
        _settings.Layout = SelectedLayout();
        _settings.PipPosition = SelectedPipPosition();
        _settings.Save();
    }

    private void Camera1_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) OpenSelectedCameras(); }
    private void Camera2_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) OpenSelectedCameras(); }
    private void Layout_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) SaveSettings(); }
    private void PipPosition_Changed(object sender, SelectionChangedEventArgs e) { if (!_loading) SaveSettings(); }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshCamerasAsync();
    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e) { _timer.Stop(); _cameras.Dispose(); _framePublisher.Dispose(); }
}
