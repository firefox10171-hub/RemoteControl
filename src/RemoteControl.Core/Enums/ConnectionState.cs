namespace RemoteControl.Core.Enums;

/// <summary>
/// Represents the overall WebRTC / Remote Desktop connection state.
/// </summary>
public enum ConnectionState
{
    Disconnected,
    Connecting,
    Signaling,
    Connected,
    Reconnecting,
    Failed
}
