using OpenCvSharp;

namespace DuoCamStudio.App;

public sealed class CameraService : IDisposable
{
    private readonly Dictionary<int, VideoCapture> _captures = new();
    private readonly Dictionary<int, int> _demoModes = new();
    private readonly object _gate = new();
    private long _demoFrame;

    public IReadOnlyList<CameraDevice> Discover(int maxIndex = 10)
    {
        var devices = new List<CameraDevice>();
        for (var index = 0; index < maxIndex; index++)
        {
            using var probe = new VideoCapture(index, VideoCaptureAPIs.DSHOW);
            if (probe.IsOpened()) devices.Add(new CameraDevice(index, $"Camera {index}"));
        }
        return devices;
    }

    public bool OpenDemo(int slot, int demoIndex)
    {
        if (demoIndex != -1 && demoIndex != -2) return false;
        lock (_gate)
        {
            CloseLocked(slot);
            _demoModes[slot] = demoIndex;
            return true;
        }
    }

    public bool Open(int slot, int deviceIndex)
    {
        lock (_gate)
        {
            CloseLocked(slot);
            var capture = new VideoCapture(deviceIndex, VideoCaptureAPIs.DSHOW);
            if (!capture.IsOpened()) { capture.Dispose(); return false; }
            capture.Set(VideoCaptureProperties.FrameWidth, 1920);
            capture.Set(VideoCaptureProperties.FrameHeight, 1080);
            capture.Set(VideoCaptureProperties.Fps, 60);
            _captures[slot] = capture;
            return true;
        }
    }

    public bool TryRead(int slot, out Mat frame)
    {
        lock (_gate)
        {
            if (_demoModes.TryGetValue(slot, out var mode))
            {
                frame = CreateDemoFrame(mode, ++_demoFrame);
                return true;
            }

            frame = new Mat();
            if (!_captures.TryGetValue(slot, out var capture) || !capture.IsOpened()) return false;
            if (capture.Read(frame) && !frame.Empty()) return true;
            frame.Dispose();
            frame = new Mat();
            return false;
        }
    }

    private static Mat CreateDemoFrame(int mode, long frameNumber)
    {
        const int width = 1280;
        const int height = 720;
        var frame = new Mat(new OpenCvSharp.Size(width, height), MatType.CV_8UC3, new Scalar(18, 24, 38));

        if (mode == -1)
        {
            Scalar[] bars =
            {
                new(255, 255, 255), new(0, 255, 255), new(255, 255, 0),
                new(0, 255, 0), new(255, 0, 255), new(0, 0, 255), new(0, 0, 0)
            };
            var barWidth = width / bars.Length;
            for (var i = 0; i < bars.Length; i++)
                Cv2.Rectangle(frame, new Rect(i * barWidth, 0, barWidth + 1, 470), bars[i], -1);

            Cv2.Rectangle(frame, new Rect(0, 470, width, 250), new Scalar(20, 24, 35), -1);
            Cv2.PutText(frame, "DUOCAM STUDIO - DEMO SOURCE 1", new Point(55, 555),
                HersheyFonts.HersheySimplex, 1.15, Scalar.White, 2);
            Cv2.PutText(frame, "COLOR BARS / STATIC TEST PATTERN", new Point(55, 610),
                HersheyFonts.HersheySimplex, 0.8, new Scalar(150, 210, 255), 2);
        }
        else
        {
            for (var x = 0; x < width; x += 80)
                Cv2.Line(frame, new Point(x, 0), new Point(x, height), new Scalar(48, 62, 82), 1);
            for (var y = 0; y < height; y += 80)
                Cv2.Line(frame, new Point(0, y), new Point(width, y), new Scalar(48, 62, 82), 1);

            var centerX = 100 + (int)((frameNumber * 9) % (width - 200));
            var centerY = height / 2 + (int)(Math.Sin(frameNumber / 18.0) * 180);
            Cv2.Circle(frame, new Point(centerX, centerY), 72, new Scalar(255, 145, 35), -1, LineTypes.AntiAlias);
            Cv2.Circle(frame, new Point(centerX, centerY), 82, Scalar.White, 3, LineTypes.AntiAlias);
            Cv2.Line(frame, new Point(centerX - 110, centerY), new Point(centerX + 110, centerY), Scalar.White, 2);
            Cv2.Line(frame, new Point(centerX, centerY - 110), new Point(centerX, centerY + 110), Scalar.White, 2);
            Cv2.PutText(frame, "DUOCAM STUDIO - DEMO SOURCE 2", new Point(42, 65),
                HersheyFonts.HersheySimplex, 1.0, Scalar.White, 2);
            Cv2.PutText(frame, "MOVING TARGET / MOTION TEST", new Point(42, 112),
                HersheyFonts.HersheySimplex, 0.75, new Scalar(150, 210, 255), 2);
        }

        Cv2.PutText(frame, DateTime.Now.ToString("HH:mm:ss"), new Point(width - 190, height - 28),
            HersheyFonts.HersheySimplex, 0.7, Scalar.White, 2);
        return frame;
    }

    public void Close(int slot) { lock (_gate) CloseLocked(slot); }

    private void CloseLocked(int slot)
    {
        _demoModes.Remove(slot);
        if (_captures.Remove(slot, out var capture)) capture.Dispose();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var capture in _captures.Values) capture.Dispose();
            _captures.Clear();
            _demoModes.Clear();
        }
    }
}
