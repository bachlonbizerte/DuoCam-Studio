using OpenCvSharp;

namespace DuoCamStudio.App;

public sealed class CameraService : IDisposable
{
    private readonly Dictionary<int, VideoCapture> _captures = new();
    private readonly object _gate = new();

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
            frame = new Mat();
            if (!_captures.TryGetValue(slot, out var capture) || !capture.IsOpened()) return false;
            if (capture.Read(frame) && !frame.Empty()) return true;
            frame.Dispose();
            frame = new Mat();
            return false;
        }
    }

    public void Close(int slot) { lock (_gate) CloseLocked(slot); }
    private void CloseLocked(int slot)
    {
        if (_captures.Remove(slot, out var capture)) capture.Dispose();
    }

    public void Dispose()
    {
        lock (_gate)
        {
            foreach (var capture in _captures.Values) capture.Dispose();
            _captures.Clear();
        }
    }
}
