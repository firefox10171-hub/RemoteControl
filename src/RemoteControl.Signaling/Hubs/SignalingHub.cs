using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;

namespace RemoteControl.Signaling.Hubs;

/// <summary>
/// WebRTC Signaling Hub for exchanging SDP offers, answers, and ICE candidates between peers.
/// Note: No video or input stream data passes through this hub.
/// </summary>
public class SignalingHub : Hub
{
    private static readonly ConcurrentDictionary<string, string> DeviceToConnection = new();
    private static readonly ConcurrentDictionary<string, string> ConnectionToDevice = new();

    public async Task RegisterDevice(string deviceId)
    {
        DeviceToConnection[deviceId] = Context.ConnectionId;
        ConnectionToDevice[Context.ConnectionId] = deviceId;
        await Clients.Caller.SendAsync("Registered", deviceId);
    }

    public async Task SendOffer(string targetDeviceId, string sdpOffer)
    {
        string senderDeviceId = ConnectionToDevice.TryGetValue(Context.ConnectionId, out var devId) ? devId : Context.ConnectionId;
        if (DeviceToConnection.TryGetValue(targetDeviceId, out var targetConnectionId))
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveOffer", senderDeviceId, sdpOffer);
        }
        else
        {
            await Clients.Caller.SendAsync("PeerNotFound", targetDeviceId);
        }
    }

    public async Task SendAnswer(string targetDeviceId, string sdpAnswer)
    {
        string senderDeviceId = ConnectionToDevice.TryGetValue(Context.ConnectionId, out var devId) ? devId : Context.ConnectionId;
        if (DeviceToConnection.TryGetValue(targetDeviceId, out var targetConnectionId))
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveAnswer", senderDeviceId, sdpAnswer);
        }
    }

    public async Task SendIceCandidate(string targetDeviceId, string candidate)
    {
        string senderDeviceId = ConnectionToDevice.TryGetValue(Context.ConnectionId, out var devId) ? devId : Context.ConnectionId;
        if (DeviceToConnection.TryGetValue(targetDeviceId, out var targetConnectionId))
        {
            await Clients.Client(targetConnectionId).SendAsync("ReceiveIceCandidate", senderDeviceId, candidate);
        }
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (ConnectionToDevice.TryRemove(Context.ConnectionId, out var deviceId))
        {
            DeviceToConnection.TryRemove(deviceId, out _);
        }
        return base.OnDisconnectedAsync(exception);
    }
}
