using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class ShiftDesktop
{
    private enum App { Tickets, Internet, Security, Settings, Account, Programs, Updates, Performance, Network, LocalSecurity, Oversikt, Fjernstyring, Overvåking }
    private enum Page { Home, Shop, Help }

    private sealed class AppWindow
    {
        public App App;
        public DesktopWindow Window;
        public RectTransform Content;
        public ScrollRect Scroll;
        public Image Frame;
        public Image Title;
        public Button TaskbarButton;
        public Image TaskbarIndicator;
        public ShiftDesktopGlyph MaximizeIcon;
        public GameObject JobBadge;
        public GameObject Icon;
        public GameObject StartEntry;
    }

    private static readonly App[] PlayerApps = { App.Tickets, App.Internet, App.Security, App.Settings, App.Oversikt, App.Fjernstyring, App.Overvåking };
    private readonly App[] apps;
    private readonly ShiftJobPanel localJobPanel;
    private readonly ShiftSession session;
    private readonly Dictionary<App, AppWindow> windows = new Dictionary<App, AppWindow>();
    private readonly Stack<Page> pastPages = new Stack<Page>();
    private Page page;
    private string browserMessage = "";
    private string addressDraft = "start";
    private bool scrollBrowserToTop;
    private int selectedTicket;
    private int selectedIncident;
    private TextMeshProUGUI ticketBadge;
    private TextMeshProUGUI incidentCount;
    private bool dirty = true;

    private Color Surface => session.DarkDesktop ? new Color32(26, 32, 42, 255) : new Color32(245, 247, 250, 255);
    private Color Ink => session.DarkDesktop ? new Color32(233, 240, 247, 255) : new Color32(29, 42, 57, 255);
    private Color Secondary => session.DarkDesktop ? new Color32(41, 49, 62, 255) : new Color32(229, 235, 242, 255);
    private Color Paper => session.DarkDesktop ? new Color32(33, 40, 51, 255) : Color.white;
    private Color Subtle => session.DarkDesktop ? new Color32(164, 180, 198, 255) : new Color32(76, 94, 115, 255);
    private Color Edge => session.DarkDesktop ? new Color32(68, 83, 101, 255) : new Color32(190, 202, 217, 255);
    private static readonly Color Signal = new Color32(105, 196, 206, 255);

    public void Invalidate() => dirty = true;

    private void Render(App app)
    {
        AppWindow window = windows[app];
        if (!window.Window.gameObject.activeSelf) return;
        float scrollPosition = app == App.Internet && scrollBrowserToTop ? 1f : window.Scroll.verticalNormalizedPosition;
        ShiftUi.Clear(window.Content);
        switch (app)
        {
            case App.Tickets: RenderJobs(window.Content, WorkShift.Day); break;
            case App.Security: RenderJobs(window.Content, WorkShift.Night); break;
            case App.Internet:
                RenderInternet(window.Content);
                scrollBrowserToTop = false;
                break;
            case App.Settings: RenderSettings(window.Content); break;
            case App.Oversikt: RenderOverview(window.Content); break;
            case App.Fjernstyring: RenderRemote(window.Content); break;
            case App.Overvåking: RenderMonitoring(window.Content); break;
            default: RenderWorkstationApp(window.Content, app); break;
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(window.Content);
        window.Scroll.verticalNormalizedPosition = Mathf.Clamp01(scrollPosition);
    }

    private void RenderJobs(Transform parent, WorkShift shift)
    {
        bool security = shift == WorkShift.Night;
        ShiftJob active = session.Board.Active;
        ShiftJob activeHere = active?.Definition.Shift == shift ? active : null;
        ShiftJob[] offers = session.Board.Available.Where(job => job.Definition.Shift == shift).ToArray();
        int selected = security ? selectedIncident : selectedTicket;
        ShiftJob detail = Array.Find(offers, job => job.Number == selected) ?? activeHere ?? offers.FirstOrDefault();
        if (security && session.Equipment.Owns(Supply.SecuritySoftware))
            Caption(parent, "Sikkerhetsprogram aktivt · Første sjekk gjøres på lokale PC-varsler");

        // Oppgavelista og detaljene får hvert sitt felt i samme vindu.
        RectTransform split = ShiftUi.Rect(parent, "Oppgaveliste og detaljer");
        var columns = split.gameObject.AddComponent<HorizontalLayoutGroup>();
        columns.spacing = 12f;
        columns.childControlWidth = columns.childControlHeight = true;
        columns.childForceExpandWidth = false;
        columns.childForceExpandHeight = true;
        RectTransform list = AppPanel(split, "Oppgaveliste");
        var listSize = list.gameObject.AddComponent<LayoutElement>();
        listSize.minWidth = 178f;
        listSize.preferredWidth = 260f;
        listSize.flexibleWidth = 0f;
        RectTransform details = AppPanel(split, "Oppgavedetaljer");
        var detailSize = details.gameObject.AddComponent<LayoutElement>();
        detailSize.minWidth = 160f;
        detailSize.preferredWidth = 160f;
        detailSize.flexibleWidth = 1f;

        if (activeHere != null)
        {
            Caption(list, security ? "Aktiv hendelse" : "Aktiv ticket");
            AppButton(list, activeHere.Definition.Title, () => SelectJob(security, activeHere.Number), detail == activeHere);
        }
        Caption(list, security ? "Tilgjengelige hendelser" : "Tilgjengelige tickets");
        if (offers.Length == 0) Line(list, "Ingen tilgjengelige.");
        foreach (ShiftJob job in offers)
            AppButton(list, job.Definition.Title, () => SelectJob(security, job.Number), job == detail);

        if (detail == null) Line(details, security && session.Board.Shift == WorkShift.Day
            ? "Hendelser blir tilgjengelige på nattskiftet." : "Venter på nye oppgaver.");
        else RenderJobDetail(details, detail, active);

        var history = session.Board.History.Where(job => job.Definition.Shift == shift).Reverse().ToArray();
        Caption(parent, "Historikk");
        if (history.Length == 0) Line(parent, "Ingen fullførte.");
        foreach (ShiftJob job in history)
            Line(parent, $"#{job.Number:000}   {job.Definition.Title}   ·   {job.Reward} kr");
    }

    private void SelectJob(bool security, int number)
    {
        if (security) selectedIncident = number;
        else selectedTicket = number;
        dirty = true;
    }

    private void RenderJobDetail(Transform parent, ShiftJob job, ShiftJob active)
    {
        Caption(parent, $"#{job.Number:000}");
        Heading(parent, job.Definition.Title);
        Line(parent, job.Diagnosed ? job.Fault.Clue : job.Definition.Description, 38f);
        DetailValue(parent, "Sted", job.Target.Location);
        DetailValue(parent, "Belønning", $"{job.Reward} kr");
        DetailValue(parent, "Status", Phase(job.Phase));
        if (job == active)
        {
            DetailValue(parent, "Delmål", $"{job.StepIndex + 1} av {job.Fault.Steps.Count}");
            DetailValue(parent, "Neste", session.Board.NextObjective());
            AppButton(parent, "Gå til oppgaven", () => session.SetScreen(ShiftSession.Screen.Play), true, 150f);
        }
        else
        {
            AppButton(parent, "Aksepter oppgaven", () => session.AcceptJob(job.Number), true, 150f)
                .interactable = active == null;
            if (active != null) Line(parent, "Fullfør den aktive oppgaven først.");
        }
    }

    private void DetailValue(Transform parent, string label, string value)
    {
        var row = ShiftUi.Row(parent, label, 23f);
        ShiftUi.Label(row, label, label, 13f, Subtle, 23f).GetComponent<LayoutElement>().preferredWidth = 82f;
        ShiftUi.Label(row, "Verdi", value, 14f, Ink, 23f).GetComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static string Phase(JobPhase phase)
    {
        switch (phase)
        {
            case JobPhase.Accepted: return "Akseptert";
            case JobPhase.Investigating: return "Under undersøkelse";
            case JobPhase.Ready: return "Klar for neste steg";
            case JobPhase.Working: return "Under arbeid";
            case JobPhase.Completed: return "Fullført";
            default: return "Tilgjengelig";
        }
    }

    private void RenderInternet(Transform parent)
    {
        var row = ShiftUi.Row(parent, "Adresse", 34f, 6f);
        AppButton(row, "Tilbake", Back, false, 66f).interactable = pastPages.Count > 0;
        Image field = ShiftUi.Surface(row, "Adressefelt", Paper);
        ShiftUi.Size(field.gameObject, 34f, 220f).flexibleWidth = 1f;
        RectTransform textArea = ShiftUi.Rect(field.transform, "Skriveområde");
        ShiftUi.Stretch(textArea, 10f, 4f, 10f, 4f);
        textArea.gameObject.AddComponent<RectMask2D>();
        var inputText = ShiftUi.Text(textArea, "Adresse", "", 14f, Ink);
        inputText.textWrappingMode = TextWrappingModes.NoWrap;
        ShiftUi.Stretch(inputText.rectTransform);
        TMP_InputField input = field.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = textArea;
        input.textComponent = inputText;
        input.text = addressDraft;
        input.onValueChanged.AddListener(value => addressDraft = value);
        input.onSubmit.AddListener(NavigateAddress);
        AppButton(row, "Gå", () => NavigateAddress(input.text), true, 44f);
        if (browserMessage.Length > 0) Line(parent, browserMessage, 40f);
        switch (page)
        {
            case Page.Shop: RenderShop(parent); break;
            case Page.Help: RenderHelp(parent); break;
            default:
                var start = AppPanel(parent, "Startside");
                Heading(start, "Startside");
                var shortcuts = ShiftUi.Row(start, "Bokmerker", 37f);
                AppButton(shortcuts, "TechStore", () => Navigate(Page.Shop), true, 160f);
                AppButton(shortcuts, "IT Help", () => Navigate(Page.Help), false, 160f);
                break;
        }
    }

    private void RenderShop(Transform parent)
    {
        var header = ShiftUi.Row(parent, "Butikkoversikt", 38f);
        ShiftUi.Label(header, "Butikknavn", "TechStore", 23f, Ink, 38f).fontStyle = FontStyles.Bold;
        var wallet = ShiftUi.Label(header, "Saldo", $"{session.Equipment.Balance} kr", 16f, Ink, 38f, TextAlignmentOptions.MidlineRight);
        wallet.GetComponent<LayoutElement>().flexibleWidth = 1f;
        foreach (var category in ShiftEquipment.Products.GroupBy(product => product.Category).OrderBy(group => group.Key))
        {
            RectTransform products = AppPanel(parent, category.Key.ToString(), 4f);
            Caption(products, category.Key.ToString());
            foreach (SupplyProduct product in category) RenderProduct(products, product);
        }
    }

    private void RenderProduct(Transform parent, SupplyProduct product)
    {
        var row = ShiftUi.Row(parent, product.Name, 40f, 12f);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.childForceExpandHeight = false;
        layout.childAlignment = TextAnchor.MiddleLeft;
        Image icon = ShiftUi.Surface(row, "Produktikon", Secondary);
        ShiftUi.Size(icon.gameObject, 36f, 34f);
        ShiftUi.Stretch(ShiftDesktopGlyph.Add(icon.transform, ShiftGlyph.Package, Ink).rectTransform, 6f, 6f, 6f, 6f);
        RectTransform description = ShiftUi.Column(row, "Produkt", 0f);
        description.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        ShiftUi.Label(description, "Produktnavn", product.Name, 15f, Ink, 21f).fontStyle = FontStyles.Bold;
        ShiftUi.Label(description, "Bruk", product.Description, 13f, Subtle, 18f);
        var price = ShiftUi.Label(row, "Pris", product.Price + " kr", 15f, Ink, 34f, TextAlignmentOptions.MidlineRight);
        price.fontStyle = FontStyles.Bold;
        price.GetComponent<LayoutElement>().preferredWidth = 65f;
        bool owned = product.Permanent && session.Equipment.Owns(product.Item);
        bool locked = session.Progress.Level < product.Level;
        Button buy = AppButton(row, owned ? "Eier" : locked ? "Nivå " + product.Level : "Kjøp",
            () => session.Buy(product.Item), true, 76f);
        buy.interactable = !owned && !locked;
    }

    private void RenderHelp(Transform parent)
    {
        Heading(parent, "IT Help");
        var help = AppPanel(parent, "Hjelpeemner");
        Caption(help, "Strøm og skjerm");
        Line(help, "Sjekk strøm, signalkabel og valgt skjerminngang.", 34f);
        Caption(help, "Printer");
        Line(help, "Sjekk papir, toner, papirbane, strøm og nettverk.", 34f);
        Caption(help, "Nettverk");
        Line(help, "Sjekk kabel og portstatus. Nettverkstesteren gir et ekstra spor.", 34f);
        Caption(help, "Programmer og sikkerhetsvarsler");
        Line(help, "Les bestillingen eller varselet før du velger tiltak.", 34f);
    }

    private void RenderSettings(Transform parent)
    {
        var settings = AppPanel(parent, "Systemtema");
        Heading(settings, "Systemtema");
        var themes = ShiftUi.Row(settings, "Temavalg", 34f);
        AppButton(themes, "Light", () => session.SetTheme(false), !session.DarkDesktop, 110f);
        AppButton(themes, "Dark", () => session.SetTheme(true), session.DarkDesktop, 110f);
    }

    private void NavigateAddress(string address)
    {
        switch (address.Trim().TrimEnd('/').ToLowerInvariant())
        {
            case "start":
            case "home": Navigate(Page.Home); break;
            case "techstore":
            case "techstore.spill": Navigate(Page.Shop); break;
            case "it help":
            case "ithelp":
            case "ithelp.spill": Navigate(Page.Help); break;
            default:
                browserMessage = "Siden finnes ikke. Prøv start, techstore eller ithelp.";
                dirty = true;
                break;
        }
    }

    private void Navigate(Page next)
    {
        if (next != page)
        {
            pastPages.Push(page);
            if (pastPages.Count > 24)
            {
                Page previous = pastPages.Pop();
                pastPages.Clear();
                pastPages.Push(previous);
            }
            page = next;
        }
        addressDraft = PageAddress();
        scrollBrowserToTop = true;
        browserMessage = "";
        dirty = true;
    }

    private void Back()
    {
        if (pastPages.Count > 0) page = pastPages.Pop();
        addressDraft = PageAddress();
        scrollBrowserToTop = true;
        browserMessage = "";
        dirty = true;
    }

    private string PageAddress() => page == Page.Shop ? "techstore" : page == Page.Help ? "ithelp" : "start";

    private void Heading(Transform parent, string text)
        => ShiftUi.Label(parent, "Overskrift", text, 23f, Ink, 38f).fontStyle = FontStyles.Bold;

    private void Caption(Transform parent, string text)
        => ShiftUi.Label(parent, "Seksjon", text, 13f, Subtle, 23f).fontStyle = FontStyles.Bold;

    private RectTransform AppPanel(Transform parent, string name, float gap = 6f)
    {
        var panel = ShiftUi.Column(parent, name, gap, 14);
        Image background = panel.gameObject.AddComponent<Image>();
        background.color = Paper;
        background.raycastTarget = false;
        return panel;
    }

    private void Line(Transform parent, string text, float height = 26f)
        => ShiftUi.Label(parent, "Linje", text, 14f, Subtle, height);

    private Button AppButton(Transform parent, string title, Action action, bool primary = false, float width = -1f)
    {
        Button button = ShiftUi.Button(parent, title, title, primary ? new Color32(38, 91, 115, 255) : Secondary,
            primary ? ShiftUi.Ink : Ink, action, 33f, width, 14f);
        if (width < 0f)
        {
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            ShiftUi.Stretch(label.rectTransform, 12f, 1f, 9f, 1f);
        }
        return button;
    }
}
