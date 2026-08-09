using System.Text.Json;
using RemoteControl.Core.Enums;
using RemoteControl.Core.Models;

namespace RemoteControl.Core.Models;

/// <summary>
/// Packet DTO for sending input events across WebRTC RTCDataChannel.
/// </summary>
public sealed class InputEventPacket
{
    public string Type { get; set; } = "Mouse"; // "Mouse" or "Keyboard"
    public MouseActionType? MouseAction { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public int WheelDelta { get; set; }
    public bool IsNormalized { get; set; } = true;

    public KeyActionType? KeyAction { get; set; }
    public int KeyCode { get; set; }
    public bool IsExtendedKey { get; set; }

    public string Serialize()
    {
        return JsonSerializer.Serialize(this);
    }

    public static InputEventPacket? Deserialize(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<InputEventPacket>(json);
        }
        catch
        {
            return null;
        }
    }

    public static InputEventPacket FromMouse(MouseEvent mouseEvent)
    {
        return new InputEventPacket
        {
            Type = "Mouse",
            MouseAction = mouseEvent.Action,
            X = mouseEvent.X,
            Y = mouseEvent.Y,
            WheelDelta = mouseEvent.WheelDelta,
            IsNormalized = mouseEvent.IsNormalized
        };
    }

    public static InputEventPacket FromKeyboard(KeyboardEvent keyEvent)
    {
        return new InputEventPacket
        {
            Type = "Keyboard",
            KeyAction = keyEvent.Action,
            KeyCode = keyEvent.KeyCode,
            IsExtendedKey = keyEvent.IsExtendedKey
        };
    }

    public MouseEvent ToMouse()
    {
        return new MouseEvent(
            MouseAction ?? MouseActionType.Move,
            X,
            Y,
            WheelDelta,
            IsNormalized
        );
    }

    public KeyboardEvent ToKeyboard()
    {
        return new KeyboardEvent(
            KeyAction ?? KeyActionType.KeyDown,
            KeyCode,
            IsExtendedKey
        );
    }
}
