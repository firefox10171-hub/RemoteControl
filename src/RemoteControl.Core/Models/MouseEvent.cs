using RemoteControl.Core.Enums;

namespace RemoteControl.Core.Models;

/// <summary>
/// Model for mouse input events sent across WebRTC DataChannel.
/// Coordinates can be absolute (pixels) or normalized (0.0 to 1.0).
/// </summary>
public record MouseEvent(
    MouseActionType Action,
    double X,
    double Y,
    int WheelDelta = 0,
    bool IsNormalized = true
);
