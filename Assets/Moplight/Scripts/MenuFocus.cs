using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class MenuFocus : MonoBehaviour
{
    public GameObject first;

    public void Look(GameObject at)
    {
        first = at;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(first);
    }

    void Update()
    {
        if (EventSystem.current && !EventSystem.current.currentSelectedGameObject && Gamepad.current != null &&
            Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.2f || Keyboard.current is { } k && EventSystem.current && !EventSystem.current.currentSelectedGameObject && (k.upArrowKey.isPressed || k.downArrowKey.isPressed))
            EventSystem.current.SetSelectedGameObject(first);
    }
}
