using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using OpenCvSharp;

namespace DuoCamStudio.App;

/// <summary>
/// Publishes the newest composed BGR24 frame to a named shared-memory channel.
/// A two-slot buffer avoids a FIFO: consumers always select the newest published
/// frame and may skip frames rather than accumulating latency.
/// </summary>
public sealed class SharedFramePublisher : IDisposable
{
    public const string MappingName = @"Local\DuoCamStudio.VideoFrame.v1";
    public const int HeaderSize = 64;
    public const int Width = 1920;
    public const int Height = 1080;
    public const int BytesPerPixel = 3;
    public const int Stride = Width * BytesPerPixel;
    public const int FrameBytes = Stride * Height;
    private const long MappingBytes = HeaderSize + (long)FrameBytes * 2;

    private readonly MemoryMappedFile _mapping;
    private readonly MemoryMappedViewAccessor _view;
    private long _sequence;
    private bool _disposed;

    public SharedFramePublisher()
    {
        _mapping = MemoryMappedFile.CreateOrOpen(MappingName, MappingBytes, MemoryMappedFileAccess.ReadWrite);
        _view = _mapping.CreateViewAccessor(0, MappingBytes, MemoryMappedFileAccess.ReadWrite);
        _view.Write(8, Width);
        _view.Write(12, Height);
        _view.Write(16, Stride);
        _view.Write(20, BytesPerPixel);
        _view.Write(24, 1); // 1 = BGR24
    }

    public unsafe void Publish(Mat frame)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (frame.Empty() || frame.Width != Width || frame.Height != Height || frame.Type() != MatType.CV_8UC3)
            return;

        var nextSequence = _sequence + 1;
        var slot = (int)(nextSequence & 1);
        var slotOffset = HeaderSize + (long)slot * FrameBytes;

        byte* basePointer = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref basePointer);
        try
        {
            var destination = basePointer + _view.PointerOffset + slotOffset;
            Buffer.MemoryCopy((void*)frame.Data, destination, FrameBytes, FrameBytes);
            Thread.MemoryBarrier();
            _view.Write(0, nextSequence);
            _sequence = nextSequence;
        }
        finally
        {
            _view.SafeMemoryMappedViewHandle.ReleasePointer();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _view.Dispose();
        _mapping.Dispose();
    }
}
