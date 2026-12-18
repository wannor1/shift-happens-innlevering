using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class ShiftInterface
{
    private const float SlotSize = 76f;
    private const float SlotGap = 6f;
    private const float ToolbarBottom = 18f;
    private const float HudPaddingX = 7f;
    private const float HudPaddingY = 3f;
    private static readonly Color HudFill = new Color32(25, 27, 30, 215);
    private static readonly Color HudSelectedFill = new Color32(47, 51, 56, 240);
    private static readonly Color HudText = new Color32(242, 241, 238, 255);
    private static readonly Color HudSecondaryText = new Color32(208, 212, 216, 255);
    private static readonly Color HudSelection = new Color32(165, 199, 213, 255);

    private readonly ShiftSession session;
    private readonly RectTransform root;
    private readonly RectTransform hud;
    private readonly RectTransform ticketCard;
    private readonly TextMeshProUGUI ticketTitle;
    private readonly TextMeshProUGUI ticket;
    private readonly TextMeshProUGUI balance;
    private readonly TextMeshProUGUI[] slotNames = new TextMeshProUGUI[ShiftEquipment.SlotCount];
    private readonly Image[] slotFaces = new Image[ShiftEquipment.SlotCount];
    private readonly Image[] slotIndicators = new Image[ShiftEquipment.SlotCount];
    private readonly TextMeshProUGUI prompt;
    private readonly TextMeshProUGUI notice;
    private readonly Image noticeBackground;
    private readonly Outline noticeFrame;
    private readonly RectTransform modal;
    private readonly ShiftDesktop desktop;
    private readonly ShiftDesktop workstation;
    private readonly ShiftJobPanel jobPanel;
    private readonly ShiftPhone phone;
    private bool dirty = true;

    public ShiftInterface(ShiftSession session)
    {
        this.session = session;
        root = ShiftUi.Rect(null, "Shift Happens UI");
        SceneForCanvas(session, root);
        Canvas canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        CanvasScaler scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1366f, 768f);
        scaler.matchWidthOrHeight = 0.5f;
        root.gameObject.AddComponent<GraphicRaycaster>();

        hud = ShiftUi.Rect(root, "Gameplay HUD");
        ShiftUi.Stretch(hud);
        Image ticketSurface = HudPlate(hud, "Aktiv ticket");
        ticketCard = ticketSurface.rectTransform;
        ShiftUi.Place(ticketCard, Vector2.up, Vector2.up, 22f, -22f, 0f, 0f);
        ticketTitle = ShiftUi.Text(ticketCard, "Oppgavetittel", "", 17f, HudText);
        ticketTitle.fontStyle = FontStyles.Bold;
        ticket = ShiftUi.Text(ticketCard, "Sted og delmål", "", 14f, HudSecondaryText);
        Image wallet = HudPlate(hud, "Saldoområde");
        ShiftUi.Place(wallet.rectTransform, Vector2.one, Vector2.one, -22f, -22f, 0f, 0f);
        balance = ShiftUi.Text(wallet.transform, "Saldo", "", 17f, HudText, TextAlignmentOptions.Center);
        balance.fontStyle = FontStyles.Bold;

        var crosshair = ShiftUi.Surface(hud, "Siktepunkt", new Color32(235, 246, 255, 200));
        crosshair.raycastTarget = false;
        ShiftUi.Place(crosshair.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, 0f, 0f, 4f, 4f);
        Image interaction = HudPlate(hud, "Interaksjon");
        Vector2 bottom = new Vector2(0.5f, 0f);
        ShiftUi.Place(interaction.rectTransform, bottom, bottom, 0f, ToolbarBottom + SlotSize + 12f, 0f, 0f);
        prompt = ShiftUi.Text(interaction.transform, "Handling", "", 15f, HudText, TextAlignmentOptions.Center);
        BuildToolbar();
        modal = ShiftUi.Rect(root, "Spillmenyer");
        ShiftUi.Stretch(modal);
        desktop = new ShiftDesktop(session, root);
        workstation = new ShiftDesktop(session, root, workstation: true);
        jobPanel = new ShiftJobPanel(session);
        phone = new ShiftPhone(session, BuildModal);
        noticeBackground = ShiftUi.Surface(root, "Varsel", ShiftUiSkin.Paper);
        noticeBackground.raycastTarget = false;
        noticeFrame = ShiftUiSkin.Frame(noticeBackground);
        ShiftUi.Place(noticeBackground.rectTransform, Vector2.one, Vector2.one, -28f, -62f, 310f, 38f);
        notice = ShiftUi.Text(noticeBackground.transform, "Varseltekst", "", 14f, ShiftUiSkin.Ink);
        ShiftUi.Stretch(notice.rectTransform, 12f, 0f, 12f);
    }

    private static void SceneForCanvas(ShiftSession session, RectTransform rect)
    {
        if (rect.gameObject.scene != session.gameObject.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(rect.gameObject, session.gameObject.scene);
    }

    public void Show(ShiftSession.Screen screen)
    {
        hud.gameObject.SetActive(screen == ShiftSession.Screen.Play);
        desktop.SetVisible(screen == ShiftSession.Screen.Computer);
        workstation.SetVisible(screen == ShiftSession.Screen.Workstation);
        bool computer = screen == ShiftSession.Screen.Computer || screen == ShiftSession.Screen.Workstation;
        bool playing = screen == ShiftSession.Screen.Play;
        noticeBackground.color = computer ? new Color32(13, 23, 33, 221)
            : playing ? HudFill : new Color32(255, 255, 255, 240);
        noticeFrame.enabled = !computer && !playing;
        notice.color = computer ? ShiftUi.Ink : playing ? HudText : ShiftUiSkin.Ink;
        notice.fontSize = computer ? 15f : 14f;
        Vector2 noticeAnchor = computer ? Vector2.right : Vector2.one;
        if (playing)
        {
            ShiftUi.Place(noticeBackground.rectTransform, Vector2.one, Vector2.one, -28f, -62f, 0f, 0f);
            FitHudPlate(notice, 286f);
        }
        else
        {
            ShiftUi.Place(noticeBackground.rectTransform, noticeAnchor, noticeAnchor,
                -28f, computer ? 55f : -62f, 310f, 38f);
            ShiftUi.Stretch(notice.rectTransform, 12f, 0f, 12f);
        }
        modal.gameObject.SetActive(screen != ShiftSession.Screen.Play && !computer);
        dirty = true;
        if (modal.gameObject.activeSelf) BuildModal();
    }

    public void Invalidate()
    {
        dirty = true;
        desktop.Invalidate();
        workstation.Invalidate();
    }

    public void ResetWindows()
    {
        desktop.ResetWindows();
        workstation.ResetWindows();
    }

    public void RefreshTheme()
    {
        desktop.RefreshTheme();
        workstation.RefreshTheme();
    }

    public void Tick(string context)
    {
        if (dirty)
        {
            dirty = false;
            RefreshHud();
            if (session.Current == ShiftSession.Screen.Equipment || session.Current == ShiftSession.Screen.Phone) BuildModal();
        }

        if (prompt.text != context)
        {
            prompt.text = context;
            if (context.Length > 0) FitHudPlate(prompt, 308f);
        }
        prompt.transform.parent.gameObject.SetActive(context.Length > 0);
        if (notice.text != session.Notice)
        {
            notice.text = session.Notice;
            if (session.Current == ShiftSession.Screen.Play && notice.text.Length > 0) FitHudPlate(notice, 286f);
        }
        notice.transform.parent.gameObject.SetActive(notice.text.Length > 0
            && (session.Current == ShiftSession.Screen.Play || session.Current == ShiftSession.Screen.Computer
                || session.Current == ShiftSession.Screen.Equipment || session.Current == ShiftSession.Screen.Workstation
                || session.Current == ShiftSession.Screen.Phone));
        jobPanel.Tick();
        desktop.Tick();
        workstation.Tick();
        if (session.Current == ShiftSession.Screen.Phone) phone.Tick();
    }

    public void Dispose()
    {
        if (root != null) UnityEngine.Object.Destroy(root.gameObject);
    }

    private static Image HudPlate(Transform parent, string name)
    {
        Image image = ShiftUi.Surface(parent, name, HudFill);
        image.raycastTarget = false;
        return image;
    }

    // Tilpasser bakgrunnen til teksten og lar lange linjer brytes ved maksbredden.
    private static void FitHudPlate(TextMeshProUGUI text, float maxTextWidth, TextMeshProUGUI heading = null)
    {
        float width = text.GetPreferredValues(text.text).x;
        if (heading != null) width = Mathf.Max(width, heading.GetPreferredValues(heading.text).x);
        width = Mathf.Min(Mathf.Ceil(width) + 1f, maxTextWidth);

        float headingSpace = 0f;
        if (heading != null)
        {
            float height = Mathf.Ceil(heading.GetPreferredValues(heading.text, width, Mathf.Infinity).y);
            ShiftUi.Place(heading.rectTransform, Vector2.up, Vector2.up, HudPaddingX, -HudPaddingY, width, height);
            headingSpace = height + 1f;
        }

        float textHeight = Mathf.Ceil(text.GetPreferredValues(text.text, width, Mathf.Infinity).y);
        ShiftUi.Stretch(text.rectTransform, HudPaddingX, HudPaddingY, HudPaddingX, HudPaddingY + headingSpace);
        var plate = (RectTransform)text.transform.parent;
        plate.sizeDelta = new Vector2(width + 2f * HudPaddingX, textHeight + headingSpace + 2f * HudPaddingY);
    }

    private void BuildToolbar()
    {
        // Samme mål for bredde og høyde holder plassene kvadratiske når HUD-en skaleres.
        RectTransform toolbar = ShiftUi.Rect(hud, "Hurtigfelt");
        Vector2 bottom = new Vector2(0.5f, 0f);
        float width = ShiftEquipment.SlotCount * (SlotSize + SlotGap) - SlotGap;
        ShiftUi.Place(toolbar, bottom, bottom, 0f, ToolbarBottom, width, SlotSize);
        for (int slot = 0; slot < ShiftEquipment.SlotCount; slot++)
        {
            Image face = slotFaces[slot] = HudPlate(toolbar, $"Plass {slot + 1}");
            ShiftUi.Place(face.rectTransform, Vector2.zero, Vector2.zero, slot * (SlotSize + SlotGap), 0f, SlotSize, SlotSize);
            Image mark = slotIndicators[slot] = ShiftUi.Surface(face.transform, "Valgmarkør", HudSelection);
            mark.raycastTarget = false;
            mark.rectTransform.anchorMin = Vector2.up;
            mark.rectTransform.anchorMax = Vector2.one;
            mark.rectTransform.offsetMin = new Vector2(0f, -2f);
            mark.rectTransform.offsetMax = Vector2.zero;
            var number = ShiftUi.Text(face.transform, "Tast", (slot + 1).ToString(), 12f, HudSecondaryText);
            ShiftUi.Place(number.rectTransform, Vector2.up, Vector2.up, 7f, -5f, 18f, 16f);
            var item = slotNames[slot] = ShiftUi.Text(face.transform, "Gjenstand", "", 12f, HudText, TextAlignmentOptions.Center);
            item.enableAutoSizing = true;
            item.fontSizeMin = 9.5f;
            item.fontSizeMax = 12f;
            item.textWrappingMode = TextWrappingModes.NoWrap;
            ShiftUi.Stretch(item.rectTransform, 3f, 6f, 3f, 21f);
        }
    }

    public void RefreshToolbar()
    {
        for (int slot = 0; slot < ShiftEquipment.SlotCount; slot++)
        {
            Supply item = session.Equipment.ItemAt(slot);
            SupplyProduct product = ShiftEquipment.Find(item);
            bool selected = slot == session.SelectedSlot;
            slotFaces[slot].color = selected ? HudSelectedFill : HudFill;
            slotIndicators[slot].enabled = selected;
            slotNames[slot].text = product == null ? "" : product.Permanent
                ? product.Name : $"{product.Name}\n×{session.Equipment.Carried(item)}";
        }
    }

    private void RefreshHud()
    {
        var job = session.Board.Active;
        ticketCard.gameObject.SetActive(job != null);
        if (job != null)
        {
            string goal = session.Board.NextObjective();
            ticketTitle.text = job.Definition.Title;
            ticket.text = goal == "Gå til " + job.Target.Location ? goal : job.Target.Location + "\n" + goal;
            FitHudPlate(ticket, 316f, ticketTitle);
        }
        balance.text = session.Equipment.Balance + " kr";
        FitHudPlate(balance, 120f);
        RefreshToolbar();
    }

    private void BuildModal()
    {
        ShiftUi.Clear(modal);
        jobPanel.Clear();
        if (session.Current == ShiftSession.Screen.Equipment
            && session.OpenedTarget != null && session.OpenedTarget.Point != EquipmentPoint.Storage)
        {
            jobPanel.Build(modal);
            return;
        }
        var shade = ShiftUi.Surface(modal, "Bakgrunn", session.Current == ShiftSession.Screen.Equipment
            ? new Color32(29, 35, 40, 43) : new Color32(29, 35, 40, 123));
        if (session.Current == ShiftSession.Screen.Equipment)
        {
            BuildStorage(shade.transform);
            return;
        }
        if (session.Current == ShiftSession.Screen.Phone)
        {
            phone.Build(shade.transform);
            return;
        }

        Image card = ShiftUi.Surface(shade.transform, "Meny", ShiftUiSkin.Panel);
        ShiftUiSkin.Frame(card);
        ShiftUi.Place(card.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, 0f, 0f, 365f,
            session.Current == ShiftSession.Screen.Main ? 279f : 220f);
        string title = session.Current == ShiftSession.Screen.Main ? "Shift Happens"
            : session.Current == ShiftSession.Screen.Pause ? "Pause"
            : session.Current == ShiftSession.Screen.ConfirmNew ? "Nytt spill" : "Innstillinger";
        ShiftUiSkin.TitleBar(card.transform, title);
        RectTransform column = ShiftUi.Column(card.transform, "Menyvalg", 9f, 17);
        ShiftUi.Stretch(column, 3f, 3f, 3f, 35f);
        switch (session.Current)
        {
            case ShiftSession.Screen.Main:
                MenuButton(column, "Fortsett", session.ContinueGame, true).interactable = session.CanContinue;
                MenuButton(column, "Nytt spill", session.NewGame);
                MenuButton(column, "Innstillinger", () => session.SetScreen(ShiftSession.Screen.MainSettings));
                MenuButton(column, "Avslutt", session.Quit);
                if (session.SaveMessage.Length > 0)
                    ShiftUi.Label(column, "Lagringsstatus", session.SaveMessage, 13f, ShiftUiSkin.Muted, 18f);
                break;
            case ShiftSession.Screen.ConfirmNew:
                ShiftUi.Label(column, "Bekreftelse", "Nytt spill erstatter lagret fremgang.", 15f, ShiftUiSkin.Ink, 36f);
                MenuButton(column, "Start nytt spill", session.ConfirmNewGame, true);
                MenuButton(column, "Avbryt", () => session.SetScreen(ShiftSession.Screen.Main));
                break;
            case ShiftSession.Screen.Pause:
                MenuButton(column, "Fortsett", () => session.SetScreen(ShiftSession.Screen.Play), true);
                MenuButton(column, "Innstillinger", () => session.SetScreen(ShiftSession.Screen.PauseSettings));
                MenuButton(column, "Tilbake til hovedmeny", session.ReturnToMain);
                if (session.SaveMessage == "Kunne ikke lagre spillet.")
                    ShiftUi.Label(column, "Lagringsstatus", session.SaveMessage, 13f, ShiftUiSkin.Muted, 18f);
                break;
            default:
                BuildSensitivity(column);
                MenuButton(column, "Tilbake", () => session.SetScreen(session.Current == ShiftSession.Screen.MainSettings
                    ? ShiftSession.Screen.Main : ShiftSession.Screen.Pause));
                break;
        }
    }

    private void BuildSensitivity(Transform parent)
    {
        var label = ShiftUi.Label(parent, "Musefølsomhet", "Musefølsomhet  " + session.Sensitivity.ToString("0.00"), 15f, ShiftUiSkin.Ink, 28f);
        RectTransform sliderRect = ShiftUi.Rect(parent, "Følsomhetsglider");
        ShiftUi.Size(sliderRect.gameObject, 42f);
        Image track = ShiftUi.Surface(sliderRect, "Spor", ShiftUiSkin.Paper);
        ShiftUiSkin.Frame(track);
        ShiftUi.Stretch(track.rectTransform, 10f, 16f, 10f, 16f);
        RectTransform area = ShiftUi.Rect(sliderRect, "Glideområde");
        ShiftUi.Stretch(area, 10f, 5f, 10f, 5f);
        Image handle = ShiftUi.Surface(area, "Håndtak", ShiftUiSkin.Selection);
        ShiftUiSkin.Frame(handle);
        handle.rectTransform.sizeDelta = new Vector2(20f, 0f);
        Slider slider = sliderRect.gameObject.AddComponent<Slider>();
        slider.targetGraphic = handle;
        slider.handleRect = handle.rectTransform;
        slider.minValue = 0.25f;
        slider.maxValue = 6f;
        slider.value = session.Sensitivity;
        slider.onValueChanged.AddListener(value =>
        {
            session.SetSensitivity(value);
            label.text = "Musefølsomhet  " + value.ToString("0.00");
        });
    }

    private void BuildStorage(Transform parent)
    {
        if (session.OpenedTarget == null) return;
        Image card = ShiftUi.Surface(parent, "Utstyr", ShiftUiSkin.Panel);
        ShiftUiSkin.Frame(card);
        card.rectTransform.anchorMin = new Vector2(0.23f, 0.16f);
        card.rectTransform.anchorMax = new Vector2(0.77f, 0.84f);
        card.rectTransform.offsetMin = card.rectTransform.offsetMax = Vector2.zero;
        string location = session.GetJobTarget(session.OpenedTarget).Location;
        ShiftUiSkin.TitleBar(card.transform, location);
        RectTransform content = ShiftUi.Scroll(card.transform, "Utstyrsrulling", out ScrollRect scroll);
        ShiftUi.Stretch(scroll.viewport, 3f, 3f, 3f, 35f);
        ShiftEquipment equipment = session.Equipment;
        ShiftUi.Label(content, "Lagerkapasitet", $"Forbruksvarer  {equipment.Stored}/{equipment.Capacity}  ·  Returplass {equipment.Reserved}",
            15f, ShiftUiSkin.Muted, 26f);
        foreach (SupplyProduct product in ShiftEquipment.Products)
        {
            int stored = session.Equipment.AtStorage(product.Item);
            int carried = session.Equipment.Carried(product.Item);
            if (stored == 0 && carried == 0) continue;
            RectTransform row = ShiftUi.Row(content, product.Name, 34f);
            var label = ShiftUi.Label(row, "Lager", $"{product.Name}  ·  {stored} på lager", 15f, ShiftUiSkin.Ink, 34f);
            label.GetComponent<LayoutElement>().flexibleWidth = 1f;
            ShiftUi.Button(row, "Legg tilbake", carried > 0 ? $"Legg tilbake ({carried})" : "Legg tilbake",
                ShiftUiSkin.Control, ShiftUiSkin.Ink, () => session.Store(product.Item), 34f, 135f, 14f).interactable = carried > 0;
            ShiftUi.Button(row, "Hent", "Hent", ShiftUiSkin.Selection, ShiftUiSkin.Ink,
                () => session.Take(product.Item), 34f, 66f, 14f).interactable = session.Equipment.CanTake(product.Item);
        }
        if (AllSlotsUsed())
            ShiftUi.Label(content, "Plass", "Legg tilbake utstyr for å frigjøre en plass.", 14f, ShiftUiSkin.Muted, 25f);
        MenuButton(content, "Lukk · Esc", () => session.SetScreen(ShiftSession.Screen.Play));
    }

    private bool AllSlotsUsed()
    {
        for (int slot = 0; slot < ShiftEquipment.SlotCount; slot++)
            if (session.Equipment.ItemAt(slot) == Supply.None) return false;
        return true;
    }

    private static Button MenuButton(Transform parent, string label, Action action, bool primary = false)
        => ShiftUi.Button(parent, label, label, primary ? ShiftUiSkin.Selection : ShiftUiSkin.Control, ShiftUiSkin.Ink, action, 38f);
}
