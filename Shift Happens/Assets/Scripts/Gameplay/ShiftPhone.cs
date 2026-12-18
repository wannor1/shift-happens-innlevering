using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class ShiftPhone
{
    private enum Page { Startsiden, Tickets, Varsler }
    private readonly ShiftSession session;
    private readonly Action rebuild;
    private Page page;
    private TextMeshProUGUI clock;
    private int selected;

    public ShiftPhone(ShiftSession session, Action rebuild)
    {
        this.session = session;
        this.rebuild = rebuild;
    }

    public void Build(Transform parent)
    {
        Image shell = ShiftUi.Surface(parent, "Mobiltelefon", new Color32(50, 55, 61, 255));
        ShiftUi.Place(shell.rectTransform, Vector2.one * 0.5f, Vector2.one * 0.5f, 0f, 0f, 330f, 490f);
        Image display = ShiftUi.Surface(shell.transform, "Mobilskjerm", ShiftUiSkin.Panel);
        ShiftUi.Stretch(display.rectTransform, 10f, 14f, 10f, 14f);
        var header = ShiftUiSkin.TitleBar(display.transform, "Mobil", 33);
        clock = ShiftUi.Text(header.transform, "Mobilklokke", "", 14f, ShiftUiSkin.Ink, TextAlignmentOptions.MidlineRight);
        ShiftUi.Stretch(clock.rectTransform, 140f, 0f, 10f);
        var content = ShiftUi.Scroll(display.transform, "Mobilinnhold", out ScrollRect scroll);
        ShiftUi.Stretch(scroll.viewport, 1f, 1f, 1f, 34f);
        var nav = ShiftUi.Row(content, "Apper", 33f, 4f);
        Tab(nav, Page.Startsiden, "Hjem", ShiftGlyph.Start);
        Tab(nav, Page.Tickets, "Tickets", ShiftGlyph.Ticket);
        Tab(nav, Page.Varsler, "Varsler", ShiftGlyph.Shield);

        if (page == Page.Startsiden)
        {
            ShiftJob active = session.Board.Active;
            Label(content, "Saldo", session.Equipment.Balance + " kr");
            Label(content, "Aktiv oppgave", active?.Definition.Title ?? "Ingen aktiv oppgave");
            if (active != null)
            {
                Label(content, "Sted", active.Target.Location);
                string objective = session.Board.NextObjective();
                if (objective != "Gå til " + active.Target.Location) Label(content, "Neste steg", objective);
            }
            Label(content, "Ventende", session.Board.Available.Count(job => job.Definition.Shift == WorkShift.Day) + " tickets");
            Label(content, "Sikkerhetsvarsler", session.Board.Available.Count(job => job.Definition.Shift == WorkShift.Night) + " nye");
        }
        else
        {
            bool tickets = page == Page.Tickets;
            var offers = session.Board.Available.Where(job => (job.Definition.Shift == WorkShift.Day) == tickets).ToArray();
            if (offers.Length == 0) Label(content, "Status", tickets ? "Ingen ventende tickets" : "Ingen nye varsler");
            foreach (ShiftJob job in offers)
            {
                Button(content, job.Definition.Title, () => { selected = job.Number; rebuild(); }, selected == job.Number);
                if (selected != job.Number) continue;
                Label(content, "Sted", job.Target.Location);
                Label(content, "Beskrivelse", job.Definition.Description);
                Label(content, "Belønning", job.Reward + " kr");
                if (tickets)
                    Button(content, "Aksepter oppgaven", () => session.AcceptJob(job.Number), true).interactable = session.Board.Active == null;
                else Label(content, "Security Center", "Åpne Security Center på PC-en.");
            }
        }
        Button(content, "Lukk · T / Esc", session.TogglePhone);
        Tick();
    }

    public void Tick()
    {
        int minute = session.Minute;
        clock.text = $"{minute / 60:00}:{minute % 60:00}";
    }

    private void Tab(Transform parent, Page target, string name, ShiftGlyph icon)
    {
        Button button = Button(parent, name, () => { page = target; selected = 0; rebuild(); }, target == page);
        button.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var text = button.GetComponentInChildren<TextMeshProUGUI>();
        ShiftUi.Stretch(text.rectTransform, 21f, 0f, 4f);
        ShiftUi.Place(ShiftDesktopGlyph.Add(button.transform, icon, ShiftUiSkin.Ink).rectTransform,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), 5f, 0f, 14f, 14f);
    }

    private static void Label(Transform parent, string name, string value)
        => ShiftUi.Label(parent, name, value, 14f, ShiftUiSkin.Ink, value.Length > 43 ? 39f : 24f);

    private static Button Button(Transform parent, string label, Action action, bool active = false)
        => ShiftUi.Button(parent, label, label, active ? ShiftUiSkin.Selection : ShiftUiSkin.Control, ShiftUiSkin.Ink, action, 32f, -1f, 13f);
}
