using UnityEngine;

internal sealed partial class ShiftDesktop
{
    private static readonly App[] WorkstationApps =
    {
        App.Account, App.Programs, App.Updates, App.Performance, App.Network, App.LocalSecurity
    };

    private static JobPage? WorkstationPageFor(App app)
    {
        switch (app)
        {
            case App.Account: return JobPage.Account;
            case App.Programs: return JobPage.Programs;
            case App.Updates: return JobPage.Updates;
            case App.Performance: return JobPage.Performance;
            case App.Network: return JobPage.Network;
            case App.LocalSecurity: return JobPage.Security;
            default: return null;
        }
    }

    private bool IsWorkstationTaskApp(App app)
    {
        ShiftJob job = session.OpenedJob;
        return job != null && job == session.Board.Active && job.Fault.Page == WorkstationPageFor(app);
    }

    private void RenderWorkstationApp(Transform parent, App app)
    {
        Heading(parent, Name(app));
        Transform content = AppPanel(parent, "Appinnhold");
        ShiftJob job = session.OpenedJob;
        if (job != null && job.Fault.Page == WorkstationPageFor(app)
            && (job == session.Board.Active || job.Phase == JobPhase.Completed))
        {
            localJobPanel.BuildApp(content, job);
            return;
        }

        // Hver app viser sin egen oversikt også når ticketen gjelder en annen app.
        switch (app)
        {
            case App.Account:
                DetailValue(content, "Konto", "Lokal bruker");
                DetailValue(content, "Tilgang", "Tilgjengelig");
                break;
            case App.Programs:
                Caption(content, "Installerte programmer");
                Line(content, "Nettleser");
                Line(content, "Dokumentvisning");
                break;
            case App.Updates:
                DetailValue(content, "Status", "Ingen ventende oppdateringer");
                break;
            case App.Performance:
                DetailValue(content, "Lagring", "Ledig plass");
                DetailValue(content, "Minne", "Normal bruk");
                break;
            case App.Network:
                DetailValue(content, "Status", "Tilkoblet");
                break;
            case App.LocalSecurity:
                DetailValue(content, "Status", "Ingen nye varsler");
                break;
        }
    }
}
