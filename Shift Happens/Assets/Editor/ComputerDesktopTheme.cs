using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Role = DesktopThemeElement.ColorRole;

// Pear-skrivebordet bygges separat fra spillerkontroller og oppgavesystem.
public static class ComputerDesktopTheme
{
    public static void Create(Scene scene, ComputerDesktop desktop, ComputerInteraction interaction, DesktopAppearance appearance)
    {
        GameObject root = WallClockSetup.CreateObject("Computer Desktop", scene, typeof(RectTransform));
        Undo.AddComponent<Canvas>(root).renderMode = RenderMode.ScreenSpaceOverlay;
        root.GetComponent<Canvas>().sortingOrder = 100;
        CanvasScaler scaler = Undo.AddComponent<CanvasScaler>(root);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;
        Undo.AddComponent<GraphicRaycaster>(root);
        Undo.AddComponent<Image>(root).color = new Color(0.015f, 0.017f, 0.023f);

        RectTransform monitor = Solid(root.transform, "Monitor", new Color(0.07f, 0.075f, 0.09f));
        Stretch(monitor, 18, 14, 18, 14);
        RectTransform screen = Rect(monitor, "Screen");
        Stretch(screen, 10, 10, 10, 30);
        TMP_Text brand = Label(monitor, "Brand", "P E A R", 0, 0, 130, 18, 11);
        brand.color = Color.gray;
        Bottom(brand.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 6));
        brand.alignment = TextAlignmentOptions.Center;

        RectTransform background = Rect(screen, "Desktop Area");
        Stretch(background, 0, 0, 0, 0);
        // CanvasRenderer legges til eksplisitt før egendefinert Graphic opprettes.
        Undo.AddComponent<CanvasRenderer>(background.gameObject);
        DesktopWallpaper wallpaper = Undo.AddComponent<DesktopWallpaper>(background.gameObject);
        DesktopButton surface = Undo.AddComponent<DesktopButton>(background.gameObject);
        surface.targetGraphic = wallpaper;
        surface.transition = Selectable.Transition.None;
        surface.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEventTools.AddPersistentListener(surface.onClick, desktop.DesktopBackgroundClicked);
        RectTransform workspace = Rect(background, "Window Area");
        Stretch(workspace, 0, 38, 0, 108);

        // Dock og menylinje har egne lag, utenfor de maksimerte appvinduene.
        RectTransform dock = Rounded(screen, "Dock", Role.Bar, 22);
        dock.sizeDelta = new Vector2(184, 88);
        Bottom(dock, new Vector2(0.5f, 0), new Vector2(0, 12));
        MakeButton(dock, "Workspace Dock", "", 14, 7, 72, 72, desktop.ToggleTicketsFromTaskbar, Role.Clear);
        Glyph(dock.Find("Workspace Dock"), false, 10, 4, 52);
        MakeButton(dock, "Settings Dock", "", 98, 7, 72, 72, desktop.ShowSettings, Role.Clear);
        Glyph(dock.Find("Settings Dock"), true, 10, 4, 52);
        RectTransform workDot = Shape(dock.Find("Workspace Dock"), "Running", DesktopShape.ShapeKind.Circle, Color.white);
        Place(workDot, 33, 63, 5, 5); Bind(workDot.GetComponent<Graphic>(), Role.PrimaryText);
        RectTransform settingsDot = Shape(dock.Find("Settings Dock"), "Running", DesktopShape.ShapeKind.Circle, Color.white);
        Place(settingsDot, 33, 63, 5, 5); Bind(settingsDot.GetComponent<Graphic>(), Role.PrimaryText);

        DesktopIcon workIcon = CreateIcon(background, "Workspace", false, 20, desktop.ShowWorkspace, out TMP_Text appLabel, out GameObject notification);
        DesktopIcon settingsIcon = CreateIcon(background, "Settings", true, 148, desktop.ShowSettings, out _, out GameObject unusedBadge);
        unusedBadge.SetActive(false);
        workspace.SetAsLastSibling();

