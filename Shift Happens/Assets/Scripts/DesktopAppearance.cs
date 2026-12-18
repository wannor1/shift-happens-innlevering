using TMPro;
using UnityEngine;

public class DesktopAppearance : MonoBehaviour
{
    private const string PreferenceKey = "ShiftHappens.Desktop.DarkMode";
    [SerializeField] private GameObject desktopRoot;
    [SerializeField] private TMP_Text selectedMode;
    public bool IsDark { get; private set; }

    public void ApplySavedTheme()
    {
        ApplyTheme(PlayerPrefs.GetInt(PreferenceKey, 0) == 1);
    }

    public void UseLightTheme() => SelectTheme(false);
    public void UseDarkTheme() => SelectTheme(true);

    private void SelectTheme(bool dark)
    {
        // Bare utseendevalget lagres; dette er ikke lagring av spillprogresjon.
        PlayerPrefs.SetInt(PreferenceKey, dark ? 1 : 0);
        PlayerPrefs.Save();
        ApplyTheme(dark);
    }

    private void ApplyTheme(bool dark)
    {
        IsDark = dark;
        if (desktopRoot == null) return;
        foreach (DesktopThemeElement element in desktopRoot.GetComponentsInChildren<DesktopThemeElement>(true)) element.Apply(dark);
        foreach (DesktopWallpaper wallpaper in desktopRoot.GetComponentsInChildren<DesktopWallpaper>(true)) wallpaper.SetDarkMode(dark);
        if (selectedMode != null) selectedMode.text = dark ? "Gjeldende utseende: Dark" : "Gjeldende utseende: Light";
    }
}
