using RemoteControl.Core.Enums;

namespace RemoteControl.Core.Models;

/// <summary>
/// Model for keyboard input events sent across WebRTC DataChannel.
/// </summary>
public record KeyboardEvent(
    KeyActionType Action,
    int KeyCode,
    bool IsExtendedKey = false
);