        DesktopWindow workWindow = Window(workspace, "Workspace", 1040, 620, out RectTransform body);
        WorkspaceApp app = Undo.AddComponent<WorkspaceApp>(workWindow.gameObject);
        WallClockSetup.AssignReference(app, "tickets", FindTickets(desktop));
        WallClockSetup.AssignReference(app, "desktop", desktop);
        RectTransform sidebar = Rounded(body, "Sidebar", Role.Sidebar, 10);
        sidebar.anchorMin = Vector2.zero; sidebar.anchorMax = Vector2.up; sidebar.pivot = new Vector2(0, 0.5f);
        sidebar.sizeDelta = new Vector2(184, -16); sidebar.anchoredPosition = new Vector2(8, 0);
        Label(sidebar, "Sidebar Title", "WORKSPACE", 18, 18, 150, 24, 12, Role.SecondaryText);
        GameObject overviewMark = Section(sidebar, "Oversikt", 56, app.ShowOverview);
        GameObject ticketsMark = Section(sidebar, "Tickets", 104, app.ShowTickets);
        GameObject securityMark = Section(sidebar, "Sikkerhet", 152, app.ShowSecurity);
        RectTransform content = Rect(body, "Pages"); Stretch(content, 220, 22, 28, 26);
        RectTransform overview = Page(content, "Overview", "Oversikt", "Dagens IT-drift samlet på ett sted");
        TMP_Text overviewText = Label(overview, "Summary", "", 0, 0, 600, 300, 21, Role.PrimaryText);
        Stretch(overviewText.rectTransform, 0, 100, 0, 0);
        RectTransform ticketsPage = Page(content, "Tickets", "Tickets", "Motta, følg opp og fullfør oppgaver");
        TMP_Text details = Label(ticketsPage, "Details", "", 0, 0, 600, 300, 21, Role.PrimaryText);
        Stretch(details.rectTransform, 0, 100, 0, 76);
        Button ticketAction = MakeButton(ticketsPage, "Ticket Action", "Ta ticket", 0, 0, 272, 44, desktop.PerformTicketAction, Role.Accent);
        Bottom((RectTransform)ticketAction.transform, Vector2.zero, Vector2.zero);
        RectTransform security = Page(content, "Security", "Sikkerhet", "Varsler og hendelser i nettverket");
        TMP_Text securityText = Label(security, "Details", "", 0, 0, 600, 280, 21, Role.PrimaryText);
        Stretch(securityText.rectTransform, 0, 100, 0, 76);
        Button readAlert = MakeButton(security, "Read Alert", "Les sikkerhetsvarsel", 0, 0, 272, 44, app.ReadSecurityAlert, Role.Accent);
        Bottom((RectTransform)readAlert.transform, Vector2.zero, Vector2.zero);
        WallClockSetup.AssignReference(app, "overviewPage", overview.gameObject);
        WallClockSetup.AssignReference(app, "ticketsPage", ticketsPage.gameObject);
        WallClockSetup.AssignReference(app, "securityPage", security.gameObject);
        WallClockSetup.AssignReference(app, "overviewText", overviewText);
        WallClockSetup.AssignReference(app, "securityText", securityText);
        WallClockSetup.AssignReference(app, "securityAction", readAlert);
        WallClockSetup.AssignReference(app, "overviewMark", overviewMark);
        WallClockSetup.AssignReference(app, "ticketsMark", ticketsMark);
        WallClockSetup.AssignReference(app, "securityMark", securityMark);
        app.ShowOverview();

        DesktopWindow settings = Window(workspace, "Settings", 720, 460, out RectTransform settingsBody);
        ((RectTransform)settings.transform).anchoredPosition = new Vector2(100, -20);
        Label(settingsBody, "Heading", "Utseende", 30, 24, 600, 44, 30, Role.PrimaryText);
        Label(settingsBody, "Subtitle", "Velg Light eller Dark for hele skrivebordet.", 30, 76, 650, 30, 17, Role.SecondaryText);
        ThemeChoice(settingsBody, "Light", 30, false, appearance.UseLightTheme);
        ThemeChoice(settingsBody, "Dark", 370, true, appearance.UseDarkTheme);
        TMP_Text mode = Label(settingsBody, "Current Mode", "Gjeldende utseende: Light", 30, 290, 640, 32, 18, Role.PrimaryText);
        Label(settingsBody, "Saved Hint", "Valget huskes neste gang du bruker PC-en.", 30, 336, 640, 30, 15, Role.SecondaryText);

