using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class ShiftUi
{
    public static readonly Color Night = new Color32(13, 22, 39, 255);
    public static readonly Color Panel = new Color32(22, 35, 57, 247);
    public static readonly Color Accent = new Color32(58, 102, 162, 255);
    public static readonly Color Ink = new Color32(237, 246, 255, 255);
    public static readonly Color Muted = new Color32(164, 185, 213, 255);
    public static readonly Color Soft = new Color32(34, 52, 79, 255);
    public static readonly Color Transparent = new Color(0f, 0f, 0f, 0f);

    public static RectTransform Rect(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    public static void Stretch(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
    }

    public static Image Surface(Transform parent, string name, Color color)
    {
        Image image = Rect(parent, name).gameObject.AddComponent<Image>();
        image.color = color;
        Stretch(image.rectTransform);
        return image;
    }

    public static TextMeshProUGUI Text(Transform parent, string name, string value, float size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        TextMeshProUGUI text = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.richText = false;
        text.raycastTarget = false;
        return text;
    }

    public static TextMeshProUGUI Label(Transform parent, string name, string value, float size, Color color,
        float height, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var text = Text(parent, name, value, size, color, alignment);
        Size(text.gameObject, height);
        return text;
    }

    public static LayoutElement Size(GameObject obj, float height, float width = -1f)
    {
        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.preferredHeight = height;
        layout.minHeight = height;
        layout.preferredWidth = width;
        return layout;
    }

    public static Button Button(Transform parent, string name, string caption, Color background, Color textColor,
        Action onClick, float height = 40f, float width = -1f, float fontSize = 18f)
    {
        Image image = Surface(parent, name, Color.white);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        Tint(button, background);
        if (onClick != null) button.onClick.AddListener(() => onClick());
        var label = Text(image.transform, "Tekst", caption, fontSize, textColor, TextAlignmentOptions.Center);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        Stretch(label.rectTransform, 6f, 1f, 6f, 1f);
        Size(image.gameObject, height, width);
        return button;
    }

    public static void Tint(Button button, Color background)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = background;
        colors.highlightedColor = Color.Lerp(background, Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(background, Color.black, 0.15f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = Color.Lerp(background, new Color32(125, 130, 140, 255), 0.5f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.targetGraphic.CrossFadeColor(button.interactable ? colors.normalColor : colors.disabledColor, 0f, true, true);
    }

    public static RectTransform Column(Transform parent, string name, float gap = 8f, int padding = 0)
    {
        RectTransform rect = Rect(parent, name);
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding);
        layout.spacing = gap;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        return rect;
    }

    public static RectTransform Row(Transform parent, string name, float height, float gap = 8f)
    {
        RectTransform rect = Rect(parent, name);
        var layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = gap;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        Size(rect.gameObject, height);
        return rect;
    }

    public static RectTransform Scroll(Transform parent, string name, out ScrollRect scroll)
    {
        Image viewport = Surface(parent, name, Transparent);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 33f;
        scroll.viewport = viewport.rectTransform;
        var content = Column(viewport.transform, "Innhold", 8f, 16);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = content;
        return content;
    }

    public static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            GameObject child = parent.GetChild(i).gameObject;
            child.SetActive(false);
            child.transform.SetParent(null);
            UnityEngine.Object.Destroy(child);
        }
    }
}
