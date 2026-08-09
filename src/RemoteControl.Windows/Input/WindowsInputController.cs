using RemoteControl.Core.Enums;
using RemoteControl.Core.Interfaces;
using RemoteControl.Core.Models;
using RemoteControl.Windows.Native;

namespace RemoteControl.Windows.Input;

/// <summary>
/// Windows native input controller implementing mouse and keyboard injection using Win32 APIs.
/// </summary>
public sealed class WindowsInputController : IInputController
{
    public void InjectMouse(MouseEvent mouseEvent)
    {
        int screenWidth = User32.GetSystemMetrics(User32.SM_CXSCREEN);
        int screenHeight = User32.GetSystemMetrics(User32.SM_CYSCREEN);

        int targetX = mouseEvent.IsNormalized 
            ? (int)(mouseEvent.X * screenWidth) 
            : (int)mouseEvent.X;

        int targetY = mouseEvent.IsNormalized 
            ? (int)(mouseEvent.Y * screenHeight) 
            : (int)mouseEvent.Y;

        switch (mouseEvent.Action)
        {
            case MouseActionType.Move:
                User32.SetCursorPos(targetX, targetY);
                break;

            case MouseActionType.LeftButtonDown:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.LeftButtonUp:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_LEFTUP, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.RightButtonDown:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.RightButtonUp:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.MiddleButtonDown:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_MIDDLEDOWN, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.MiddleButtonUp:
                User32.SetCursorPos(targetX, targetY);
                User32.mouse_event(User32.MOUSEEVENTF_MIDDLEUP, 0, 0, 0, UIntPtr.Zero);
                break;

            case MouseActionType.Wheel:
                User32.mouse_event(User32.MOUSEEVENTF_WHEEL, 0, 0, (uint)mouseEvent.WheelDelta, UIntPtr.Zero);
                break;
        }
    }

    public void InjectKeyboard(KeyboardEvent keyboardEvent)
    {
        uint flags = 0;

        if (keyboardEvent.Action == KeyActionType.KeyUp)
        {
            flags |= User32.KEYEVENTF_KEYUP;
        }

        if (keyboardEvent.IsExtendedKey)
        {
            flags |= User32.KEYEVENTF_EXTENDEDKEY;
        }

        User32.keybd_event((byte)keyboardEvent.KeyCode, 0, flags, UIntPtr.Zero);
    }
}