        RectTransform bar = Rounded(screen, "Menu Bar", Role.Bar, 0);
        bar.anchorMin = Vector2.up; bar.anchorMax = Vector2.one; bar.pivot = new Vector2(0.5f, 1);
        bar.anchoredPosition = Vector2.zero; bar.sizeDelta = new Vector2(0, 32);
        Button pear = MakeButton(bar, "Pear Menu", "", 8, 0, 38, 32, desktop.ToggleStartMenu, Role.Clear);
        RectTransform pearGlyph = Shape(pear.transform, "Pear", DesktopShape.ShapeKind.Pear, Color.white);
        Place(pearGlyph, 10, 4, 18, 23); Bind(pearGlyph.GetComponent<Graphic>(), Role.PrimaryText);
        Label(bar, "OS Name", "PearOS", 54, 5, 92, 25, 17, Role.PrimaryText);
        Label(bar, "Context", "Kontor", 150, 6, 200, 24, 15, Role.SecondaryText);
        TMP_Text clock = Label(bar, "Computer Clock", "--:--", 0, 0, 90, 26, 16, Role.PrimaryText);
        clock.rectTransform.anchorMin = clock.rectTransform.anchorMax = clock.rectTransform.pivot = Vector2.one;
        clock.rectTransform.anchoredPosition = new Vector2(-16, -4); clock.alignment = TextAlignmentOptions.Right;
        RectTransform menu = Rounded(screen, "Pear Menu", Role.Bar, 12);
        Place(menu, 8, 36, 264, 210);
        Label(menu, "Name", "PearOS", 18, 14, 220, 28, 19, Role.PrimaryText);
        MakeButton(menu, "Workspace", "Workspace", 12, 50, 240, 38, desktop.ShowWorkspace, Role.Clear);
        MakeButton(menu, "Settings", "Settings", 12, 94, 240, 38, desktop.ShowSettings, Role.Clear);
        MakeButton(menu, "Leave", "Forlat PC", 12, 152, 240, 40, interaction.CloseComputer, Role.Clear);

