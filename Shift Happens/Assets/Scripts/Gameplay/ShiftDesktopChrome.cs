using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed partial class ShiftDesktop
{
    private const float TaskbarHeight = 42f;
    private const float TitleHeight = 36f;
    private static readonly Color Alert = new Color32(197, 32, 52, 255);
    private readonly RectTransform root;
    private readonly RectTransform workspace;
    private readonly RectTransform startMenu;
    private readonly RectTransform startButton;
    private readonly RawImage wallpaper;
    private readonly Image barBackground;
    private readonly Image menuBackground;
    private readonly Image systemTray;
    private readonly TextMeshProUGUI clock;
    private readonly TextMeshProUGUI shiftName;
    private readonly List<Button> chromeButtons = new List<Button>();
    private readonly List<TextMeshProUGUI> chromeLabels = new List<TextMeshProUGUI>();
    private readonly List<ShiftDesktopGlyph> chromeGlyphs = new List<ShiftDesktopGlyph>();
    private readonly List<DesktopIcon> icons = new List<DesktopIcon>();
    private readonly List<RaycastResult> pointerHits = new List<RaycastResult>();
    private AppWindow foreground;

    public ShiftDesktop(ShiftSession session, RectTransform parent, bool workstation = false)
    {
        this.session = session;
        apps = workstation ? WorkstationApps : PlayerApps;
        localJobPanel = workstation ? new ShiftJobPanel(session, inApp: true) : null;
        root = ShiftUi.Rect(parent, workstation ? "Shift OS · Arbeidsstasjon" : "Shift OS");
        ShiftUi.Stretch(root);
        root.gameObject.AddComponent<RectMask2D>();
        Image background = ShiftUi.Surface(root, "Skrivebordsbakgrunn", new Color32(31, 49, 65, 255));
        wallpaper = ShiftUi.Rect(background.transform, "Landskap").gameObject.AddComponent<RawImage>();
        ShiftUi.Stretch(wallpaper.rectTransform);
        wallpaper.raycastTarget = false;
        wallpaper.texture = Resources.Load<Texture2D>("ShiftOS/DeskWallpaper");
        wallpaper.enabled = wallpaper.texture != null;
        if (wallpaper.texture != null)
        {
            var fitter = wallpaper.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = (float)wallpaper.texture.width / wallpaper.texture.height;
        }

        workspace = ShiftUi.Rect(root, "Vindusområde");
        ShiftUi.Stretch(workspace, 0f, TaskbarHeight);
        RectTransform taskbar = ShiftUi.Rect(root, "Oppgavelinje");
        BottomStrip(taskbar, TaskbarHeight);
        barBackground = ShiftUi.Surface(taskbar, "Oppgavelinjeflate", Surface);
        TopRule(taskbar, new Color32(128, 155, 177, 115));
        startButton = (RectTransform)ChromeButton(taskbar, "Start", ShiftGlyph.Start,
            () => startMenu.gameObject.SetActive(!startMenu.gameObject.activeSelf)).transform;
        ShiftUi.Place(startButton, Vector2.zero, Vector2.zero, 7f, 4f, 78f, 34f);

        systemTray = ShiftUi.Surface(taskbar, "Systemområde", Surface);
        ShiftUi.Place(systemTray.rectTransform, Vector2.right, Vector2.right, -5f, 4f, workstation ? 230f : 190f, 34f);
        clock = ChromeLabel(systemTray.transform, "Systemklokke", "", 14f, TextAlignmentOptions.MidlineRight);
        ShiftUi.Place(clock.rectTransform, Vector2.right, Vector2.right, -106f, 15f, 68f, 17f);
        shiftName = ChromeLabel(systemTray.transform, workstation ? "Stasjonsnavn" : "Skift", "", 10f, TextAlignmentOptions.MidlineRight);
        ShiftUi.Place(shiftName.rectTransform, Vector2.right, Vector2.right, -106f, 2f, workstation ? 116f : 68f, 14f);
        Button exit = ChromeButton(systemTray.transform, "Forlat PC", ShiftGlyph.Exit, session.LeaveComputer);
        ShiftUi.Place((RectTransform)exit.transform, Vector2.right, Vector2.right, 0f, 0f, 98f, 34f);

        menuBackground = ShiftUi.Surface(root, "Startmeny", Surface);
        startMenu = menuBackground.rectTransform;
        ShiftUi.Place(startMenu, Vector2.zero, Vector2.zero, 7f, TaskbarHeight + 3f, 244f, 91f + 37f * apps.Length);
        TopRule(startMenu, Signal);
        RectTransform menuContent = ShiftUi.Column(startMenu, "Programmer", 4f, 9);
        ShiftUi.Stretch(menuContent);
        var menuTitle = ShiftUi.Label(menuContent, "Startmenytittel", "Shift OS", 15f, Ink, 25f);
        menuTitle.fontStyle = FontStyles.Bold;
        chromeLabels.Add(menuTitle);

        for (int i = 0; i < apps.Length; i++)
        {
            App app = apps[i];
            AppWindow window = BuildWindow(app, i);
            window.JobBadge = BuildIcon(background.transform, app, i, out GameObject icon);
            window.Icon = icon;
            windows.Add(app, window);
            window.TaskbarButton = ChromeButton(taskbar, Name(app), AppGlyph(app), () => Open(app));
            float width = workstation ? 104f : 120f;
            ShiftUi.Place((RectTransform)window.TaskbarButton.transform, Vector2.zero, Vector2.zero,
                95f + (width + 7f) * i, 4f, width, 34f);
            window.TaskbarIndicator = ShiftUi.Surface(window.TaskbarButton.transform, "Åpent program", Signal);
            window.TaskbarIndicator.raycastTarget = false;
            ShiftUi.Place(window.TaskbarIndicator.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), 0f, 0f, 20f, 2f);
            if (app == App.Security)
            {
                incidentCount = ShiftUi.Text(window.TaskbarButton.transform, "Tilgjengelige hendelser", "", 10f, Ink, TextAlignmentOptions.Center);
                ShiftUi.Place(incidentCount.rectTransform, Vector2.one, Vector2.one, -2f, -1f, 14f, 12f);
                chromeLabels.Add(incidentCount);
            }
            var taskCaption = window.TaskbarButton.GetComponentInChildren<TextMeshProUGUI>();
            taskCaption.fontSize = 12f;
            window.StartEntry = ChromeButton(menuContent, Name(app), AppGlyph(app), () => Open(app)).gameObject;
        }
        ChromeButton(menuContent, "Forlat PC", ShiftGlyph.Exit, session.LeaveComputer);
        if (!workstation) BuildSecondaryScreen(background.transform);
        startMenu.gameObject.SetActive(false);
        RefreshTheme();
    }

    public void SetVisible(bool visible)
    {
        root.gameObject.SetActive(visible);
        startMenu.gameObject.SetActive(false);
        if (!visible && localJobPanel == null) session.StopCamera();
        if (!visible) return;
        dirty = true;
        // En ny pultøkt starter på skrivebordet med vinduene lukket.
        if (localJobPanel != null)
        {
            localJobPanel.Clear();
            ResetWindows();
        }
        foreach (DesktopIcon icon in icons) icon.Deselect();
    }

    public void ResetWindows()
    {
        foreach (AppWindow window in windows.Values) window.Window.Close();
        foreground = null;
        page = Page.Home;
        addressDraft = "start";
        browserMessage = "";
        pastPages.Clear();
        selectedTicket = selectedIncident = 0;
        dirty = true;
    }

    public void RefreshTheme()
    {
        wallpaper.color = session.DarkDesktop ? new Color32(185, 197, 213, 255) : Color.white;
        barBackground.color = session.DarkDesktop ? new Color32(22, 27, 35, 246) : new Color32(240, 245, 249, 245);
        menuBackground.color = Surface;
        systemTray.color = Secondary;
        foreach (TextMeshProUGUI text in chromeLabels) text.color = Ink;
        foreach (ShiftDesktopGlyph glyph in chromeGlyphs) glyph.color = Ink;
        foreach (Button button in chromeButtons) ShiftUi.Tint(button, new Color(0f, 0f, 0f, 0f));
        RefreshWindowChrome(TopWindow());
        dirty = true;
    }

    public void Tick()
    {
        if (!root.gameObject.activeSelf) return;
        int minute = session.Minute;
        clock.text = $"{minute / 60:00}:{minute % 60:00}";
        shiftName.text = localJobPanel != null ? session.StationName
            : session.Board.Shift == WorkShift.Day ? "DAGSKIFT" : "NATTSKIFT";
        if (Input.GetMouseButtonDown(0)) FocusPointerWindow();
        AppWindow top = TopWindow();
        if (top != foreground)
        {
            if (localJobPanel != null) session.OpenWorkstationPage(top != null ? WorkstationPageFor(top.App) : (JobPage?)null);
            dirty = true;
        }
        localJobPanel?.Tick();
        if (localJobPanel == null && top?.App != App.Overvåking) session.StopCamera();
        if (!dirty) return;
        dirty = false;
        RefreshWindowChrome(top);
        if (localJobPanel == null)
        {
            RefreshAppAccess();
            RefreshSecondaryScreen();
            int availableTickets = session.Board.Available.Count(job => job.Definition.Shift == WorkShift.Day);
            ticketBadge.text = availableTickets.ToString();
            ticketBadge.transform.parent.gameObject.SetActive(availableTickets > 0);
            int incidents = session.Board.Available.Count(job => job.Definition.Shift == WorkShift.Night);
            incidentCount.text = incidents.ToString();
            incidentCount.gameObject.SetActive(incidents > 0);
        }
        foreach (App app in apps)
            if (windows[app].Window.IsOpen) Render(app);
    }

    private void FocusPointerWindow()
    {
        EventSystem events = EventSystem.current;
        if (events == null) return;
        pointerHits.Clear();
        events.RaycastAll(new PointerEventData(events) { position = Input.mousePosition }, pointerHits);
        if (pointerHits.Count == 0) return;
        Transform hit = pointerHits[0].gameObject.transform;
        var target = hit.GetComponentInParent<DesktopWindow>();
        if (target != null && target.transform.IsChildOf(workspace)) target.BringToFront();
        foreach (DesktopIcon icon in icons) icon.Deselect();
        if (!hit.IsChildOf(startMenu) && !hit.IsChildOf(startButton)) startMenu.gameObject.SetActive(false);
    }

    private AppWindow TopWindow()
    {
        AppWindow top = null;
        foreach (AppWindow window in windows.Values)
        {
            if (!window.Window.gameObject.activeSelf) continue;
            if (top == null || window.Window.transform.GetSiblingIndex() > top.Window.transform.GetSiblingIndex()) top = window;
        }
        return top;
    }

    private void RefreshWindowChrome(AppWindow top)
    {
        foreground = top;
        foreach (AppWindow window in windows.Values)
        {
            bool active = window == top;
            bool hasTask = window.JobBadge != null && IsWorkstationTaskApp(window.App);
            if (window.JobBadge != null) window.JobBadge.SetActive(hasTask);
            window.Frame.color = active ? Signal : Edge;
            window.Title.color = active ? Secondary : Surface;
            window.Scroll.GetComponent<Image>().color = Surface;
            window.TaskbarIndicator.enabled = hasTask || window.Window.IsOpen;
            window.TaskbarIndicator.color = hasTask ? Alert : active ? Signal : Subtle;
            ShiftUi.Tint(window.TaskbarButton, active ? Secondary : ShiftUi.Transparent);
            window.MaximizeIcon.SetGlyph(window.Window.IsMaximized ? ShiftGlyph.Restore : ShiftGlyph.Maximize);
        }
    }

    private static string Name(App app)
    {
        if (app == App.Security) return "Security Center";
        if (app == App.Internet) return "Internett";
        return WorkstationPageFor(app) is JobPage page ? JobFault.PageName(page) : app.ToString();
    }

    private static ShiftGlyph AppGlyph(App app)
    {
        switch (app)
        {
            case App.Tickets: return ShiftGlyph.Ticket;
            case App.Security:
            case App.LocalSecurity: return ShiftGlyph.Shield;
            case App.Internet:
            case App.Network: return ShiftGlyph.Web;
            case App.Account: return ShiftGlyph.Account;
            case App.Programs: return ShiftGlyph.Package;
            case App.Updates: return ShiftGlyph.Update;
            case App.Performance: return ShiftGlyph.Performance;
            case App.Oversikt: return ShiftGlyph.Performance;
            case App.Fjernstyring: return ShiftGlyph.Web;
            case App.Overvåking: return ShiftGlyph.Shield;
            default: return ShiftGlyph.Settings;
        }
    }

    private static Color AppAccent(App app)
    {
        switch (app)
        {
            case App.Tickets: return new Color32(112, 190, 232, 255);
            case App.Security: return new Color32(151, 216, 180, 255);
            case App.Internet: return new Color32(124, 219, 222, 255);
            default: return new Color32(212, 196, 237, 255);
        }
    }

    private GameObject BuildIcon(Transform parent, App app, int index, out GameObject iconObject)
    {
        Image hit = ShiftUi.Surface(parent, Name(app) + " ikon", ShiftUi.Transparent);
        iconObject = hit.gameObject;
        ShiftUi.Place(hit.rectTransform, Vector2.up, Vector2.up, 17f, -20f - 74f * index, 108f, 66f);
        Image selection = ShiftUi.Surface(hit.transform, "Markering", new Color32(158, 219, 236, 74));
        selection.raycastTarget = false;
        selection.enabled = false;
        Image tile = ShiftUi.Surface(hit.transform, "Appikon", new Color32(19, 32, 46, 228));
        ShiftUi.Place(tile.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), 0f, -5f, 39f, 38f);
        tile.raycastTarget = false;
        ShiftUi.Stretch(ShiftDesktopGlyph.Add(tile.transform, AppGlyph(app), AppAccent(app)).rectTransform, 5f, 5f, 5f, 5f);
        var label = ShiftUi.Text(hit.transform, "Appnavn", Name(app), 14f, ShiftUi.Ink, TextAlignmentOptions.Center);
        label.outlineColor = new Color32(9, 15, 24, 255);
        label.outlineWidth = 0.09f;
        ShiftUi.Stretch(label.rectTransform, 0f, 0f, 0f, 44f);
        GameObject jobBadge = null;
        if (app == App.Tickets || localJobPanel != null)
        {
            ShiftDesktopGlyph disc = ShiftDesktopGlyph.Add(hit.transform, ShiftGlyph.Badge, Alert);
            bool tickets = app == App.Tickets;
            disc.name = tickets ? "Ticket-badge" : "Oppgavevarsel";
            ShiftUi.Place(disc.rectTransform, new Vector2(0.5f, 1f), Vector2.one * 0.5f, 20f, -8f, 21f, 21f);
            var count = ShiftUi.Text(disc.transform, tickets ? "Antall tickets" : "Antall oppgaver", tickets ? "" : "1",
                13f, Color.white, TextAlignmentOptions.Center);
            count.fontStyle = FontStyles.Bold;
            ShiftUi.Stretch(count.rectTransform);
            disc.gameObject.SetActive(false);
            if (tickets) ticketBadge = count;
            else jobBadge = disc.gameObject;
        }
        DesktopIcon icon = hit.gameObject.AddComponent<DesktopIcon>();
        icon.SetSelection(selection);
        icon.OpenRequested.AddListener(() => Open(app));
        icons.Add(icon);
        return jobBadge;
    }

    private AppWindow BuildWindow(App app, int index)
    {
        Image frame = ShiftUi.Surface(workspace, Name(app) + " vindu", Edge);
        bool settings = app == App.Settings;
        bool local = localJobPanel != null;
        ShiftUi.Place(frame.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f,
            22f + 18f * index, 5f - 12f * index, local ? 690f : settings ? 460f : 906f,
            local ? 410f : settings ? 240f : 550f);
        DesktopWindow window = frame.gameObject.AddComponent<DesktopWindow>();
        Image titleBar = ShiftUi.Surface(frame.transform, "Tittellinje", Secondary);
        RectTransform titleRect = titleBar.rectTransform;
        titleRect.anchorMin = Vector2.up;
        titleRect.anchorMax = Vector2.one;
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(-2f, TitleHeight);
        titleRect.anchoredPosition = new Vector2(0f, -1f);
        window.SetTitleBar(titleRect);
        ShiftUi.Place(ChromeGlyph(titleRect, AppGlyph(app)).rectTransform, Vector2.up, Vector2.up, 10f, -8f, 20f, 20f);
        var title = ChromeLabel(titleRect, "Navn", Name(app), 14f);
        title.fontStyle = FontStyles.Bold;
        ShiftUi.Stretch(title.rectTransform, 38f, 0f, 113f);
        WindowButton(titleRect, "Minimer", ShiftGlyph.Minimize, -108f, window.Minimize);
        ShiftDesktopGlyph maximize = WindowButton(titleRect, "Maksimer", ShiftGlyph.Maximize, -72f, window.ToggleMaximize);
        WindowButton(titleRect, "Lukk", ShiftGlyph.Close, -36f, window.Close);
        RectTransform content = ShiftUi.Scroll(frame.transform, "Apprulling", out ScrollRect scroll);
        ShiftUi.Stretch(scroll.viewport, 1f, 1f, 1f, TitleHeight + 1f);
        scroll.GetComponent<Image>().color = Surface;
        frame.gameObject.SetActive(false);
        return new AppWindow { App = app, Window = window, Content = content, Scroll = scroll,
            Frame = frame, Title = titleBar, MaximizeIcon = maximize };
    }

    private ShiftDesktopGlyph WindowButton(Transform title, string name, ShiftGlyph glyph, float x, Action action)
    {
        Button button = ShiftUi.Button(title, name, "", ShiftUi.Transparent, Ink, () =>
        {
            action();
            dirty = true;
        }, TitleHeight, 36f);
        ColorBlock colors = button.colors;
        colors.highlightedColor = name == "Lukk" ? new Color32(211, 76, 87, 166) : new Color32(130, 167, 191, 66);
        colors.pressedColor = colors.highlightedColor;
        button.colors = colors;
        var rect = (RectTransform)button.transform;
        ShiftUi.Place(rect, Vector2.one, Vector2.up, x, 0f, 36f, TitleHeight);
        ShiftDesktopGlyph icon = ChromeGlyph(rect, glyph);
        ShiftUi.Stretch(icon.rectTransform, 10f, 10f, 10f, 10f);
        return icon;
    }

    private Button ChromeButton(Transform parent, string name, ShiftGlyph icon, Action action)
    {
        Button button = ShiftUi.Button(parent, name, name, ShiftUi.Transparent, Ink, action, 34f, -1f, 13f);
        chromeButtons.Add(button);
        var label = button.GetComponentInChildren<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.MidlineLeft;
        ShiftUi.Stretch(label.rectTransform, 28f, 0f, 6f, 0f);
        chromeLabels.Add(label);
        ShiftUi.Place(ChromeGlyph(button.transform, icon).rectTransform, new Vector2(0f, 0.5f),
            new Vector2(0f, 0.5f), 7f, 0f, 16f, 16f);
        return button;
    }

    private ShiftDesktopGlyph ChromeGlyph(Transform parent, ShiftGlyph icon)
    {
        ShiftDesktopGlyph glyph = ShiftDesktopGlyph.Add(parent, icon, Ink);
        chromeGlyphs.Add(glyph);
        return glyph;
    }

    private TextMeshProUGUI ChromeLabel(Transform parent, string name, string value, float size,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var label = ShiftUi.Text(parent, name, value, size, Ink, alignment);
        chromeLabels.Add(label);
        return label;
    }

    private static void TopRule(Transform parent, Color color)
    {
        Image edge = ShiftUi.Surface(parent, "Kant", color);
        edge.raycastTarget = false;
        edge.rectTransform.anchorMin = Vector2.up;
        edge.rectTransform.offsetMin = new Vector2(0f, -1f);
        edge.rectTransform.offsetMax = Vector2.zero;
    }

    private static void BottomStrip(RectTransform rect, float height)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.right;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(0f, height);
    }

    private void Open(App app)
    {
        if (!AppAvailable(app)) return;
        startMenu.gameObject.SetActive(false);
        windows[app].Window.Open();
        foreach (DesktopIcon icon in icons) icon.Deselect();
        dirty = true;
    }
}
