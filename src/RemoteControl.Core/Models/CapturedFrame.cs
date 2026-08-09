namespace RemoteControl.Core.Models;

/// <summary>
/// Represents a captured screen frame containing raw pixel data (BGRA32 format).
/// </summary>
public sealed class CapturedFrame
{
    public int Width { get; }
    public int Height { get; }
    public int Stride { get; }
    public byte[] PixelData { get; }
    public DateTime Timestamp { get; }

    public CapturedFrame(int width, int height, int stride, byte[] pixelData, DateTime timestamp)
    {
        Width = width;
        Height = height;
        Stride = stride;
        PixelData = pixelData;
        Timestamp = timestamp;
    }
}
