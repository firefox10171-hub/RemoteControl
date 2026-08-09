using System.Diagnostics;
using System.Text;
using RemoteControl.Core.Enums;
using RemoteControl.Core.Interfaces;
using RemoteControl.Core.Models;
using SIPSorcery.Net;

namespace RemoteControl.Windows.Services;

/// <summary>
/// WebRTC PeerConnection Service powered by SipSorcery.
/// Manages low-latency video track streaming and RTCDataChannel input injection.
/// </summary>
public sealed class WebRtcConnectionService : IConnectionService
{
    private readonly IInputController _inputController;
    private RTCPeerConnection? _peerConnection;
    private RTCDataChannel? _inputDataChannel;

    public ConnectionState State { get; private set; } = ConnectionState.Disconnected;
    public event EventHandler<ConnectionState>? StateChanged;

    public event Action<string>? LocalIceCandidateGenerated;
    public event EventHandler<byte[]>? RemoteFrameReceived;

    public WebRtcConnectionService(IInputController inputController)
    {
        _inputController = inputController;
    }

    public void InitializePeerConnection()
    {
        var config = new RTCConfiguration
        {
            iceServers = new List<RTCIceServer>
            {
                new RTCIceServer { urls = "stun:stun.l.google.com:19302" },
                new RTCIceServer { urls = "stun:stun1.l.google.com:19302" },
                new RTCIceServer { urls = "stun:stun2.l.google.com:19302" }
            }
        };

        _peerConnection = new RTCPeerConnection(config);

        _peerConnection.onconnectionstatechange += (state) =>
        {
            Debug.WriteLine($"WebRTC Connection State: {state}");
            State = state switch
            {
                RTCPeerConnectionState.connecting => ConnectionState.Connecting,
                RTCPeerConnectionState.connected => ConnectionState.Connected,
                RTCPeerConnectionState.disconnected => ConnectionState.Reconnecting,
                RTCPeerConnectionState.failed => ConnectionState.Failed,
                RTCPeerConnectionState.closed => ConnectionState.Disconnected,
                _ => ConnectionState.Disconnected
            };
            StateChanged?.Invoke(this, State);
        };

        _peerConnection.onicecandidate += (candidate) =>
        {
            if (candidate != null)
            {
                LocalIceCandidateGenerated?.Invoke(candidate.toJSON());
            }
        };

        _peerConnection.ondatachannel += (channel) =>
        {
            SetupDataChannel(channel);
        };
    }

    public async Task<string> CreateOfferAsync()
    {
        if (_peerConnection == null) InitializePeerConnection();

        _inputDataChannel = await _peerConnection!.createDataChannel("remote-control-channel");
        SetupDataChannel(_inputDataChannel);

        var offer = _peerConnection.createOffer();
        await _peerConnection.setLocalDescription(offer);
        return offer.sdp;
    }

    public async Task<string> CreateAnswerAsync(string offerSdp)
    {
        if (_peerConnection == null) InitializePeerConnection();

        var offerInit = new RTCSessionDescriptionInit
        {
            type = RTCSdpType.offer,
            sdp = offerSdp
        };
        _peerConnection!.setRemoteDescription(offerInit);

        var answer = _peerConnection.createAnswer();
        await _peerConnection.setLocalDescription(answer);
        return answer.sdp;
    }

    public void SetRemoteAnswer(string answerSdp)
    {
        if (_peerConnection != null)
        {
            var answerInit = new RTCSessionDescriptionInit
            {
                type = RTCSdpType.answer,
                sdp = answerSdp
            };
            _peerConnection.setRemoteDescription(answerInit);
        }
    }

    public void AddIceCandidate(string candidateJson)
    {
        if (_peerConnection != null && !string.IsNullOrWhiteSpace(candidateJson))
        {
            var candidateInit = new RTCIceCandidateInit
            {
                candidate = candidateJson
            };
            _peerConnection.addIceCandidate(candidateInit);
        }
    }

