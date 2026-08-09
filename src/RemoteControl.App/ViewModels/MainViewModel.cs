using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemoteControl.Core.Enums;
using RemoteControl.Core.Interfaces;
using RemoteControl.Core.Models;
using RemoteControl.Windows.Services;

namespace RemoteControl.App.ViewModels;

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IScreenCapture _screenCapture;
    private readonly ISignalingService _signalingService;
    private readonly WebRtcConnectionService _webrtcService;
    private readonly Stopwatch _fpsStopwatch = new();
    private int _frameCount;
    private int _isRendering;

    [ObservableProperty]
    private ImageSource? _currentFrameImage;

    [ObservableProperty]
    private string _statusMessage = "Listo";

    [ObservableProperty]
    private ConnectionState _connectionState = ConnectionState.Disconnected;

    [ObservableProperty]
    private double _fps;

    [ObservableProperty]
    private double _latencyMs;

    [ObservableProperty]
    private bool _isCapturing;

    [ObservableProperty]
    private string _localDeviceId;

    [ObservableProperty]
    private string _targetDeviceId = string.Empty;

    [ObservableProperty]
    private string _serverUrl = "http://localhost:5000/signalingHub";

    [ObservableProperty]
    private bool _isSignalingConnected;

    private WriteableBitmap? _writeableBitmap;

    public MainViewModel(
        IScreenCapture screenCapture, 
        ISignalingService signalingService,
        WebRtcConnectionService webrtcService)
    {
        _screenCapture = screenCapture;
        _signalingService = signalingService;
        _webrtcService = webrtcService;

        _screenCapture.FrameArrived += OnFrameArrived;
        
        _signalingService.OfferReceived += OnOfferReceived;
        _signalingService.AnswerReceived += OnAnswerReceived;
        _signalingService.IceCandidateReceived += OnIceCandidateReceived;

        _webrtcService.StateChanged += OnWebRtcStateChanged;
        _webrtcService.LocalIceCandidateGenerated += OnLocalIceCandidateGenerated;
        _webrtcService.RemoteFrameReceived += OnRemoteFrameReceived;

        // Unique local device ID (e.g. RC-784912)
        _localDeviceId = $"RC-{Random.Shared.Next(100000, 999999)}";
    }

    [RelayCommand]
    private async Task ToggleSignalingConnectionAsync()
    {
        if (IsSignalingConnected)
        {
            await _signalingService.DisconnectAsync();
            await _webrtcService.DisconnectAsync();
            IsSignalingConnected = false;
            StatusMessage = "Desconectado del servidor de señalización";
            ConnectionState = ConnectionState.Disconnected;
        }
        else
        {
            try
            {
                StatusMessage = "Conectando al servidor de señalización...";
                ConnectionState = ConnectionState.Connecting;

                await _signalingService.ConnectAsync(ServerUrl, LocalDeviceId);
                
                IsSignalingConnected = true;
                StatusMessage = $"Registrado en servidor con ID: {LocalDeviceId}";
                ConnectionState = ConnectionState.Signaling;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error de señalización: {ex.Message}";
                ConnectionState = ConnectionState.Failed;
            }
        }
    }

    [RelayCommand]
    private async Task RequestPeerConnectionAsync()
    {
        if (string.IsNullOrWhiteSpace(TargetDeviceId))
        {
            StatusMessage = "Por favor ingrese el ID de la PC remota";
            return;
        }

        if (!IsSignalingConnected)
        {
            try
            {
                StatusMessage = "Conectando al servidor de señalización...";
                ConnectionState = ConnectionState.Connecting;

                await _signalingService.ConnectAsync(ServerUrl, LocalDeviceId);

                IsSignalingConnected = true;
                StatusMessage = $"Registrado en servidor con ID: {LocalDeviceId}";
                ConnectionState = ConnectionState.Signaling;
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al conectar a señalización: {ex.Message}";
                ConnectionState = ConnectionState.Failed;
                return;
            }
        }

        try
        {
            StatusMessage = $"Iniciando conexión WebRTC a {TargetDeviceId}...";
            ConnectionState = ConnectionState.Connecting;

            // Generate real WebRTC SDP Offer
            string sdpOffer = await _webrtcService.CreateOfferAsync();
            await _signalingService.SendOfferAsync(TargetDeviceId, sdpOffer);

            StatusMessage = $"Oferta WebRTC enviada a {TargetDeviceId}. Esperando respuesta SDP...";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error WebRTC: {ex.Message}";
            ConnectionState = ConnectionState.Failed;
        }
    }

    [RelayCommand]
    private void ToggleCapture()
    {
        if (IsCapturing)
        {
            _screenCapture.StopCapture();
            IsCapturing = false;
            StatusMessage = "Captura Detenida";
            _fpsStopwatch.Stop();
            Fps = 0;
            CurrentFrameImage = null;
            _writeableBitmap = null;
        }
        else
        {
            _frameCount = 0;
            _fpsStopwatch.Restart();
            _screenCapture.StartCapture();
            IsCapturing = true;
            StatusMessage = "Capturando Pantalla Local (WGC)";
        }
    }

    public void SendMouseInput(MouseActionType action, double x, double y, int wheelDelta = 0)
    {
        var mouseEvent = new MouseEvent(action, x, y, wheelDelta, true);
        var packet = InputEventPacket.FromMouse(mouseEvent);
        _webrtcService.SendInputEvent(packet);
    }

    public void SendKeyboardInput(KeyActionType action, int keyCode)
    {
        var keyEvent = new KeyboardEvent(action, keyCode, false);
        var packet = InputEventPacket.FromKeyboard(keyEvent);
        _webrtcService.SendInputEvent(packet);
    }

    private void OnOfferReceived(object? sender, (string SenderDeviceId, string SdpOffer) args)
    {
        Application.Current?.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                TargetDeviceId = args.SenderDeviceId;
                StatusMessage = $"Oferta WebRTC recibida de {args.SenderDeviceId}. Generando SDP Answer...";
                ConnectionState = ConnectionState.Signaling;

                // Auto-start screen capture if host is accepting remote desktop connection
                if (!IsCapturing)
                {
                    ToggleCapture();
                }

                string sdpAnswer = await _webrtcService.CreateAnswerAsync(args.SdpOffer);
                if (!string.IsNullOrEmpty(TargetDeviceId) && IsSignalingConnected)
                {
                    await _signalingService.SendAnswerAsync(TargetDeviceId, sdpAnswer);
                    StatusMessage = "Respuesta SDP enviada. Conectando P2P...";
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al procesar oferta: {ex.Message}";
            }
        });
    }

    private void OnAnswerReceived(object? sender, (string SenderDeviceId, string SdpAnswer) args)
    {
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                StatusMessage = $"Respuesta SDP recibida de {args.SenderDeviceId}. Estableciendo canal WebRTC...";
                _webrtcService.SetRemoteAnswer(args.SdpAnswer);
            }
            catch (Exception ex)
            {
                StatusMessage = $"Error al establecer respuesta: {ex.Message}";
            }
        });
    }

    private void OnIceCandidateReceived(object? sender, (string SenderDeviceId, string Candidate) args)
    {
        _webrtcService.AddIceCandidate(args.Candidate);
    }

    private void OnLocalIceCandidateGenerated(string candidateJson)
    {
        if (!string.IsNullOrEmpty(TargetDeviceId) && IsSignalingConnected)
        {
            _ = _signalingService.SendIceCandidateAsync(TargetDeviceId, candidateJson);
        }
    }

    private void OnRemoteFrameReceived(object? sender, byte[] jpegBytes)
    {
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                using var ms = new System.IO.MemoryStream(jpegBytes);
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.EndInit();
                bitmap.Freeze();

                CurrentFrameImage = bitmap;
                UpdateFps();
            }
            catch
            {
                // Ignore transient frame decoding glitches
            }
        }, System.Windows.Threading.DispatcherPriority.Render);
    }

    private void OnWebRtcStateChanged(object? sender, ConnectionState state)
    {
        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            ConnectionState = state;
            StatusMessage = state switch
            {
                ConnectionState.Connected => "¡Conexión WebRTC P2P Establecida! Vídeo & Control Activos",
                ConnectionState.Connecting => "Estableciendo conexión WebRTC P2P...",
                ConnectionState.Failed => "Fallo de conexión WebRTC P2P",
                ConnectionState.Disconnected => "Conexión WebRTC finalizada",
                _ => StatusMessage
            };
        });
    }

    private void OnFrameArrived(object? sender, CapturedFrame frame)
    {
        if (_webrtcService.State == ConnectionState.Connected)
        {
            _webrtcService.SendVideoFrame(frame);
        }

        if (Interlocked.CompareExchange(ref _isRendering, 1, 0) != 0)
        {
            return;
        }

        Application.Current?.Dispatcher.InvokeAsync(() =>
        {
            try
            {
                if (IsCapturing)
                {
                    RenderFrame(frame);
                    UpdateFps();
                }
            }
            finally
            {
                Interlocked.Exchange(ref _isRendering, 0);
            }
        }, System.Windows.Threading.DispatcherPriority.Render);
    }

    private void RenderFrame(CapturedFrame frame)
    {
        if (_writeableBitmap == null || 
            _writeableBitmap.PixelWidth != frame.Width || 
            _writeableBitmap.PixelHeight != frame.Height)
        {
            _writeableBitmap = new WriteableBitmap(
                frame.Width,
                frame.Height,
                96,
                96,
                PixelFormats.Bgra32,
                null);

            CurrentFrameImage = _writeableBitmap;
        }

        _writeableBitmap.Lock();
        try
        {
            System.Runtime.InteropServices.Marshal.Copy(
                frame.PixelData,
                0,
                _writeableBitmap.BackBuffer,
                Math.Min(frame.PixelData.Length, _writeableBitmap.BackBufferStride * frame.Height));

            _writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, frame.Width, frame.Height));
        }
        finally
        {
            _writeableBitmap.Unlock();
        }
    }

    private void UpdateFps()
    {
        _frameCount++;
        if (_fpsStopwatch.ElapsedMilliseconds >= 1000)
        {
            Fps = Math.Round(_frameCount * 1000.0 / _fpsStopwatch.ElapsedMilliseconds, 1);
            _frameCount = 0;
            _fpsStopwatch.Restart();
        }
    }

    public void Dispose()
    {
        _screenCapture.FrameArrived -= OnFrameArrived;
        _screenCapture.StopCapture();
        _signalingService.OfferReceived -= OnOfferReceived;
        _signalingService.AnswerReceived -= OnAnswerReceived;
        _signalingService.IceCandidateReceived -= OnIceCandidateReceived;
        _webrtcService.RemoteFrameReceived -= OnRemoteFrameReceived;
        _signalingService.Dispose();
        _webrtcService.Dispose();
    }
}
