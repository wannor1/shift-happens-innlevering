using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class ShiftDevelopmentTools : EditorWindow
{
    private int definition;
    private int fault;
    private Supply item = Supply.Paper;
    private float hour = 8f;
    private string feedback;
    private int completed;
    private int credit = 500;
    private int level = 1;
    private int upgrade;

    [MenuItem("Shift Happens/Test/Gameplay-verktøy")]
    private static void Open() => GetWindow<ShiftDevelopmentTools>("Shift Happens test");

    private void OnGUI()
    {
        var session = FindFirstObjectByType<ShiftSession>();
        if (!Application.isPlaying || session == null || session.Board == null)
        {
            EditorGUILayout.HelpBox("Start Play Mode og velg Nytt spill.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Klokke og skift", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Profil", session.TestProfile ? "Test · separat lagring" : "Vanlig · testknapper bytter til testprofil");
        hour = EditorGUILayout.Slider("Testtime", hour, 0f, 23.99f);
        if (GUILayout.Button("Sett klokkeslett")) session.SetTestTime(hour);
        if (GUILayout.Button("Til 08:00")) session.SetTestTime(8f);
        if (GUILayout.Button("Til 19:00")) session.SetTestTime(19f);
        if (GUILayout.Button("Åpne PC")) session.TestOpenComputer();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Oppgaver", EditorStyles.boldLabel);
        var jobs = ShiftJobCatalog.All;
        int next = EditorGUILayout.Popup("Oppgave", definition, jobs.Select(job => job.Title).ToArray());
        if (next != definition) fault = 0;
        definition = next;
        JobDefinition jobDefinition = jobs[definition];
        fault = EditorGUILayout.Popup("Årsak", fault, jobDefinition.Faults.Select(option => option.Clue).ToArray());
        if (GUILayout.Button("Legg oppgaven i køen"))
            feedback = session.TestOffer(jobDefinition.Id, fault) ? "Lagt til i riktig app." : "Mangler et gyldig mål.";
        if (GUILayout.Button("Nullstill oppgaver")) session.TestResetBoard();
        if (!string.IsNullOrEmpty(feedback)) EditorGUILayout.LabelField(feedback);

        EditorGUILayout.Space();
        credit = EditorGUILayout.IntField("Testkroner", credit);
        if (GUILayout.Button("Gi testkroner")) session.TestCredit(credit);
        item = (Supply)EditorGUILayout.EnumPopup("Gjenstand", item);
        if (GUILayout.Button("Gi testgjenstand")) session.TestSupply(item);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Progresjon og lagring", EditorStyles.boldLabel);
        completed = EditorGUILayout.IntField("Fullførte oppgaver", completed);
        if (GUILayout.Button("Sett antall fullførte")) session.TestSetCompleted(completed);
        level = EditorGUILayout.IntSlider("IT-nivå", level, 1, ShiftProgress.LevelCount);
        if (GUILayout.Button("Test IT-nivå")) session.TestSetLevel(level);
        var upgrades = ShiftEquipment.Products.Where(product => product.Permanent).ToArray();
        upgrade = EditorGUILayout.Popup("Oppgradering", upgrade, upgrades.Select(product => product.Name).ToArray());
        if (GUILayout.Button("Lås opp oppgradering")) session.TestUpgrade(upgrades[upgrade].Item);
        if (GUILayout.Button("Test mobil")) { session.TestUpgrade(Supply.Phone); session.TogglePhone(); }
        if (GUILayout.Button("Klargjør fjernstyring")) { session.TestUpgrade(Supply.RemoteSoftware); session.TestOpenComputer(); }
        if (GUILayout.Button("Klargjør overvåking")) { session.TestUpgrade(Supply.Monitoring); session.TestOpenComputer(); }
        if (GUILayout.Button("Avslutt arbeidsdag")) session.TestReport();
        if (GUILayout.Button("Lagre testprofil")) feedback = session.TestSave() ? "Testprofil lagret." : "Kunne ikke lagre testprofil.";
        if (GUILayout.Button("Last testprofil")) feedback = session.TestLoad() ? "Testprofil lastet." : "Fant ingen gyldig testlagring.";
    }
}
