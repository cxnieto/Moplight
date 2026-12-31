using UnityEngine;
using UnityEngine.InputSystem;

/// One player uses everything. With two, the first has WASD and E, the second the arrows and Enter or a gamepad.
public static class Controls
{
    public static bool Together { get; set; }
    /// The gamepad was the last thing touched by whoever can use it, so the signs name its buttons.
    public static bool OnPad { get; private set; }
    /// The gamepad in use was unplugged or ran out of battery a moment ago.
    public static bool Lost { get; private set; }
    static float buzz;

    public static void Tick()
    {
        var g = Gamepad.current;
        Lost = OnPad && g == null;
        bool keys = Keyboard.current is { } k && (Together ? k.enterKey.isPressed || k.rightCtrlKey.isPressed || k.upArrowKey.isPressed || k.downArrowKey.isPressed || k.leftArrowKey.isPressed || k.rightArrowKey.isPressed : k.anyKey.wasPressedThisFrame || ClickPressed);
        if (Lost || keys) OnPad = false;
        else if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.25f || g.dpad.ReadValue() != Vector2.zero || g.buttonSouth.isPressed || g.buttonEast.isPressed || g.startButton.isPressed)) OnPad = true;
        if (buzz > 0f && (buzz -= Time.unscaledDeltaTime) <= 0f) g?.ResetHaptics();
    }

    public static bool Buzzes { get => PlayerPrefs.GetInt("Moplight.Buzz", 1) == 1; set => PlayerPrefs.SetInt("Moplight.Buzz", value ? 1 : 0); }

    public static void Buzz(float low, float high, float seconds)
    {
        if (!Buzzes || !OnPad || Gamepad.current == null) return;
        Gamepad.current.SetMotorSpeeds(low, high);
        buzz = seconds;
    }

    public static void Still() { buzz = 0f; Gamepad.current?.ResetHaptics(); }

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

    public static string Key(int p) => OnPad && Second(p) ? "A" : p == 0 ? "E" : "Enter";
    public static bool ClickPressed => Mouse.current is { } m && m.leftButton.wasPressedThisFrame;
    public static bool ClickHeld => Mouse.current is { } m && m.leftButton.isPressed;
    public static bool PausePressed => Keyboard.current is { } k && k.escapeKey.wasPressedThisFrame || Gamepad.current is { } p && p.startButton.wasPressedThisFrame;
    public static bool BackPressed => Keyboard.current is { } k && (k.qKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) || Mouse.current is { } m && m.rightButton.wasPressedThisFrame || Gamepad.current is { } p && p.buttonEast.wasPressedThisFrame;
    public static Vector3 Pointer => Mouse.current is { } m ? (Vector3)m.position.ReadValue() : Vector3.zero;
}
