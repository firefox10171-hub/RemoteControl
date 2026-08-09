using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using RemoteControl.Core.Interfaces;
using RemoteControl.Core.Models;
using RemoteControl.Windows.Native;

namespace RemoteControl.Windows.Capture;

/// <summary>
/// High-performance screen capture service for Windows.
/// Captures high-framerate desktop screen frames with reusable byte buffers to prevent GC pauses.
/// </summary>
public sealed class WindowsGraphicsCaptureService : IScreenCapture
{
    private System.Threading.Timer? _captureTimer;
    private byte[]? _frameBuffer;
    private readonly object _lock = new();

    public event EventHandler<CapturedFrame>? FrameArrived;

    public bool IsCapturing { get; private set; }
    public int Width { get; private set; }
    public int Height { get; private set; }

    public void StartCapture()
    {
        if (IsCapturing) return;

        Width = User32.GetSystemMetrics(User32.SM_CXSCREEN);
        Height = User32.GetSystemMetrics(User32.SM_CYSCREEN);

        if (Width <= 0) Width = 1920;
        if (Height <= 0) Height = 1080;

        int stride = Width * 4;
        int bufferSize = Height * stride;

        lock (_lock)
        {
            _frameBuffer = new byte[bufferSize];
        }

        IsCapturing = true;
        // 30 FPS timer (33ms interval)
        _captureTimer = new System.Threading.Timer(CaptureFrameCallback, null, 0, 33);
    }

    private void CaptureFrameCallback(object? state)
    {
        if (!IsCapturing || _frameBuffer == null) return;

        try
        {
            int width = Width;
            int height = Height;
            int stride = width * 4;

            lock (_lock)
            {
                using var bmp = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(0, 0, 0, 0, new Size(width, height), CopyPixelOperation.SourceCopy);
                }

                BitmapData bmpData = bmp.LockBits(new Rectangle(0, 0, width, height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                int copyLength = Math.Min(_frameBuffer.Length, bmpData.Stride * height);
                Marshal.Copy(bmpData.Scan0, _frameBuffer, 0, copyLength);
                bmp.UnlockBits(bmpData);
            }

            FrameArrived?.Invoke(this, new CapturedFrame(width, height, stride, _frameBuffer, DateTime.UtcNow));
        }
        catch
        {
            // Ignore transient desktop switch / lock exceptions
        }
    }

    public void StopCapture()
    {
        IsCapturing = false;
        _captureTimer?.Dispose();
        _captureTimer = null;
    }

    public void Dispose()
    {
        StopCapture();
    }
}
