namespace RemoteControl.Core.Models;

/// <summary>
/// Container for WebRTC signaling message DTOs exchanged via SignalR.
/// </summary>
public record SdpOfferMessage(string SenderDeviceId, string TargetDeviceId, string Sdp);

public record SdpAnswerMessage(string SenderDeviceId, string TargetDeviceId, string Sdp);

public record IceCandidateMessage(string SenderDeviceId, string TargetDeviceId, string Candidate);
