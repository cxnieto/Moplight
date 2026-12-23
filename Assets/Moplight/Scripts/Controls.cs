using UnityEngine;
using UnityEngine.InputSystem;

/// One player uses everything. With two, the first has WASD and E, the second the arrows and Enter or a gamepad.
public static class Controls
{
    public static bool Together { get; set; }

    static bool First(int p) => !Together || p == 0;
    static bool Second(int p) => !Together || p == 1;

    public static Vector2 Move(int p)
    {
        Vector2 m = Vector2.zero;
        if (Keyboard.current is { } k)
        {
            if (First(p)) m += new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
            if (Second(p)) m += new Vector2((k.rightArrowKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed ? 1 : 0), (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0));
        }
        if (Second(p) && Gamepad.current is { } g) m += g.leftStick.ReadValue() + g.dpad.ReadValue();
        return Vector2.ClampMagnitude(m, 1f);
    }

    public static bool Pressed(int p) =>
        Keyboard.current is { } k && (First(p) && (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) || Second(p) && Together && (k.enterKey.wasPressedThisFrame || k.rightCtrlKey.wasPressedThisFrame))
        || Second(p) && Gamepad.current is { } g && g.buttonSouth.wasPressedThisFrame;

    public static bool Held(int p) =>
        Keyboard.current is { } k && (First(p) && (k.eKey.isPressed || k.spaceKey.isPressed) || Second(p) && Together && (k.enterKey.isPressed || k.rightCtrlKey.isPressed))
        || Second(p) && Gamepad.current is { } g && g.buttonSouth.isPressed;

    public static string Key(int p) => p == 0 ? "E" : "Enter";
    public static bool ClickPressed => Mouse.current is { } m && m.leftButton.wasPressedThisFrame;
    public static bool ClickHeld => Mouse.current is { } m && m.leftButton.isPressed;
    public static bool PausePressed => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame || Gamepad.current is { } p && p.startButton.wasPressedThisFrame;
    public static bool BackPressed => Keyboard.current is { } k && (k.qKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) || Mouse.current is { } m && m.rightButton.wasPressedThisFrame || Gamepad.current is { } p && p.buttonEast.wasPressedThisFrame;
    public static Vector3 Pointer => Mouse.current is { } m ? (Vector3)m.position.ReadValue() : Vector3.zero;
}
