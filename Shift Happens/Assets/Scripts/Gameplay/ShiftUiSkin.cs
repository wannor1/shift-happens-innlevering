using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Bruk den lyse vinduspaletten fra Shift OS i menyene utenfor PC-en.
internal static class ShiftUiSkin
{
    public static readonly Color Panel = new Color32(245, 247, 250, 255);
    public static readonly Color Paper = Color.white;
    public static readonly Color Control = new Color32(229, 235, 242, 255);
    public static readonly Color Selection = new Color32(215, 232, 241, 255);
    public static readonly Color Ink = new Color32(29, 42, 57, 255);
    public static readonly Color Muted = new Color32(76, 94, 115, 255);
    public static readonly Color Border = new Color32(190, 202, 217, 255);
    public static readonly Color Accent = new Color32(38, 91, 115, 255);

    public static Outline Frame(Image image)
    {
        var border = image.gameObject.AddComponent<Outline>();
        border.effectColor = Border;
        border.effectDistance = new Vector2(1f, -1f);
        return border;
    }

    public static Image TitleBar(Transform parent, string caption, int height = 34, float right = 12f)
    {
        Image image = ShiftUi.Surface(parent, "Tittellinje", Control);
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.up;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(-2f, height);
        rect.anchoredPosition = new Vector2(0f, -1f);

        Image divider = ShiftUi.Surface(rect, "Skillelinje", Border);
        divider.raycastTarget = false;
        divider.rectTransform.anchorMin = Vector2.zero;
        divider.rectTransform.anchorMax = Vector2.right;
        divider.rectTransform.offsetMin = Vector2.zero;
        divider.rectTransform.offsetMax = Vector2.up;

        var title = ShiftUi.Text(rect, "Tittel", caption, 15f, Ink);
        title.fontStyle = FontStyles.Bold;
        ShiftUi.Stretch(title.rectTransform, 11f, 0f, right, 0f);
        return image;
    }
}
