using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed partial class ShiftDesktop
{
    private RectTransform secondaryScreen;
    private TextMeshProUGUI secondaryText;
    private int selectedCamera;
    private RenderTexture lastFeed;

    private bool AppAvailable(App app) => app switch
    {
        App.Fjernstyring => session.Equipment.Owns(Supply.RemoteSoftware),
        App.Overvåking => session.Equipment.Owns(Supply.Monitoring),
        _ => true
    };

    private void RefreshAppAccess()
    {
        foreach (AppWindow window in windows.Values)
        {
            bool unlocked = AppAvailable(window.App);
            window.Icon.SetActive(unlocked);
            window.TaskbarButton.gameObject.SetActive(unlocked);
            window.StartEntry.SetActive(unlocked);
        }
        int count = apps.Count(AppAvailable);
        startMenu.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 91f + 37f * count);
    }

    private void RenderOverview(Transform parent)
    {
        ShiftProgress progress = session.Progress;
        var staff = AppPanel(parent, "IT-nivå", 4f);
        Heading(staff, "Nivå " + progress.Level + " · " + progress.Title);
        bool max = progress.Level == ShiftProgress.LevelCount;
        int next = max ? progress.Total : ShiftProgress.Required(progress.Level + 1);
        int previous = ShiftProgress.Required(progress.Level);
        Line(staff, max ? "Høyeste nivå · " + progress.Total + " oppgaver" : $"{progress.Total}/{next} fullførte oppgaver");
        var bar = ShiftUi.Surface(staff, "Nivålinje", Secondary);
        ShiftUi.Size(bar.gameObject, 8f);
        var fill = ShiftUi.Surface(bar.transform, "Nivåfremgang", Signal);
        fill.rectTransform.anchorMax = new Vector2(max ? 1f : (float)(progress.Total - previous) / (next - previous), 1f);

        var totals = AppPanel(parent, "Statistikk", 3f);
        Caption(totals, "Denne karrieren");
        DetailValue(totals, "Tickets", progress.Tickets.ToString());
        DetailValue(totals, "Sikkerhetshendelser", progress.Security.ToString());
        DetailValue(totals, "Inntekter", progress.Income + " kr");
        DetailValue(totals, "Utgifter", progress.Expenses + " kr");
        DetailValue(totals, "Tilgjengelig saldo", session.Equipment.Balance + " kr");

        var scan = AppPanel(parent, "Kontorsjekk", 3f);
        Caption(scan, "Kontorsjekk");
        float seconds = ShiftSession.OfficeScanSeconds * (session.Equipment.Owns(Supply.BetterComputer) ? 1f - ShiftEquipment.ComputerBonus : 1f);
        AppButton(scan, session.ScanRunning ? "Sjekker …" : $"Sjekk arbeidsstasjoner · {seconds:0.#} s", session.StartOfficeScan)
            .interactable = !session.ScanRunning;
        if (session.ScanResult.Length > 0) Line(scan, session.ScanResult);

        var upgrades = AppPanel(parent, "Oppgraderinger", 2f);
        Caption(upgrades, "Eide oppgraderinger");
        string[] owned = ShiftEquipment.Products.Where(product => product.Permanent && session.Equipment.Owns(product.Item))
            .Select(product => product.Name).ToArray();
        if (owned.Length == 0) Line(upgrades, "Ingen ennå.");
        foreach (string product in owned) Line(upgrades, product);

        var reports = AppPanel(parent, "Arbeidsrapporter", 5f);
        Caption(reports, "Arbeidsrapporter · 06:00–06:00");
        if (progress.Reports.Count == 0) Line(reports, "Første rapport kommer ved neste arbeidsdag.");
        foreach (ShiftReport report in progress.Reports.Reverse())
        {
            Caption(reports, "Arbeidsdag " + report.Day);
            Line(reports, $"{report.Tickets} tickets · {report.Security} sikkerhetshendelser");
            Line(reports, $"Inntekt {report.Income} kr · Utgift {report.Expenses} kr · Overskudd {report.Profit} kr");
            if (report.Promotions.Count > 0) Line(reports, "Opprykk til nivå " + string.Join(", ", report.Promotions));
        }
    }

    private void RenderRemote(Transform parent)
    {
        Heading(parent, "Velg arbeidsstasjon");
        var list = AppPanel(parent, "Stasjoner", 3f);
        foreach (ShiftTarget station in session.Stations)
        {
            JobTarget target = session.GetJobTarget(station);
            bool active = session.Board.AtActiveTarget(target);
            bool canConnect = session.CanRemote(station);
            string label = target.Location + (active ? " · Aktiv oppgave" : "") + (canConnect ? "" : " · Krever oppmøte");
            AppButton(list, label, () => session.ConnectRemote(station), active).interactable = canConnect;
        }
    }

    private void RenderMonitoring(Transform parent)
    {
        RectTransform choices = ShiftUi.Row(parent, "Kameravalg", 34f, 6f);
        string[] names = session.CameraNames;
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            Button button = AppButton(choices, names[index], () => { selectedCamera = index; dirty = true; }, selectedCamera == index);
            button.GetComponent<LayoutElement>().flexibleWidth = 1f;
        }

        // Bare vinduet som er fremst, kan slå på et kamera.
        if (TopWindow()?.App == App.Overvåking) lastFeed = session.ViewCamera(selectedCamera);
        RectTransform holder = ShiftUi.Rect(parent, "Kamerafelt");
        ShiftUi.Size(holder.gameObject, 360f);
        var video = ShiftUi.Rect(holder, "Kamerabilde").gameObject.AddComponent<RawImage>();
        ShiftUi.Stretch(video.rectTransform);
        video.texture = lastFeed;
        video.raycastTarget = false;
        var aspect = video.gameObject.AddComponent<AspectRatioFitter>();
        aspect.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        aspect.aspectRatio = 16f / 9f;
    }

    private void BuildSecondaryScreen(Transform parent)
    {
        Image surface = ShiftUi.Surface(parent, "Ekstra skjerm · status", Surface);
        secondaryScreen = surface.rectTransform;
        ShiftUi.Place(secondaryScreen, Vector2.one, Vector2.one, -18f, -19f, 248f, 102f);
        TopRule(secondaryScreen, Signal);
        secondaryText = ChromeLabel(secondaryScreen, "Status", "", 14f);
        ShiftUi.Stretch(secondaryText.rectTransform, 12f, 5f, 12f, 5f);
        surface.gameObject.SetActive(false);
    }

    private void RefreshSecondaryScreen()
    {
        bool owned = session.Equipment.Owns(Supply.ExtraMonitor);
        secondaryScreen.gameObject.SetActive(owned);
        if (!owned) return;
        secondaryScreen.GetComponent<Image>().color = Surface;
        int alerts = session.Board.Available.Count(job => job.Definition.Shift == WorkShift.Night);
        ShiftJob active = session.Board.Active;
        string status = active == null ? "Ingen aktiv oppgave" : active.Definition.Title + "\n" + session.Board.NextObjective();
        secondaryText.text = status + (alerts == 0 ? "" : "\nSikkerhetsvarsler · " + alerts);
    }
}
