using System;
using System.Collections.Generic;
using System.Linq;

public static class ShiftJobCatalog
{
    // Eldre varianter beholdes her slik at aktive oppgaver og historikk kan leses fra lagring.
    internal static IReadOnlyList<JobDefinition> SavedDefinitions { get; } = Array.AsReadOnly(new[]
    {
        Day("printer", "Printerproblem", "Printeren skriver ikke ut.", EquipmentPoint.Printer,
            Device("paper-empty", "Papirskuff", "Sjekk printeren", "Papirskuffen er tom.", 100, "Skriv ut en testside", Repair("Fyll på papir", Supply.Paper)),
            Device("toner-empty", "Toner", "Sjekk printeren", "Toneren er tom.", 150, "Skriv ut en testside", Repair("Bytt toner", Supply.Toner)),
            Device("paper-jam", "Papirbane", "Sjekk printeren", "Et ark sitter fast.", 150, "Skriv ut en testside", Repair("Fjern arket som sitter fast")),
            Device("power", "Strøm", "Sjekk printeren", "Strømkabelen er løs.", 100, "Skriv ut en testside", Repair("Koble til strømmen")),
            Device("network-port", "Nettverk", "Sjekk printeren", "Nettverkskabelen er løs.", 200, "Skriv ut en testside", Repair("Fest nettverkskabelen"))),
        Day("boot", "PC-en starter ikke", "Det kommer ikke bilde på skjermen.", EquipmentPoint.Workstation,
            Device("no-power", "Strøm", "Sjekk PC og skjerm", "PC-en får ikke strøm.", 150, "Prøv å slå på PC-en", Repair("Koble til strømmen")),
            Device("display-cable", "Skjermkabel", "Sjekk PC og skjerm", "PC-en er på, men skjermkabelen er løs.", 200, "Sjekk bildet", Repair("Fest skjermkabelen"))),
        Day("network", "Nettverksfeil", "Kontorplassen kommer ikke på nett.", EquipmentPoint.Network, true,
            Device("loose-cable", "Kabel", "Sjekk tilkoblingen", "Kabelen er ute av uttaket.", 150, "Test forbindelsen", Repair("Koble til nettverkskabelen")),
            Local("disabled-adapter", JobPage.Network, "Nettverket er slått av på PC-en.", 200, "Test forbindelsen", Action("Slå på nettverket")),
            Device("damaged-cable", "Kabel", "Sjekk tilkoblingen", "Kabelen er skadet.", 250, "Test forbindelsen", Repair("Bytt nettverkskabel", Supply.NetworkCable))),
        Day("slow", "Treg datamaskin", "PC-en har blitt treg.", EquipmentPoint.Workstation,
            Local("disk-full", JobPage.Performance, "Disken er nesten full.", 200, "Sjekk ytelsen", Process("Kjør diskopprydding", 2f)),
            Local("memory-heavy", JobPage.Performance, "Et program bruker for mye minne.", 150, "Sjekk ytelsen", Action("Lukk programmet"))),
        Day("install", "Programvareinstallasjon", "Brukeren trenger et møteprogram.", EquipmentPoint.Workstation,
            Local("meeting-app", JobPage.Programs, "Møteprogrammet er ikke installert.", 200, "Åpne programmet", Process("Installer møteprogrammet", 2f))),
        Day("setup", "Ny arbeidsstasjon", "En ny pult trenger utstyr.", EquipmentPoint.SetupDesk,
            Device("missing-kit", "Utstyr", "Sjekk hva som mangler", "Det mangler strømkabel, tastatur og mus.", 300, "Test arbeidsstasjonen",
                Repair("Koble til strømkabel", Supply.PowerCable), Repair("Koble til tastatur", Supply.Keyboard), Repair("Koble til mus", Supply.Mouse))),
        Day("monitor", "Skjermproblem", "Skjermen viser ikke bilde.", EquipmentPoint.Monitor,
            Device("monitor-power", "Strøm", "Sjekk skjermen", "Skjermen får ikke strøm.", 100, "Sjekk bildet", Repair("Koble til skjermens strøm")),
            Device("monitor-cable", "Skjermkabel", "Sjekk skjermen", "Skjermkabelen er løs.", 150, "Sjekk bildet", Repair("Fest skjermkabelen")),
            Device("wrong-input", "Inngang", "Sjekk skjermen", "Skjermen står på feil inngang.", 150, "Sjekk bildet", Action("Velg PC-inngangen"))),
        Day("password", "Passordproblem", "Brukeren kommer ikke inn på PC-en.", EquipmentPoint.Workstation,
            Local("password-reset", JobPage.Account, "Kontoen trenger nytt passord.", 100, "Prøv innloggingen", Action("Tilbakestill passord"))),
        Day("update", "Programvareoppdatering", "Et program må oppdateres.", EquipmentPoint.Workstation,
            Local("pending-update", JobPage.Updates, "En oppdatering er klar.", 150, "Sjekk oppdateringen",
                Process("Installer oppdateringen", 2f), Action("Start PC-en på nytt", 1f))),
        Day("peripheral", "Defekt mus eller tastatur", "Musen eller tastaturet virker ikke.", EquipmentPoint.SetupDesk,
            Device("keyboard", "Tastatur", "Test mus og tastatur", "Tastaturet svarer ikke.", 100, "Test tastaturet", Repair("Bytt tastaturet", Supply.Keyboard)),
            Device("mouse", "Mus", "Test mus og tastatur", "Musen svarer ikke.", 100, "Test musen", Repair("Bytt musen", Supply.Mouse))),
        Night("server", "Servervarsel", "En server må sjekkes.", EquipmentPoint.Server, false,
            Device("upper", "Varsellampe", "Sjekk serverne", "Den øvre serveren varsler.", 300, "Sjekk serverstatus", Action("Isoler øvre server", 2f)),
            Device("lower", "Varsellampe", "Sjekk serverne", "Den nedre serveren varsler.", 300, "Sjekk serverstatus", Action("Isoler nedre server", 2f))),
        Night("login", "Mistenkelig innlogging", "En innlogging er flagget.", EquipmentPoint.Workstation, false,
            Local("flagged-login", JobPage.Security, "En innlogging er merket i lista.", 200, "Sjekk sikkerhetsstatus", Action("Lås den flaggede kontoen"))),
        Night("device", "Ukjent enhet", "En ukjent enhet er koblet til nettet.", EquipmentPoint.Network, true,
            Device("unknown-device", "Enhetsliste", "Sjekk enhetslista", "Den ukjente enheten er merket i lista.", 250, "Sjekk nettverksstatus", Repair("Koble fra den merkede enheten"))),
        Night("malware", "Skadelig programvare", "PC-en har et sikkerhetsvarsel.", EquipmentPoint.Workstation, false,
            Local("flagged-file", JobPage.Security, "En fil er flagget i sikkerhetsvisningen.", 350, "Kjør en ny kontroll", Process("Sett den flaggede filen i karantene", 2f)))
    });

