using UnityEngine;
using UnityEngine.InputSystem;

public static class Controls
{
    public static Vector2 Move()
    {
        Vector2 move = Vector2.zero;
        var k = Keyboard.current;
        if (k != null)
            move = new Vector2(
                (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
                (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
        if (Gamepad.current != null) move += Gamepad.current.leftStick.ReadValue();
        return Vector2.ClampMagnitude(move, 1f);
    }

    public static bool UsePressed => Keyboard.current is { } k && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                                     || Gamepad.current is { } p && p.buttonSouth.wasPressedThisFrame;

    public static bool UseHeld => Keyboard.current is { } k && (k.eKey.isPressed || k.spaceKey.isPressed)
                                  || Gamepad.current is { } p && p.buttonSouth.isPressed;

    public static bool ClickPressed => Mouse.current is { } m && m.leftButton.wasPressedThisFrame;

    public static bool ClickHeld => Mouse.current is { } m && m.leftButton.isPressed;

    public static bool PausePressed => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame
                                       || Gamepad.current is { } p && p.startButton.wasPressedThisFrame;

    public static bool BackPressed => Keyboard.current is { } k && k.qKey.wasPressedThisFrame
                                      || Mouse.current is { } m && m.rightButton.wasPressedThisFrame
                                      || Gamepad.current is { } p && p.buttonEast.wasPressedThisFrame;

    public static Vector3 Pointer => Mouse.current is { } m ? (Vector3)m.position.ReadValue() : Vector3.zero;
}