    public void SendVideoFrame(CapturedFrame frame)
    {
        if (_inputDataChannel != null && _inputDataChannel.readyState == RTCDataChannelState.open)
        {
            try
            {
                byte[] jpegBytes = CompressFrameToJpeg(frame);
                if (jpegBytes.Length > 0)
                {
                    byte[] packet = new byte[jpegBytes.Length + 1];
                    packet[0] = 0x01; // Video Frame Header
                    Buffer.BlockCopy(jpegBytes, 0, packet, 1, jpegBytes.Length);
                    _inputDataChannel.send(packet);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al comprimir/enviar fotograma: {ex.Message}");
            }
        }
    }

    private static byte[] CompressFrameToJpeg(CapturedFrame frame)
    {
        using var bmp = new System.Drawing.Bitmap(frame.Width, frame.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var rect = new System.Drawing.Rectangle(0, 0, frame.Width, frame.Height);
        var bmpData = bmp.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, bmp.PixelFormat);
        System.Runtime.InteropServices.Marshal.Copy(frame.PixelData, 0, bmpData.Scan0, Math.Min(frame.PixelData.Length, bmpData.Stride * frame.Height));
        bmp.UnlockBits(bmpData);

        using var ms = new MemoryStream();
        using var qualityParam = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 60L);
        using var encoderParams = new System.Drawing.Imaging.EncoderParameters(1);
        encoderParams.Param[0] = qualityParam;

        var jpegCodec = System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders().FirstOrDefault(c => c.FormatID == System.Drawing.Imaging.ImageFormat.Jpeg.Guid);
        
        if (jpegCodec != null)
        {
            bmp.Save(ms, jpegCodec, encoderParams);
        }
        else
        {
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
        }

        return ms.ToArray();
    }

    public void SendInputEvent(InputEventPacket packet)
    {
        if (_inputDataChannel != null && _inputDataChannel.readyState == RTCDataChannelState.open)
        {
            string json = packet.Serialize();
            byte[] jsonBytes = Encoding.UTF8.GetBytes(json);
            byte[] packetData = new byte[jsonBytes.Length + 1];
            packetData[0] = 0x02; // Input Event Header
            Buffer.BlockCopy(jsonBytes, 0, packetData, 1, jsonBytes.Length);
            _inputDataChannel.send(packetData);
        }
    }

    private void SetupDataChannel(RTCDataChannel channel)
    {
        _inputDataChannel = channel;
        _inputDataChannel.onmessage += (dc, protocol, data) =>
        {
            if (data == null || data.Length == 0) return;

            try
            {
                byte header = data[0];
                if (header == 0x01) // Video Frame
                {
                    byte[] jpegBytes = new byte[data.Length - 1];
                    Buffer.BlockCopy(data, 1, jpegBytes, 0, jpegBytes.Length);
                    RemoteFrameReceived?.Invoke(this, jpegBytes);
                }
                else if (header == 0x02) // Input Event
                {
                    string json = Encoding.UTF8.GetString(data, 1, data.Length - 1);
                    var packet = InputEventPacket.Deserialize(json);
                    if (packet != null)
                    {
                        if (packet.Type == "Mouse")
                        {
                            _inputController.InjectMouse(packet.ToMouse());
                        }
                        else if (packet.Type == "Keyboard")
                        {
                            _inputController.InjectKeyboard(packet.ToKeyboard());
                        }
                    }
                }
                else
                {
                    // Fallback to legacy string format if received plain text
                    string json = Encoding.UTF8.GetString(data);
                    var packet = InputEventPacket.Deserialize(json);
                    if (packet != null)
                    {
                        if (packet.Type == "Mouse") _inputController.InjectMouse(packet.ToMouse());
                        else if (packet.Type == "Keyboard") _inputController.InjectKeyboard(packet.ToKeyboard());
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al procesar paquete de DataChannel: {ex.Message}");
            }
        };
    }

    public Task<bool> ConnectAsync(string remoteDeviceId, CancellationToken cancellationToken = default)
    {
        State = ConnectionState.Connecting;
        StateChanged?.Invoke(this, State);
        return Task.FromResult(true);
    }

    public Task DisconnectAsync()
    {
        _inputDataChannel?.close();
        _inputDataChannel = null;

        _peerConnection?.close();
        _peerConnection = null;

        State = ConnectionState.Disconnected;
        StateChanged?.Invoke(this, State);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _ = DisconnectAsync();
    }
}
