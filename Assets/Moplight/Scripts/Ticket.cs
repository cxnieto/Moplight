using UnityEngine;
using UnityEngine.UI;

public class Ticket : MonoBehaviour
{
    Image paper;
    Text title, count;
    GameObject stamp;
    Sprite todo, active, done;
    float swing;
    bool finished;

    public static Ticket Make(Ui ui, Transform parent, Job job, Vector2 at)
    {
        var root = ui.Box(parent, Shift.Title(job), new Vector2(0f, 1f), at, new Vector2(236f, 196f));
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition += new Vector2(118f, 0f);
        var t = root.gameObject.AddComponent<Ticket>();
        (t.todo, t.active, t.done) = (Ui.Load("UI/ticket"), Ui.Load("UI/ticket_active"), Ui.Load("UI/ticket_done"));
        t.paper = ui.Picture(root, t.todo, Ui.Middle, Vector2.zero, new Vector2(236f, 196f));
        ui.Fill(root, Ui.Top, new Vector2(0f, -14f), new Vector2(64f, 26f), Ui.SteelDark);
        t.title = ui.Label(root, Shift.Title(job), 32, Ui.Top, new Vector2(0f, 22f), Ui.Ink, true, TextAnchor.UpperCenter, 220f);
        ui.Fill(root, Ui.Top, new Vector2(0f, 68f), new Vector2(196f, 3f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.25f), false);
        t.count = ui.Label(root, "", 72, Ui.Top, new Vector2(0f, 76f), Ui.Ink, true, TextAnchor.UpperCenter, 220f);
        var s = ui.Box(root, "Stamp", Ui.Top, new Vector2(0f, 92f), new Vector2(150f, 66f));
        ui.Fill(s, Ui.Middle, Vector2.zero, new Vector2(150f, 66f), Ui.Green);
        ui.Fill(s, Ui.Middle, Vector2.zero, new Vector2(138f, 54f), Ui.PaperShade);
        ui.Label(s, "DONE", 44, Ui.Middle, Vector2.zero, Ui.Green, true, TextAnchor.MiddleCenter, 150f);
        s.localRotation = Quaternion.Euler(0f, 0f, 8f);
        t.stamp = s.gameObject;
        return t;
    }

    public void Show(int finishedCount, int goal, bool near)
    {
        bool complete = finishedCount >= goal;
        if (complete && !finished)
        {
            swing = 1f;
            stamp.transform.localScale = Vector3.one * 2.2f;
            Sfx.Stamp();
        }
        finished = complete;
        string text = $"{finishedCount}/{goal}";
        if (count.text != text)
        {
            count.text = text;
            swing = 1f;
        }
        paper.sprite = complete ? done : near ? active : todo;
        count.gameObject.SetActive(!complete);
        stamp.SetActive(complete);
        title.color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, complete ? 0.45f : 1f);
    }

    public void Clear()
    {
        finished = false;
        swing = 0f;
        count.text = "";
    }

    void Update()
    {
        swing = Mathf.MoveTowards(swing, 0f, Time.deltaTime * 1.6f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(swing * 16f) * swing * 7f);
        stamp.transform.localScale = Vector3.MoveTowards(stamp.transform.localScale, Vector3.one, Time.deltaTime * 9f);
    }
}
