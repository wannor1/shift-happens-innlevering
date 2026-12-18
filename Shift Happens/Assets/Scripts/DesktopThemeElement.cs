using UnityEngine;
using UnityEngine.UI;

public class DesktopThemeElement : MonoBehaviour
{
    public enum ColorRole { Surface, Sidebar, Bar, PrimaryText, SecondaryText, Accent, Selection, Clear }
    [SerializeField] private Graphic target;
    [SerializeField] private ColorRole role;

    public void Apply(bool dark)
    {
        if (target == null) return;
        Color value = GetColor(dark);
        Button button = GetComponent<Button>();
        if (button != null && button.targetGraphic == target)
        {
            // Knappens hover- og trykkfarger følger også valgt tema.
            target.color = Color.white;
            ColorBlock colors = button.colors;
            colors.normalColor = value;
            colors.highlightedColor = Color.Lerp(value, dark ? Color.white : Color.black, 0.12f);
            colors.pressedColor = Color.Lerp(value, Color.gray, 0.25f);
            colors.disabledColor = Color.Lerp(value, Color.gray, 0.6f);
            button.colors = colors;
        }
        else target.color = value;
    }

    private Color GetColor(bool dark)
    {
        switch (role)
        {
            case ColorRole.PrimaryText: return dark ? new Color(0.92f, 0.93f, 0.96f) : new Color(0.12f, 0.14f, 0.19f);
            case ColorRole.SecondaryText: return dark ? new Color(0.64f, 0.67f, 0.74f) : new Color(0.42f, 0.45f, 0.51f);
            case ColorRole.Sidebar: return dark ? new Color(0.11f, 0.12f, 0.16f) : new Color(0.91f, 0.93f, 0.96f);
            case ColorRole.Bar: return dark ? new Color(0.08f, 0.09f, 0.13f, 0.94f) : new Color(0.96f, 0.97f, 1f, 0.91f);
            case ColorRole.Accent: return dark ? new Color(0.37f, 0.48f, 0.91f) : new Color(0.18f, 0.38f, 0.83f);
            case ColorRole.Selection: return dark ? new Color(0.23f, 0.28f, 0.42f) : new Color(0.79f, 0.85f, 0.96f);
            case ColorRole.Clear: return Color.clear;
            default: return dark ? new Color(0.16f, 0.17f, 0.22f) : new Color(0.98f, 0.98f, 0.995f);
        }
    }
}
