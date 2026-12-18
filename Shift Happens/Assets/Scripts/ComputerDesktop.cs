using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class ComputerDesktop : MonoBehaviour
{
    [SerializeField] private GameObject desktopRoot;
    [SerializeField] private GameObject ticketWindow;
    [SerializeField] private TMP_Text ticketDetails;
    [SerializeField] private Button ticketAction;
    [SerializeField] private TMP_Text ticketActionLabel;
    [SerializeField] private TMP_Text ticketAppLabel;
    [SerializeField] private TMP_Text clockText;
    [SerializeField] private TicketTrigger tickets;
    [SerializeField] private DayNightCycle cycle;
    [SerializeField] private DesktopWindow ticketWindowController;
    [SerializeField] private DesktopIcon ticketIcon;
    [SerializeField] private GameObject startMenu;
    [SerializeField] private GameObject ticketRunningIndicator;
    [SerializeField] private GameObject ticketNotification;
    [SerializeField] private DesktopWindow settingsWindow;
    [SerializeField] private DesktopIcon settingsIcon;
    [SerializeField] private GameObject settingsRunningIndicator;
    [SerializeField] private DesktopAppearance appearance;
    [SerializeField] private WorkspaceApp workspaceApp;
    private int lastMinute = -1;

    private void Start()
    {
        // Skrivebord og PC-klokke vises bare mens datamaskinen brukes.
        HideDesktop();
    }

    private void Update()
    {
        if (desktopRoot == null || !desktopRoot.activeSelf) return;
        if (ticketRunningIndicator != null && ticketWindowController != null)
            ticketRunningIndicator.SetActive(ticketWindowController.IsOpen);
        if (settingsRunningIndicator != null && settingsWindow != null)
            settingsRunningIndicator.SetActive(settingsWindow.IsOpen);
        if (cycle == null || clockText == null) return;
        int minute = cycle.MinuteOfDay;
        if (minute == lastMinute) return;
        lastMinute = minute;
        clockText.text = $"{minute / 60:00}:{minute % 60:00}";
    }

    public void ShowDesktop()
    {
        if (desktopRoot == null) return;
        lastMinute = -1;
        desktopRoot.SetActive(true);
        if (appearance != null) appearance.ApplySavedTheme();
        RefreshTickets();
        if (workspaceApp != null) workspaceApp.Refresh();
    }

    public void HideDesktop()
    {
        if (startMenu != null) startMenu.SetActive(false);
        if (desktopRoot != null) desktopRoot.SetActive(false);
    }

    public void ShowTickets()
    {
        ShowWorkspace();
        if (workspaceApp != null) workspaceApp.ShowTickets();
    }

    public void ShowWorkspace()
    {
        if (startMenu != null) startMenu.SetActive(false);
        if (ticketWindowController != null) ticketWindowController.Open();
        else if (ticketWindow != null) ticketWindow.SetActive(true);
        RefreshTickets();
        if (workspaceApp != null) workspaceApp.Refresh();
    }

    public void CloseTickets()
    {
        if (ticketWindowController != null) ticketWindowController.Close();
        else if (ticketWindow != null) ticketWindow.SetActive(false);
    }

    public void ToggleTicketsFromTaskbar()
    {
        // Docken henter appen fram, også når et annet vindu ligger over den.
        ShowWorkspace();
    }

    public void ShowSettings()
    {
        if (startMenu != null) startMenu.SetActive(false);
        if (settingsWindow != null) settingsWindow.Open();
    }

    public void ToggleStartMenu()
    {
        if (startMenu != null) startMenu.SetActive(!startMenu.activeSelf);
    }

    public void DesktopBackgroundClicked()
    {
        if (startMenu != null) startMenu.SetActive(false);
        if (ticketIcon != null) ticketIcon.Deselect();
        if (settingsIcon != null) settingsIcon.Deselect();
    }

    public void MinimizeWindows()
    {
        if (ticketWindowController != null) ticketWindowController.Minimize();
        if (settingsWindow != null) settingsWindow.Minimize();
        DesktopBackgroundClicked();
    }

    public void PerformTicketAction()
    {
        if (tickets == null) return;
        // Appen bruker oppgavesystemets tilstand i stedet for en egen kopi.
        if (tickets.DayComplete && workspaceApp != null) workspaceApp.ShowSecurity();
        else if (tickets.DayComplete) tickets.StartSecurityIncident();
        else tickets.AcceptPrinterTicket();
        RefreshTickets();
        if (workspaceApp != null) workspaceApp.Refresh();
    }

    public void RefreshWorkspace()
    {
        RefreshTickets();
        if (workspaceApp != null) workspaceApp.Refresh();
    }

    private void RefreshTickets()
    {
        if (tickets == null || ticketDetails == null || ticketAction == null || ticketActionLabel == null) return;

        string status;
        string action;
        bool available = false;
        if (tickets.AttackResolved)
        {
            status = "SKIFT FULLFØRT\n\nPrinteren er fikset og sikkerhetshendelsen er isolert.\nForlat PC-en og trykk N for neste oppgaverunde.";
            action = "Fullført";
        }
        else if (tickets.AttackActive)
        {
            status = "SIKKERHETSVARSEL · PÅGÅR\n\nNettverksangrep oppdaget.\nForlat PC-en og isoler den infiserte serveren ved serverracket.";
            action = "Hendelsen pågår";
        }
        else if (tickets.DayComplete)
        {
            status = "PRINTER · LØST\n\nPrinteroppgaven er fullført.\nEt nytt sikkerhetsvarsel venter på å bli lest.";
            action = workspaceApp != null ? "Åpne Sikkerhet" : "Les sikkerhetsvarsel";
            available = true;
        }
        else if (tickets.TicketActive)
        {
            status = "PRINTER · AKTIV\n\nPrinteren i møterommet er utilgjengelig.\nForlat PC-en og undersøk printeren.";
            action = "Ticket tatt";
        }
        else
        {
            status = "NY TICKET · PRINTER\n\nPrinteren i møterommet er utilgjengelig.\nTa ticketen for å starte oppgaven.";
            action = "Ta ticket";
            available = true;
        }

        if (workspaceApp != null && tickets.DayComplete)
        {
            // Tickets viser printeroppgaven; sikkerhetshendelsen har sin egen seksjon.
            status = "PRINTER · LØST\n\nPrinteroppgaven er fullført.\nSikkerhetshendelser følges opp under Sikkerhet.";
            action = "Åpne Sikkerhet";
            available = true;
        }
        ticketDetails.text = status + "\n\nLøste printer-tickets: " + tickets.ResolvedTickets;
        ticketActionLabel.text = action;
        ticketAction.interactable = available;
        if (ticketAppLabel != null)
        {
            // Appikonet viser nye tickets og varsler fra den samme oppgavetilstanden.
            ticketAppLabel.text = "Workspace";
        }
        bool unread = !tickets.DayComplete ? !tickets.TicketActive : !tickets.AttackActive && !tickets.AttackResolved;
        if (ticketNotification != null) ticketNotification.SetActive(unread);
    }
}
