using UnityEngine;
using TMPro;
public class TicketTrigger : MonoBehaviour
{
    public TMP_Text ticketText;
    public GameObject shiftCompleteText;
    private bool ticketActive = false;
    private bool nearWorkstation = false;
    private bool dayComplete = false;
    private bool nearIncidentTerminal = false;
    private bool attackActive = false;
    private bool attackResolved = false;
    private bool nearServerRack = false;
    private bool nearPrinter = false;
    private int resolvedTickets = 0;
    public GameObject serverRackPrompt;
    public GameObject terminalPrompt;
    public GameObject printerPrompt;
    public bool useComputerDesktop = false;
    private bool computerInUse;

    public bool TicketActive => ticketActive;
    public bool DayComplete => dayComplete;
    public bool AttackActive => attackActive;
    public bool AttackResolved => attackResolved;
    public int ResolvedTickets => resolvedTickets;

    public void SetComputerInUse(bool value)
    {
        // Interaksjoner i verdenen venter mens spilleren bruker skrivebordet.
        computerInUse = value;
        if (terminalPrompt != null) terminalPrompt.SetActive(!value && nearWorkstation);
    }

    public void AcceptPrinterTicket()
    {
        if (ticketActive || dayComplete)
        {
            return;
        }

        ticketActive = true;
        terminalPrompt.SetActive(false);
        ticketText.text = "Aktiv ticket: Printeren i møterommet er utilgjengelig.";
    }

    public void StartSecurityIncident()
    {
        if (!dayComplete || attackActive || attackResolved)
        {
            return;
        }

        attackActive = true;
        terminalPrompt.SetActive(false);
        ticketText.text = "SIKKERHETSVARSEL: Nettverksangrep oppdaget!";
    }
    // Kjører én gang når et objekt går inn i dette trigger området
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Workstation") && useComputerDesktop)
        {
            nearWorkstation = true;
            terminalPrompt.SetActive(!computerInUse);
            ticketText.text = "Trykk E for å bruke datamaskinen.";
        }
        else if (other.CompareTag("Workstation") && !dayComplete)
        {
            nearWorkstation = true;
            terminalPrompt.SetActive(true);
            ticketText.text = "Trykk 'E' for å aktivere ticket.";
        }
        else if (other.CompareTag("Printer") && ticketActive)
        {
            nearPrinter = true;
            printerPrompt.SetActive(true);
            ticketText.text = "Trykk E for å fikse printeren";
        }
        else if (other.CompareTag("Workstation") && dayComplete && !attackResolved)
        {
            nearWorkstation = true;
            terminalPrompt.SetActive(true);
            ticketText.text = "Trykk E for og lese sikkerhetsvarsel.";
        }
        else if (attackActive && other.CompareTag("ServerRack"))
        {
            nearServerRack = true;
            serverRackPrompt.SetActive(true);
            ticketText.text = "Trykk E for å isolere den infiserte serveren";
        }
    }
    // Update is called once per frame
    void Update()
    {
        if (computerInUse)
        {
            return;
        }

        if (!useComputerDesktop && nearWorkstation && !dayComplete && Input.GetKeyDown(KeyCode.E))
        {
            AcceptPrinterTicket();
        }
        else if (nearPrinter && !dayComplete && ticketActive && Input.GetKeyDown(KeyCode.E))
        {
            dayComplete = true;
            ticketActive = false;
            printerPrompt.SetActive(false);
            resolvedTickets++;
            ticketText.text = "Dagens ticket er løst. Løste tickets: " + resolvedTickets;
            // Solsyklusen fortsetter uavhengig av om ticketen er løst.
            Debug.Log("Dagens ticket er løst.");
            Debug.Log(resolvedTickets);
        }
        else if (!useComputerDesktop && nearWorkstation && dayComplete && !attackActive && !attackResolved && Input.GetKeyDown(KeyCode.E))
        {
            StartSecurityIncident();
        }
        else if (nearServerRack && attackActive && Input.GetKeyDown(KeyCode.E))
        {
            attackActive = false;
            attackResolved = true;
            serverRackPrompt.SetActive(false);
            shiftCompleteText.SetActive(true);
            ticketText.text = "Nettverksangrepet er isolert. Skiftet er fullført.";
        }
        if (attackResolved && Input.GetKeyDown(KeyCode.N))
        {
            StartNextShift();
        }
    }
    // Kjører én gang når objekt går ut av dette trigger området
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Workstation"))
        {
            nearWorkstation = false;
            terminalPrompt.SetActive(false);
        }
        else if (other.CompareTag("IncidentTerminal"))
        {
            nearIncidentTerminal = false;
        }
        else if (other.CompareTag("ServerRack"))
        {
            nearServerRack = false;
            serverRackPrompt.SetActive(false);
        }
        else if (other.CompareTag("Printer"))
        {
            nearPrinter = false;
            printerPrompt.SetActive(false);
        }
    }
    void StartNextShift()
    {
        Debug.Log("StartNextShift kjører.");
        attackResolved = false;
        dayComplete = false;
        shiftCompleteText.SetActive(false);
        // Neste oppgaveskift endrer ikke klokkeslettet eller sollyset.
    }
}