    // Nye tickets bruker én årsak per oppgavetype i startutvalget.
    private static readonly IReadOnlyDictionary<string, string> StartingFaults = new Dictionary<string, string>
    {
        ["printer"] = "paper-empty",
        ["boot"] = "no-power",
        ["network"] = "disabled-adapter",
        ["slow"] = "disk-full",
        ["install"] = "meeting-app",
        ["setup"] = "missing-kit",
        ["monitor"] = "wrong-input",
        ["password"] = "password-reset",
        ["update"] = "pending-update",
        ["server"] = "upper",
        ["login"] = "flagged-login",
        ["device"] = "unknown-device",
        ["malware"] = "flagged-file"
    };

    public static IReadOnlyList<JobDefinition> All { get; } = Array.AsReadOnly(StartingFaults.Select(entry =>
    {
        JobDefinition original = SavedDefinitions.Single(job => job.Id == entry.Key);
        JobFault fault = original.Faults.Single(item => item.Id == entry.Value);
        return Define(original.Id, original.Title, original.Description, original.Shift, original.Target,
            original.Network, new[] { fault });
    }).ToArray());

    private static JobStep Action(string action, float seconds = 0f) => new JobStep(action, seconds);

    private static JobStep Process(string action, float seconds) => new JobStep(action, seconds, digitalProcess: true);

    private static JobStep Repair(string action, Supply item = Supply.None) => new JobStep(action, 2f, item, true);

    private static JobFault Device(string id, string check, string inspect, string clue, int reward, string test, params JobStep[] steps)
        => new JobFault(id, check, inspect, clue, reward, JobPage.Equipment, null, AddTest(steps, test));

    private static JobFault Local(string id, JobPage page, string clue, int reward, string test, params JobStep[] steps)
        => new JobFault(id, JobFault.PageName(page), "", clue, reward, page, EquipmentPoint.Workstation, AddTest(steps, test));

    private static JobStep[] AddTest(JobStep[] steps, string test)
        => steps.Append(Action(test)).ToArray();

    private static JobDefinition Day(string id, string title, string description, EquipmentPoint target, params JobFault[] faults)
        => Day(id, title, description, target, false, faults);

    private static JobDefinition Day(string id, string title, string description, EquipmentPoint target, bool network, params JobFault[] faults)
        => Define(id, title, description, WorkShift.Day, target, network, faults);

    private static JobDefinition Night(string id, string title, string description, EquipmentPoint target, bool network, params JobFault[] faults)
        => Define(id, title, description, WorkShift.Night, target, network, faults);

    private static JobDefinition Define(string id, string title, string description, WorkShift shift, EquipmentPoint target, bool network, JobFault[] faults)
        => new JobDefinition(id, title, description, shift, target, network, 1, faults,
            faults.Select(fault => fault.Check).Append("Generell status").Distinct().ToArray());
}
