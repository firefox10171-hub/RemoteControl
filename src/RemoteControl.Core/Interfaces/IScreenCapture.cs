using RemoteControl.Core.Models;

namespace RemoteControl.Core.Interfaces;

/// <summary>
/// Abstraction for desktop screen capture services.
/// Emits captured frames via the FrameArrived event.
/// </summary>
public interface IScreenCapture : IDisposable
{
    /// <summary>
    /// Raised whenever a new screen frame has been captured.
    /// </summary>
    event EventHandler<CapturedFrame>? FrameArrived;

    /// <summary>
    /// Indicates whether screen capture is currently running.
    /// </summary>
    bool IsCapturing { get; }

    /// <summary>
    /// Current capture target width in pixels.
    /// </summary>
    int Width { get; }

    /// <summary>
    /// Current capture target height in pixels.
    /// </summary>
    int Height { get; }

    /// <summary>
    /// Starts capturing the screen at the requested framerate.
    /// </summary>
    void StartCapture();

    /// <summary>
    /// Stops capturing screen frames.
    /// </summary>
    void StopCapture();
}
