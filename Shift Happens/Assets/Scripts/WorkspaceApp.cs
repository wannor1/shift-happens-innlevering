using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WorkspaceApp : MonoBehaviour
{
    [SerializeField] private TicketTrigger tickets;
    [SerializeField] private ComputerDesktop desktop;
    [SerializeField] private GameObject overviewPage;
    [SerializeField] private GameObject ticketsPage;
    [SerializeField] private GameObject securityPage;
    [SerializeField] private TMP_Text overviewText;
    [SerializeField] private TMP_Text securityText;
    [SerializeField] private Button securityAction;
    [SerializeField] private GameObject overviewMark;
    [SerializeField] private GameObject ticketsMark;
    [SerializeField] private GameObject securityMark;

    public void ShowOverview() => ShowPage(overviewPage);
    public void ShowTickets() => ShowPage(ticketsPage);
    public void ShowSecurity() => ShowPage(securityPage);

    private void ShowPage(GameObject page)
    {
        // Seksjonene deler samme appvindu og samme oppgavedata.
        if (overviewPage != null) overviewPage.SetActive(page == overviewPage);
        if (ticketsPage != null) ticketsPage.SetActive(page == ticketsPage);
        if (securityPage != null) securityPage.SetActive(page == securityPage);
        if (overviewMark != null) overviewMark.SetActive(page == overviewPage);
        if (ticketsMark != null) ticketsMark.SetActive(page == ticketsPage);
        if (securityMark != null) securityMark.SetActive(page == securityPage);
        Refresh();
    }

    public void Refresh()
    {
        if (tickets == null) return;
        if (overviewText != null)
        {
            string printer = tickets.DayComplete ? "Løst" : tickets.TicketActive ? "Aktiv" : "Ny ticket";
            string security = tickets.AttackResolved ? "Isolert" : tickets.AttackActive ? "Hendelse pågår" : tickets.DayComplete ? "Nytt varsel" : "Ingen aktive varsler";
            overviewText.text = "Dagens arbeidsområde\n\nPrinter: " + printer + "\nSikkerhet: " + security +
                "\n\nLøste printer-tickets: " + tickets.ResolvedTickets + "\n\nVelg Tickets eller Sikkerhet i sidepanelet.";
            if (tickets.AttackResolved) overviewText.text += "\n\nForlat PC-en og trykk N for neste oppgaverunde.";
        }
        if (securityText != null)
        {
            securityText.text = tickets.AttackResolved ? "Hendelsen er isolert.\n\nSkiftet er fullført." :
                tickets.AttackActive ? "Nettverksangrep oppdaget.\n\nForlat PC-en og isoler den infiserte serveren ved serverracket." :
                tickets.DayComplete ? "Et sikkerhetsvarsel venter.\n\nLes varselet for å starte håndteringen." :
                "Ingen aktive sikkerhetsvarsler.\n\nPrinteroppgaven er fortsatt tilgjengelig under Tickets.";
        }
        if (securityAction != null) securityAction.interactable = tickets.DayComplete && !tickets.AttackActive && !tickets.AttackResolved;
    }

    public void ReadSecurityAlert()
    {
        if (tickets != null) tickets.StartSecurityIncident();
        if (desktop != null) desktop.RefreshWorkspace();
        else Refresh();
    }
}
