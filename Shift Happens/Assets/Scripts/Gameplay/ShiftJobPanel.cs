using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal sealed class ShiftJobPanel
{
    private static readonly Color Primary = new Color32(37, 115, 123, 255);

    private readonly ShiftSession session;
    private readonly bool inApp;
    private RectTransform meter;
    private TextMeshProUGUI progress;

    private bool Light => !inApp || !session.DarkDesktop;
    private Color Ink => Light ? new Color32(29, 42, 57, 255) : ShiftUi.Ink;
    private Color Muted => Light ? new Color32(76, 94, 115, 255) : ShiftUi.Muted;
    private Color Highlight => Light ? new Color32(32, 102, 112, 255) : new Color32(145, 223, 224, 255);
    private Color Success => Light ? new Color32(36, 112, 74, 255) : new Color32(153, 224, 181, 255);

    public ShiftJobPanel(ShiftSession session, bool inApp = false)
    {
        this.session = session;
        this.inApp = inApp;
    }

    public void Clear()
    {
        meter = null;
        progress = null;
    }

    public void Build(Transform parent)
    {
        ShiftJob job = session.OpenedJob;
        if (job == null) return;
        Image shade = ShiftUi.Surface(parent, "Oppgavebakgrunn", new Color32(27, 31, 34, 27));
        Image panel = ShiftUi.Surface(shade.transform, "Utstyrspanel", ShiftUiSkin.Panel);
        ShiftUiSkin.Frame(panel);
        var side = new Vector2(1f, 0.5f);
        ShiftUi.Place(panel.rectTransform, side, side, -28f, 0f, 395f, 290f);

        Image header = ShiftUiSkin.TitleBar(panel.transform, job.Target.Location, right: 100f);
        Button close = ShiftUi.Button(header.transform, "Lukk oppgave", "Lukk · Esc", ShiftUiSkin.Paper, ShiftUiSkin.Ink,
            () => session.SetScreen(ShiftSession.Screen.Play), 24f, 82f, 12f);
        var right = new Vector2(1f, 0.5f);
        ShiftUi.Place((RectTransform)close.transform, right, right, -5f, 0f, 82f, 24f);

        RectTransform content = ShiftUi.Scroll(panel.transform, "Oppgaveinnhold", out ScrollRect scroll);
        ShiftUi.Stretch(scroll.viewport, 1f, 1f, 1f, 35f);
        scroll.GetComponent<Image>().color = ShiftUiSkin.Paper;
        BuildTask(content, job);
    }

    public void BuildApp(Transform content, ShiftJob job)
    {
        Clear();
        BuildTask(content, job);
    }

    private void BuildTask(Transform content, ShiftJob job)
    {
        ShiftUi.Label(content, "Oppgavetittel", job.Definition.Title, 21f, Ink, 38f).fontStyle = FontStyles.Bold;
        if (job.Phase == JobPhase.Completed)
        {
            ShiftUi.Label(content, "Resultat", $"Løst · +{job.Reward} kr", 21f, Success, 38f);
            return;
        }
        if (job != session.Board.Active)
        {
            ShiftUi.Label(content, "Status", "Oppgaven er avsluttet.", 17f, Muted, 34f);
            return;
        }
        BuildSteps(content, job);
    }

    private void BuildSteps(Transform content, ShiftJob job)
    {
        bool verify = job.Diagnosed && job.StepIndex + 1 == job.Fault.Steps.Count;
        string stage = !job.Diagnosed ? "Undersøk" : verify ? "Test" : "Tiltak";
        ShiftUi.Label(content, "Steg", stage, 14f, Highlight, 23f).fontStyle = FontStyles.Bold;

        if (job.Diagnosed)
            ShiftUi.Label(content, "Funn", job.Fault.Clue, 17f, Ink, 34f);
        else
        {
            string hint = session.Board.NetworkHint(job.Target);
            if (hint.Length > 0) ShiftUi.Label(content, "Ekstra spor", hint, 14f, Muted, 35f);
        }

        if (session.Board.Busy)
        {
            progress = ShiftUi.Label(content, "Neste steg", "", 17f, Highlight, 35f);
            Image track = ShiftUi.Surface(content, "Fremdrift", inApp ? ShiftUi.Soft : ShiftUiSkin.Control);
            ShiftUi.Size(track.gameObject, 5f);
            meter = ShiftUi.Surface(track.transform, "Utført", Highlight).rectTransform;
            Tick();
            return;
        }
        if (session.Board.MissingPart != Supply.None)
        {
            ShiftUi.Label(content, "Neste steg", session.Board.NextObjective(job.Fault.Page), 18f, Highlight, 37f);
            return;
        }

        if (!job.Diagnosed)
        {
            ActionButton(content, job.Fault.Inspection, () => session.Inspect(job.Fault.Check));
            return;
        }

        string action = job.CurrentStep.Action;
        int index = job.StepIndex;
        ActionButton(content, action, () => session.Repair(job.Number, index, action));
    }

    private void ActionButton(Transform content, string label, Action execute)
    {
        Transform row = inApp ? ShiftUi.Row(content, "Handling", 42f) : content;
        ShiftUi.Button(row, label, label, inApp ? Primary : ShiftUiSkin.Selection, inApp ? ShiftUi.Ink : ShiftUiSkin.Ink,
            execute, inApp ? 42f : 36f, inApp ? 316f : -1f, inApp ? 16f : 15f);
    }

    public void Tick()
    {
        if (progress == null || !session.Board.Busy) return;
        float fraction = session.Board.ActionProgress;
        progress.text = session.Board.NextObjective() + $" · {Mathf.FloorToInt(fraction * 100f)} %";
        meter.anchorMax = new Vector2(fraction, 1f);
    }
}
