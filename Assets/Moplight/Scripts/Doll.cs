using System.Collections.Generic;
using UnityEngine;

/// Somebody drawn on a sheet: front, back and side, standing and walking, with hands down or up.
public class Doll : MonoBehaviour
{
    const int W = 48, H = 56, Columns = 5;
    static readonly Dictionary<Texture2D, Sprite[,]> cut = new();

    [SerializeField] SpriteRenderer face;
    Billboard board;
    Sprite[,] frames;
    float walk;
    int row;

    public Vector3 Facing { get; private set; } = Vector3.back;
    public float Bob { get; private set; }
    public float Stretch => face.transform.localScale.y;

    public static Sprite Portrait(Texture2D sheet) => Cut(sheet)[0, 0];

    static Sprite[,] Cut(Texture2D sheet)
    {
        if (cut.TryGetValue(sheet, out var f) && f[0, 0]) return f;
        int rows = sheet.height / H;
        f = new Sprite[rows, Columns];
        for (int r = 0; r < rows; r++) for (int c = 0; c < Columns; c++) f[r, c] = Sprite.Create(sheet, new Rect(c * W, sheet.height - (r + 1) * H, W, H), new Vector2(0.5f, 0.04f), 32f);
        return cut[sheet] = f;
    }

    public void Wear(Texture2D sheet) => frames = Cut(sheet);
    public void Turn() => row = 0;

    public bool Walk(Vector3 velocity, bool handsUp, float spin = 0f)
    {
        if (frames == null) return false;
        float pace = velocity.magnitude;
        bool step = false;
        if (pace > 0.2f)
        {
            Facing = velocity / pace;
            row = Mathf.Abs(velocity.x) > Mathf.Abs(velocity.z) ? 2 : velocity.z > 0f ? 1 : 0;
            face.flipX = row == 2 && velocity.x < 0f;
            float before = walk;
            walk += Time.deltaTime * pace * 1.5f;
            step = (int)(before * 0.5f) != (int)(walk * 0.5f);
        }
        int column = pace > 0.2f ? 1 + (int)walk % 4 : 0;
        face.sprite = frames[row + (handsUp ? 3 : 0), column];
        if (!board) board = face.GetComponent<Billboard>();
        board.Tilt = spin;
        Bob = column is 2 or 4 ? 0.04f : 0f;
        return step;
    }
}
