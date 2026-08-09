namespace RemoteControl.Core.Interfaces;

/// <summary>
/// Abstraction for communicating with the WebRTC signaling server.
/// </summary>
public interface ISignalingService : IDisposable
{
    /// <summary>
    /// Raised when an SDP offer is received (SenderDeviceId, SdpOffer).
    /// </summary>
    event EventHandler<(string SenderDeviceId, string SdpOffer)>? OfferReceived;

    /// <summary>
    /// Raised when an SDP answer is received (SenderDeviceId, SdpAnswer).
    /// </summary>
    event EventHandler<(string SenderDeviceId, string SdpAnswer)>? AnswerReceived;

    /// <summary>
    /// Raised when an ICE candidate is received (SenderDeviceId, Candidate).
    /// </summary>
    event EventHandler<(string SenderDeviceId, string Candidate)>? IceCandidateReceived;

    /// <summary>
    /// Connects to the signaling server with a local device ID.
    /// </summary>
    Task ConnectAsync(string serverUrl, string deviceId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends an SDP offer to a target device.
    /// </summary>
    Task SendOfferAsync(string targetDeviceId, string sdpOffer);

    /// <summary>
    /// Sends an SDP answer to a target device.
    /// </summary>
    Task SendAnswerAsync(string targetDeviceId, string sdpAnswer);

    /// <summary>
    /// Sends an ICE candidate to a target device.
    /// </summary>
    Task SendIceCandidateAsync(string targetDeviceId, string candidate);

    /// <summary>
    /// Disconnects from the signaling server.
    /// </summary>
    Task DisconnectAsync();
}
