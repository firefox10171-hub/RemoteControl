using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX.Direct3D11;

namespace RemoteControl.Windows.Capture;

internal static class Direct3D11Helper
{
    [DllImport("d3d11.dll", EntryPoint = "D3D11CreateDevice", SetLastError = true, CharSet = CharSet.Auto, CallingConvention = CallingConvention.StdCall)]
    public static extern int D3D11CreateDevice(
        IntPtr pAdapter,
        int driverType,
        IntPtr software,
        uint flags,
        IntPtr pFeatureLevels,
        uint featureLevels,
        uint sdkVersion,
        out IntPtr ppDevice,
        out int pFeatureLevel,
        out IntPtr ppImmediateContext);

    [DllImport("dxgi.dll", EntryPoint = "CreateDirect3D11DeviceFromDXGIDevice", SetLastError = true, CharSet = CharSet.Auto, CallingConvention = CallingConvention.StdCall)]
    public static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgiDevice, out IntPtr graphicsDevice);

    public const uint D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x00000020;
    public const int D3D_DRIVER_TYPE_HARDWARE = 1;
    public const int D3D_DRIVER_TYPE_WARP = 2;
    public const uint D3D11_SDK_VERSION = 7;

    public static IDirect3DDevice CreateD3DDevice()
    {
        int hr = D3D11CreateDevice(
            IntPtr.Zero,
            D3D_DRIVER_TYPE_HARDWARE,
            IntPtr.Zero,
            D3D11_CREATE_DEVICE_BGRA_SUPPORT,
            IntPtr.Zero,
            0,
            D3D11_SDK_VERSION,
            out IntPtr d3dDevice,
            out _,
            out _);

        if (hr < 0)
        {
            // Fallback to WARP (software rendering) if hardware D3D11 is unavailable
            hr = D3D11CreateDevice(
                IntPtr.Zero,
                D3D_DRIVER_TYPE_WARP,
                IntPtr.Zero,
                D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                IntPtr.Zero,
                0,
                D3D11_SDK_VERSION,
                out d3dDevice,
                out _,
                out _);
        }

        Marshal.ThrowExceptionForHR(hr);

        // Query DXGI Device
        Guid dxgiIid = typeof(IDXGIDevice).GUID;
        Marshal.QueryInterface(d3dDevice, ref dxgiIid, out IntPtr dxgiDevice);

        // Create WinRT IDirect3DDevice wrapper
        hr = CreateDirect3D11DeviceFromDXGIDevice(dxgiDevice, out IntPtr inspectableDevice);
        Marshal.ThrowExceptionForHR(hr);

        var device = WinRT.MarshalInterface<IDirect3DDevice>.FromAbi(inspectableDevice);

        Marshal.Release(dxgiDevice);
        Marshal.Release(d3dDevice);
        Marshal.Release(inspectableDevice);

        return device;
    }
}

[ComImport]
[Guid("54EC776B-1371-4B16-A7E4-290826085408")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IDXGIDevice
{
}

[ComImport]
[Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IGraphicsCaptureItemInterop
{
    IntPtr CreateForWindow([In] IntPtr appWindow, [In] ref Guid iid);
    IntPtr CreateForMonitor([In] IntPtr monitor, [In] ref Guid iid);
}
