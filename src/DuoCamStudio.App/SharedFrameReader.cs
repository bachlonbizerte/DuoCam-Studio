using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace DuoCamStudio.App;

/// <summary>
/// Reads the newest composed DuoCam BGR24 frame from the shared-memory channel
/// and converts it to the top-down BGRA32 layout expected by Media Foundation.
/// The reader deliberately skips old frames instead of queueing them.
/// </summary>
public sealed unsafe class SharedFrameReader : IDisposable
{
    public const string MappingName = @"Local\\DuoCamStudio.VideoFrame.v1";
    private const int HeaderSize = 64;
    private const int ExpectedWidth = 1920;
    private const int ExpectedHeight = 1080;
    private const int SourceStride = ExpectedWidth * 3;
    private const int SourceFrameBytes = SourceStride * ExpectedHeight;
    private const int DestinationStride = ExpectedWidth * 4;
    private const long MappingBytes = HeaderSize + (long)SourceFrameBytes * 2;
    private readonly MemoryMappedFile _mapping;
    private readonly MemoryMappedViewAccessor _view;
    private bool _disposed;

    public SharedFrameReader()
    {
        _mapping = MemoryMappedFile.OpenExisting(MappingName, MemoryMappedFileRights.Read);
        _view = _mapping.CreateViewAccessor(0, MappingBytes, MemoryMappedFileAccess.Read);
        if (_view.ReadInt32(8) != ExpectedWidth ||
            _view.ReadInt32(12) != ExpectedHeight ||
            _view.ReadInt32(16) != SourceStride ||
            _view.ReadInt32(20) != 3 ||
            _view.ReadInt32(24) != 1)
            throw new InvalidDataException("The DuoCam shared-frame format is not BGR24 1920x1080.");
    }

    public bool TryCopyLatestFrame(nint destination, int destinationStride)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (destination == 0) throw new ArgumentNullException(nameof(destination));
        if (destinationStride < DestinationStride) throw new ArgumentOutOfRangeException(nameof(destinationStride));

        byte* basePointer = null;
        _view.SafeMemoryMappedViewHandle.AcquirePointer(ref basePointer);
        try
        {
            byte* view = basePointer + _view.PointerOffset;
            for (var attempt = 0; attempt < 3; attempt++)
            {
                var before = Volatile.Read(ref *(long*)view);
                if (before <= 0) return false;

                var slotOffset = HeaderSize + (before & 1) * (long)SourceFrameBytes;
                var source = view + slotOffset;
                var target = (byte*)destination;
                for (var y = 0; y < ExpectedHeight; y++)
                {
                    var srcRow = source + y * SourceStride;
                    var dstRow = target + y * destinationStride;
                    for (var x = 0; x < ExpectedWidth; x++)
                    {
                        var si = x * 3;
                        var di = x * 4;
                        dstRow[di] = srcRow[si];
                        dstRow[di + 1] = srcRow[si + 1];
                        dstRow[di + 2] = srcRow[si + 2];
                        dstRow[di + 3] = 255;
                    }
                }

                Thread.MemoryBarrier();
                var after = Volatile.Read(ref *(long*)view);
                if (before == after) return true;
            }
            return false;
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