        WallClockSetup.AssignReference(desktop, "desktopRoot", root);
        WallClockSetup.AssignReference(desktop, "ticketWindow", workWindow.gameObject);
        WallClockSetup.AssignReference(desktop, "ticketWindowController", workWindow);
        WallClockSetup.AssignReference(desktop, "workspaceApp", app);
        WallClockSetup.AssignReference(desktop, "ticketDetails", details);
        WallClockSetup.AssignReference(desktop, "ticketAction", ticketAction);
        WallClockSetup.AssignReference(desktop, "ticketActionLabel", ticketAction.GetComponentInChildren<TMP_Text>());
        WallClockSetup.AssignReference(desktop, "ticketAppLabel", appLabel);
        WallClockSetup.AssignReference(desktop, "ticketIcon", workIcon);
        WallClockSetup.AssignReference(desktop, "ticketNotification", notification);
        WallClockSetup.AssignReference(desktop, "ticketRunningIndicator", workDot.gameObject);
        WallClockSetup.AssignReference(desktop, "settingsWindow", settings);
        WallClockSetup.AssignReference(desktop, "settingsIcon", settingsIcon);
        WallClockSetup.AssignReference(desktop, "settingsRunningIndicator", settingsDot.gameObject);
        WallClockSetup.AssignReference(desktop, "startMenu", menu.gameObject);
        WallClockSetup.AssignReference(desktop, "clockText", clock);
        WallClockSetup.AssignReference(appearance, "desktopRoot", root);
        WallClockSetup.AssignReference(appearance, "selectedMode", mode);
        foreach (DesktopThemeElement element in root.GetComponentsInChildren<DesktopThemeElement>(true)) element.Apply(false);
        workWindow.gameObject.SetActive(false); settings.gameObject.SetActive(false);
        menu.gameObject.SetActive(false); workDot.gameObject.SetActive(false); settingsDot.gameObject.SetActive(false);
        root.SetActive(false);
    }

    private static TicketTrigger FindTickets(ComputerDesktop desktop) => desktop.GetComponent<TicketTrigger>();

    private static RectTransform Page(Transform parent, string name, string title, string subtitle)
    {
        RectTransform page = Rect(parent, name); Stretch(page, 0, 0, 0, 0);
        Label(page, "Heading", title, 0, 0, 650, 44, 30, Role.PrimaryText);
        Label(page, "Subtitle", subtitle, 0, 54, 650, 30, 16, Role.SecondaryText);
        return page;
    }

    private static GameObject Section(Transform parent, string name, float y, UnityAction callback)
    {
        Button button = MakeButton(parent, name, name, 10, y, 164, 40, callback, Role.Clear);
        RectTransform mark = Rounded(button.transform, "Selected", Role.Accent, 2);
        Place(mark, 2, 8, 3, 24); return mark.gameObject;
    }

    private static DesktopIcon CreateIcon(Transform parent, string name, bool settings, float y, UnityAction open, out TMP_Text label, out GameObject notification)
    {
        RectTransform rect = Rect(parent, name + " Desktop Icon"); Place(rect, 0, y + 44, 112, 116);
        rect.anchorMin = rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(1, 1);
        rect.anchoredPosition = new Vector2(-20, -(y + 44));
        Undo.AddComponent<Image>(rect.gameObject).color = Color.clear;
        RectTransform selection = Rounded(rect, "Selection", Role.Selection, 12); Stretch(selection, 0, 0, 0, 0);
        Graphic selectionGraphic = selection.GetComponent<Graphic>(); selectionGraphic.raycastTarget = false;
        Glyph(rect, settings, 30, 8, 52);
        label = Label(rect, "Name", name, 0, 77, 112, 28, 17);
        label.color = Color.white; label.alignment = TextAlignmentOptions.Center;
        Shadow shadow = Undo.AddComponent<Shadow>(label.gameObject); shadow.effectDistance = new Vector2(1, -1);
        RectTransform badge = Shape(rect, "Notification", DesktopShape.ShapeKind.Circle, new Color(0.87f, 0.2f, 0.23f));
        Place(badge, 76, 5, 20, 20);
        TMP_Text count = Label(badge, "Count", "1", 0, 0, 20, 20, 12); count.color = Color.white; count.alignment = TextAlignmentOptions.Center;
        notification = badge.gameObject;
        DesktopIcon icon = Undo.AddComponent<DesktopIcon>(rect.gameObject);
        WallClockSetup.AssignReference(icon, "selection", selectionGraphic);
        UnityEventTools.AddPersistentListener(icon.OpenRequested, open);
        selectionGraphic.enabled = false;
        return icon;
    }

    private static void Glyph(Transform parent, bool settings, float x, float y, float size)
    {
        Color plateColor = settings ? new Color(0.36f, 0.39f, 0.46f) : new Color(0.2f, 0.43f, 0.88f);
        RectTransform plate = Shape(parent, "App Icon", DesktopShape.ShapeKind.RoundedRectangle, plateColor, 12);
        Place(plate, x, y, size, size);
        if (settings)
        {
            RectTransform gear = Shape(plate, "Gear", DesktopShape.ShapeKind.Gear, new Color(0.92f, 0.94f, 0.98f));
            Place(gear, size * 0.15f, size * 0.15f, size * 0.7f, size * 0.7f);
            RectTransform hole = Shape(plate, "Center", DesktopShape.ShapeKind.Circle, plateColor);
            Place(hole, size * 0.39f, size * 0.39f, size * 0.22f, size * 0.22f);
        }
        else
        {
            RectTransform folder = Shape(plate, "Folder", DesktopShape.ShapeKind.RoundedRectangle, Color.white, 3);
            Place(folder, size * 0.19f, size * 0.32f, size * 0.62f, size * 0.43f);
            RectTransform handle = Shape(plate, "Tab", DesktopShape.ShapeKind.RoundedRectangle, Color.white, 2);
            Place(handle, size * 0.24f, size * 0.24f, size * 0.26f, size * 0.16f);
        }
    }

    private static DesktopWindow Window(Transform parent, string name, float width, float height, out RectTransform body)
    {
        RectTransform rect = Rounded(parent, name + " Window", Role.Surface, 14);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(width, height);
        Shadow shadow = Undo.AddComponent<Shadow>(rect.gameObject); shadow.effectColor = new Color(0, 0, 0, 0.24f); shadow.effectDistance = new Vector2(4, -6);
        DesktopWindow controller = Undo.AddComponent<DesktopWindow>(rect.gameObject);
        RectTransform title = Rounded(rect, "Title Bar", Role.Surface, 14);
        title.anchorMin = Vector2.up; title.anchorMax = Vector2.one; title.pivot = new Vector2(0.5f, 1);
        title.anchoredPosition = Vector2.zero; title.sizeDelta = new Vector2(0, 48);
        TMP_Text heading = Label(title, "Title", name, 0, 0, 600, 32, 18, Role.PrimaryText);
        Stretch(heading.rectTransform, 118, 12, 118, 4); heading.alignment = TextAlignmentOptions.Center;
        Control(title, "Close", 12, new Color(0.99f, 0.36f, 0.34f), controller.Close);
        Control(title, "Minimize", 40, new Color(0.98f, 0.74f, 0.22f), controller.Minimize);
        Control(title, "Maximize", 68, new Color(0.25f, 0.78f, 0.36f), controller.ToggleMaximize);
        WallClockSetup.AssignReference(controller, "titleBar", title);
        body = Rect(rect, "Content"); Stretch(body, 0, 48, 0, 0);
        return controller;
    }

    private static void Control(Transform parent, string name, float x, Color color, UnityAction callback)
    {
        Button button = MakeButton(parent, name, "", x, 10, 28, 28, callback, Role.Clear);
        RectTransform circle = Shape(button.transform, "Color", DesktopShape.ShapeKind.Circle, color);
        Place(circle, 6, 6, 16, 16);
    }

    private static void ThemeChoice(Transform parent, string name, float x, bool dark, UnityAction select)
    {
        Button button = MakeButton(parent, name, name, x, 120, 310, 144, select, Role.Sidebar);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(); Place(label.rectTransform, 8, 104, 294, 30);
        RectTransform preview = Shape(button.transform, "Preview", DesktopShape.ShapeKind.RoundedRectangle, dark ? new Color(0.12f, 0.14f, 0.2f) : new Color(0.9f, 0.93f, 0.99f), 8);
        Place(preview, 16, 14, 278, 78);
        RectTransform miniature = Shape(preview, "Window", DesktopShape.ShapeKind.RoundedRectangle, dark ? new Color(0.24f, 0.26f, 0.33f) : Color.white, 5);
        Place(miniature, 60, 16, 160, 48);
    }

    private static RectTransform Rect(Transform parent, string name)
    {
        GameObject obj = WallClockSetup.CreateObject(name, parent.gameObject.scene, typeof(RectTransform));
        Undo.SetTransformParent(obj.transform, parent, "Plasser " + name);
        RectTransform rect = (RectTransform)obj.transform;
        rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
        Place(rect, 0, 0, 1, 1); return rect;
    }

    private static RectTransform Solid(Transform parent, string name, Color color)
    {
        RectTransform rect = Rect(parent, name); Undo.AddComponent<Image>(rect.gameObject).color = color; return rect;
    }

    private static RectTransform Shape(Transform parent, string name, DesktopShape.ShapeKind kind, Color color, float radius = 12)
    {
        RectTransform rect = Rect(parent, name);
        Undo.AddComponent<CanvasRenderer>(rect.gameObject);
        DesktopShape graphic = Undo.AddComponent<DesktopShape>(rect.gameObject);
        SerializedObject serialized = new SerializedObject(graphic);
        serialized.FindProperty("shape").enumValueIndex = (int)kind;
        serialized.FindProperty("cornerRadius").floatValue = radius;
        serialized.ApplyModifiedProperties(); graphic.color = color; graphic.raycastTarget = false;
        return rect;
    }

    private static RectTransform Rounded(Transform parent, string name, Role role, float radius)
    {
        RectTransform rect = Shape(parent, name, DesktopShape.ShapeKind.RoundedRectangle, Color.white, radius);
        Graphic graphic = rect.GetComponent<Graphic>(); graphic.raycastTarget = true; Bind(graphic, role); return rect;
    }

    private static TMP_Text Label(Transform parent, string name, string text, float x, float y, float width, float height, float size, Role? role = null)
    {
        RectTransform rect = Rect(parent, name); Place(rect, x, y, width, height);
        TextMeshProUGUI label = Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        label.font = TMP_Settings.defaultFontAsset; label.text = text; label.fontSize = size; label.raycastTarget = false;
        if (role.HasValue) Bind(label, role.Value); return label;
    }

    private static Button MakeButton(Transform parent, string name, string title, float x, float y, float width, float height, UnityAction callback, Role role)
    {
        RectTransform rect = Rounded(parent, name, role, 9); Place(rect, x, y, width, height);
        DesktopButton button = Undo.AddComponent<DesktopButton>(rect.gameObject);
        button.targetGraphic = rect.GetComponent<Graphic>(); button.navigation = new Navigation { mode = Navigation.Mode.None };
        UnityEventTools.AddPersistentListener(button.onClick, callback);
        TMP_Text label = Label(rect, "Label", title, 6, 6, width - 12, height - 12, 17, role == Role.Accent ? (Role?)null : Role.PrimaryText);
        if (role == Role.Accent) label.color = Color.white;
        label.alignment = TextAlignmentOptions.Center;
        rect.GetComponent<DesktopThemeElement>().Apply(false); return button;
    }

    private static void Bind(Graphic graphic, Role role)
    {
        DesktopThemeElement element = graphic.GetComponent<DesktopThemeElement>();
        if (element == null) element = Undo.AddComponent<DesktopThemeElement>(graphic.gameObject);
        WallClockSetup.AssignReference(element, "target", graphic);
        SerializedObject serialized = new SerializedObject(element); serialized.FindProperty("role").enumValueIndex = (int)role; serialized.ApplyModifiedProperties();
        element.Apply(false);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition3D = new Vector3(x, -y, 0); rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect, float left, float top, float right, float bottom)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
    }

    private static void Bottom(RectTransform rect, Vector2 anchor, Vector2 position)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position;
    }
}
