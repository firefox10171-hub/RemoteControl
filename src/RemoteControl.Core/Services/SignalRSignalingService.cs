using Microsoft.AspNetCore.SignalR.Client;
using RemoteControl.Core.Interfaces;

namespace RemoteControl.Core.Services;

/// <summary>
/// SignalR client implementation of ISignalingService for WebRTC connection negotiation.
/// </summary>
public sealed class SignalRSignalingService : ISignalingService
{
    private HubConnection? _hubConnection;
    private string? _localDeviceId;

    public event EventHandler<(string SenderDeviceId, string SdpOffer)>? OfferReceived;
    public event EventHandler<(string SenderDeviceId, string SdpAnswer)>? AnswerReceived;
    public event EventHandler<(string SenderDeviceId, string Candidate)>? IceCandidateReceived;

    public bool IsConnected => _hubConnection?.State == HubConnectionState.Connected;

    public async Task ConnectAsync(string serverUrl, string deviceId, CancellationToken cancellationToken = default)
    {
        if (_hubConnection != null)
        {
            await DisconnectAsync();
        }

        _localDeviceId = deviceId;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(serverUrl)
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On<string, string>("ReceiveOffer", (senderId, sdpOffer) =>
        {
            OfferReceived?.Invoke(this, (senderId, sdpOffer));
        });

        _hubConnection.On<string, string>("ReceiveAnswer", (senderId, sdpAnswer) =>
        {
            AnswerReceived?.Invoke(this, (senderId, sdpAnswer));
        });

        _hubConnection.On<string, string>("ReceiveIceCandidate", (senderId, candidate) =>
        {
            IceCandidateReceived?.Invoke(this, (senderId, candidate));
        });

        await _hubConnection.StartAsync(cancellationToken);
        await _hubConnection.InvokeAsync("RegisterDevice", deviceId, cancellationToken);
    }

    public async Task SendOfferAsync(string targetDeviceId, string sdpOffer)
    {
        if (_hubConnection == null || !IsConnected)
            throw new InvalidOperationException("Señalización no conectada.");

        await _hubConnection.InvokeAsync("SendOffer", targetDeviceId, sdpOffer);
    }

    public async Task SendAnswerAsync(string targetDeviceId, string sdpAnswer)
    {
        if (_hubConnection == null || !IsConnected)
            throw new InvalidOperationException("Señalización no conectada.");

        await _hubConnection.InvokeAsync("SendAnswer", targetDeviceId, sdpAnswer);
    }

    public async Task SendIceCandidateAsync(string targetDeviceId, string candidate)
    {
        if (_hubConnection == null || !IsConnected)
            throw new InvalidOperationException("Señalización no conectada.");

        await _hubConnection.InvokeAsync("SendIceCandidate", targetDeviceId, candidate);
    }

    public async Task DisconnectAsync()
    {
        if (_hubConnection != null)
        {
            await _hubConnection.StopAsync();
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
    }

    public void Dispose()
    {
        _ = DisconnectAsync();
    }
}
