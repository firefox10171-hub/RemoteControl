using RemoteControl.Core.Models;

namespace RemoteControl.Core.Interfaces;

/// <summary>
/// Abstraction for injecting local OS mouse and keyboard input events.
/// </summary>
public interface IInputController
{
    /// <summary>
    /// Injects a mouse event (movement, clicks, scroll) into the local OS input queue.
    /// </summary>
    void InjectMouse(MouseEvent mouseEvent);

    /// <summary>
    /// Injects a keyboard event (key down, key up) into the local OS input queue.
    /// </summary>
    void InjectKeyboard(KeyboardEvent keyboardEvent);
}
