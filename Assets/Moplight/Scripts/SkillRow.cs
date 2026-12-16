using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SkillRow : Selectable
{
    [NonSerialized] public Action<int> set;
    [NonSerialized] public Image[] slots;
    [NonSerialized] public Text effect;
    [NonSerialized] public int level;

    public void Show(int newLevel, string text)
    {
        level = newLevel;
        effect.text = text;
        for (int i = 0; i < slots.Length; i++) slots[i].color = i < level ? Ui.Ink : Ui.PaperShade;
    }

    public override void OnMove(AxisEventData e)
    {
        if (e.moveDir == MoveDirection.Left) set(level - 1);
        else if (e.moveDir == MoveDirection.Right && level < slots.Length) set(level + 1);
        else base.OnMove(e);
    }

    public override void OnPointerDown(PointerEventData e)
    {
        base.OnPointerDown(e);
        for (int i = 0; i < slots.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(slots[i].rectTransform, e.position))
                set(level == i + 1 ? i : i + 1);
    }

    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }
}
