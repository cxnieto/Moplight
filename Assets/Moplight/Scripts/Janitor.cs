using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class Janitor : MonoBehaviour
{
    public float speed = 5.4f;
    public Transform body, carryDishes, carryTrash;

    public bool CanMove { get; set; }
    public bool Carrying => Carried.HasValue;
    public ChoreKind? Carried { get; private set; }

    CharacterController controller;
    Vector3 velocity;
    float walk;
    Vector3 bodyHome;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        bodyHome = body.localPosition;
        Drop();
    }

    public void Place(Vector3 position, float yaw)
    {
        if (!controller) controller = GetComponent<CharacterController>();
        controller.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        controller.enabled = true;
        velocity = Vector3.zero;
    }

    public void PickUp(ChoreKind kind)
    {
        Carried = kind;
        carryDishes.gameObject.SetActive(kind == ChoreKind.Dishes);
        carryTrash.gameObject.SetActive(kind == ChoreKind.Trash);
    }

    public void Drop()
    {
        Carried = null;
        carryDishes.gameObject.SetActive(false);
        carryTrash.gameObject.SetActive(false);
    }

    public static Vector2 MoveInput()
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

    public void Freeze() => velocity = Vector3.zero;

    void Update()
    {
        Vector2 input = CanMove ? MoveInput() : Vector2.zero;
        Vector3 wish = new Vector3(input.x, 0f, input.y) * (Carrying ? speed * 0.85f : speed);
        velocity = Vector3.MoveTowards(velocity, wish, Time.deltaTime * 40f);
        controller.Move((velocity + Vector3.down * 2f) * Time.deltaTime);
        var p = transform.position;
        if (p.y != 0f) transform.position = new Vector3(p.x, 0f, p.z);

        if (velocity.sqrMagnitude > 0.05f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(velocity), Time.deltaTime * 14f);

        float moving = Mathf.Clamp01(velocity.magnitude / speed);
        walk += Time.deltaTime * 12f * moving;
        body.localPosition = bodyHome + Vector3.up * Mathf.Abs(Mathf.Sin(walk)) * 0.12f * moving;
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walk) * 5f * moving);
    }
}
