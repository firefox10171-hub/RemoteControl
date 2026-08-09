using RemoteControl.Core.Enums;
using RemoteControl.Core.Models;

namespace RemoteControl.Core.Interfaces;

/// <summary>
/// Abstraction for managing peer-to-peer WebRTC connections.
/// </summary>
public interface IConnectionService : IDisposable
{
    /// <summary>
    /// Current connection state.
    /// </summary>
    ConnectionState State { get; }

    /// <summary>
    /// Raised when the connection state changes.
    /// </summary>
    event EventHandler<ConnectionState>? StateChanged;

    /// <summary>
    /// Connects to a target remote device by ID.
    /// </summary>
    Task<bool> ConnectAsync(string remoteDeviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Disconnects the active session.
    /// </summary>
    Task DisconnectAsync();
}
