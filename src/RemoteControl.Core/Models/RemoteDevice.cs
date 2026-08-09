namespace RemoteControl.Core.Models;

/// <summary>
/// Model representing a remote device in the RemoteControl network.
/// </summary>
public record RemoteDevice(
    string DeviceId,
    string Name,
    string? IpAddress = null,
    DateTime? LastSeen = null
);
