using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Ui
{
    public static readonly Color Ink = Hex(0x1F1438), Night = Hex(0x2E2347), Paper = Hex(0xFFF4DC), PaperShade = Hex(0xE8D5AE), Pink = Hex(0xFF4D8C),
        Cyan = Hex(0x1FC7D9), Mustard = Hex(0xFFD14D), Green = Hex(0x2A8F60), Alert = Hex(0xD93A3A), Steel = Hex(0x8D93A8), SteelDark = Hex(0x5B6078);

    public static readonly Vector2 TopLeft = new(0f, 1f), TopRight = new(1f, 1f), Top = new(0.5f, 1f), Middle = new(0.5f, 0.5f), Bottom = new(0.5f, 0f);

    public readonly RectTransform Root;
    readonly Font display, body;
    readonly Sprite block;

    static Color Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public Ui()
    {
        display = Resources.Load<Font>("Fonts/LilitaOne-Regular");
        body = Resources.Load<Font>("Fonts/Nunito-Bold");
        var tex = Resources.Load<Texture2D>("UI/block");
        block = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Middle, 100f, 0, SpriteMeshType.FullRect, Vector4.one * 18f);
        var go = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        Root = (RectTransform)go.transform;
    }

    public static Sprite Load(string path)
    {
        var tex = Resources.Load<Texture2D>(path);
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Middle);
    }

    public RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = new Vector2(at.x, -at.y);
        rect.sizeDelta = size;
        return rect;
    }

    public RectTransform Screen(string name)
    {
        var rect = Box(Root, name, Middle, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        return rect;
    }

    public Image Fill(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color color, bool rounded = true)
    {
        var image = Box(parent, "Fill", anchor, at, size).gameObject.AddComponent<Image>();
        image.sprite = rounded ? block : null;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public Image Picture(Transform parent, Sprite sprite, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var image = Fill(parent, anchor, at, size, Color.white, false);
        image.type = Image.Type.Simple;
        image.sprite = sprite;
        return image;
    }

    public Image Dim(Transform parent, float alpha)
    {
        var image = Fill(parent, Middle, Vector2.zero, new Vector2(5000f, 5000f), new Color(Ink.r, Ink.g, Ink.b, alpha), false);
        image.raycastTarget = true;
        return image;
    }

    public RectTransform Block(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, Color fill, Color border, float thick = 8f, float drop = 10f)
    {
        var root = Box(parent, "Block", anchor, at, size);
        Fill(root, Middle, new Vector2(0f, drop), size + Vector2.one * thick * 2f, Ink);
        Fill(root, Middle, Vector2.zero, size + Vector2.one * thick * 2f, border);
        Fill(root, Middle, Vector2.zero, size, fill);
        return root;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 at, Color color, bool title = true, TextAnchor align = TextAnchor.UpperLeft, float width = 900f)
    {
        var label = Box(parent, "Label", anchor, at, new Vector2(width, size * 1.3f)).gameObject.AddComponent<Text>();
        label.text = text;
        label.font = title ? display : body;
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        return label;
    }

    public PushButton Button(Transform parent, string text, Vector2 anchor, Vector2 at, Color fill, Color textColor, UnityAction action, float width = 400f)
    {
        var root = Block(parent, anchor, at, new Vector2(width, 92f), fill, fill == Night ? SteelDark : Ink, 5f, 9f);
        root.name = text;
        var button = root.gameObject.AddComponent<PushButton>();
        button.Set(root.GetChild(1).GetComponent<Image>(), root.GetChild(2).GetComponent<Image>());
        button.label = Label(root, text, 44, Middle, new Vector2(0f, -1f), textColor, true, TextAnchor.MiddleCenter, width);
        button.onClick.AddListener(Sfx.Click);
        button.onClick.AddListener(action);
        return button;
    }

    public RectTransform KeyHint(Transform parent, string key, string action, Vector2 anchor, Vector2 at)
    {
        float cap = 26f + key.Length * 17f, total = cap + 18f + action.Length * 14f;
        var root = Box(parent, "Key hint", anchor, at, new Vector2(total, 56f));
        Fill(root, TopLeft, new Vector2(-8f, -8f), new Vector2(total + 28f, 72f), new Color(Ink.r, Ink.g, Ink.b, 0.85f));
        Fill(root, TopLeft, new Vector2(0f, 2f), new Vector2(cap, 52f), PaperShade);
        Fill(root, TopLeft, new Vector2(0f, 2f), new Vector2(cap, 45f), Paper);
        Label(root, key, 30, TopLeft, new Vector2(0f, 4f), Ink, true, TextAnchor.UpperCenter, cap);
        Label(root, action, 28, TopLeft, new Vector2(cap + 16f, 8f), Paper, false);
        return root;
    }
}
