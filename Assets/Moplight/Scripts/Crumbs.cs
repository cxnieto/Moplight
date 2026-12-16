using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Crumbs : MonoBehaviour
{
    const int FrameW = 48, FrameH = 56, Columns = 5;

    public float speed = 6.4f;
    public Texture2D sheet;
    public SpriteRenderer sprite;
    public Transform bag;

    public bool CanMove { get; set; }
    public bool HasTrash { get; private set; }
    public Vector3 Facing { get; private set; } = Vector3.back;

    CharacterController controller;
    Sprite[,] frames;
    Vector3 velocity;
    float walk;
    int row;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        int rows = sheet.height / FrameH;
        frames = new Sprite[rows, Columns];
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < Columns; c++)
                frames[r, c] = Sprite.Create(sheet, new Rect(c * FrameW, sheet.height - (r + 1) * FrameH, FrameW, FrameH), new Vector2(0.5f, 0.04f), 32f);
        SetTrash(false);
    }

    public void Place(Vector3 position)
    {
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;
        velocity = Vector3.zero;
        row = 0;
    }

    public void SetTrash(bool carrying)
    {
        HasTrash = carrying;
        bag.gameObject.SetActive(carrying);
    }

    void Update()
    {
        Vector2 input = CanMove ? Controls.Move() : Vector2.zero;
        Vector3 wish = new Vector3(input.x, 0f, input.y) * (HasTrash ? speed * 0.5f : speed);
        velocity = Vector3.MoveTowards(velocity, wish, Time.deltaTime * 55f);
        controller.Move((velocity + Vector3.down * 3f) * Time.deltaTime);

        float pace = velocity.magnitude;
        if (pace > 0.2f)
        {
            Facing = velocity / pace;
            row = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.z) ? 2 : velocity.z > 0f ? 1 : 0;
            sprite.flipX = row == 2 && velocity.x < 0f;
            float before = walk;
            walk += Time.deltaTime * pace * 1.5f;
            if ((int)(before * 0.5f) != (int)(walk * 0.5f)) Sfx.Step();
        }
        int column = pace > 0.2f ? 1 + (int)walk % 4 : 0;
        sprite.sprite = frames[row + (HasTrash ? 3 : 0), column];
        bag.localPosition = new Vector3(0f, (1.42f + (column is 2 or 4 ? 0.04f : 0f)) * sprite.transform.localScale.y, 0f);
    }
}
