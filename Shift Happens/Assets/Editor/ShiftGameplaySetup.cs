using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public static class ShiftGameplaySetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";

    [MenuItem("Shift Happens/Sett opp gameplay")]
    public static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != ScenePath)
        {
            Debug.LogWarning("Åpne SampleScene utenfor Play Mode før oppsett.");
            return;
        }

        PlayerSetup(scene);
    }

    // Kan brukes med Unity -executeMethod når den versjonerte scenen oppdateres.
    public static void SetUpAndSave()
    {
        Scene openScene = EditorSceneManager.OpenScene(ScenePath);
        PlayerSetup(openScene);
        if (!EditorSceneManager.SaveScene(openScene))
            throw new System.InvalidOperationException("SampleScene kunne ikke lagres.");
        Debug.Log("SHIFT_SCENE_SAVED");
    }

    private static void PlayerSetup(Scene scene)
    {
        FirstPersonCamera view = Components<FirstPersonCamera>(scene).Single();
        DayNightCycle clock = Components<DayNightCycle>(scene).Single();
        GameObject player = view.gameObject;
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sett opp Shift Happens");

        ShiftSession session = player.GetComponent<ShiftSession>();
        if (session != null)
        {
            // Beholder eksisterende utstyrsreferanser og plasseringer ved oppdatering.
            foreach (ShiftTarget target in Components<ShiftTarget>(scene))
            {
                Transform sign = target.transform.Find("Shift-skilt");
                if (sign != null) StyleSign(sign.gameObject, view.playerCamera);
            }
            EnsureInput(scene);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("Shift OS er klart. Eksisterende sceneplasseringer og utstyrskoblinger er beholdt.", session);
            return;
        }

        // De opprinnelige komponentene beholdes i scenen som referanse for den eldre prototypen.
        Disable(player.GetComponent<ComputerInteraction>());
        Disable(player.GetComponent<ComputerDesktop>());
        Disable(player.GetComponent<DesktopAppearance>());
        TicketTrigger legacy = player.GetComponent<TicketTrigger>();
        if (legacy != null)
        {
            Disable(legacy);
            Deactivate(legacy.ticketText == null ? null : legacy.ticketText.gameObject);
            Deactivate(legacy.shiftCompleteText);
            Deactivate(legacy.terminalPrompt);
            Deactivate(legacy.printerPrompt);
            Deactivate(legacy.serverRackPrompt);
        }
        Deactivate(RootObjects(scene).FirstOrDefault(obj => obj.name == "Computer Desktop"));

        var targets = new List<ShiftTarget>();
        GameObject computer = Find(scene, "TicketTerminal");
        GameObject printer = Find(scene, "Printer");
        GameObject server = Find(scene, "ServerRack");
        GameObject incident = Find(scene, "IncidentTerminal");
        GameObject desk = Find(scene, "WorkstationDesk");
        targets.Add(Bind(computer, EquipmentPoint.Computer, "Arbeids-PC · IT-kontoret", new Vector3(0f, 0.17f, 0f)));
        targets.Add(Bind(printer, EquipmentPoint.Printer, "Printer · møterommet", new Vector3(0f, 0.36f, 0f)));
        targets.Add(Bind(server, EquipmentPoint.Server, "Serverrack · serverrommet", Vector3.zero));
        if (!incident.activeSelf)
        {
            Undo.RecordObject(incident, "Aktiver nettverkspanelet");
            incident.SetActive(true);
        }
        targets.Add(Bind(incident, EquipmentPoint.Network, "Nettverkspanel · serverrommet", Vector3.zero));
        Mark(incident, "Nettverk", view.playerCamera);
        targets.Add(Fixture(scene, "Arbeidsstasjon 1", EquipmentPoint.Workstation, "Arbeidsstasjon 1 · IT-kontoret",
            desk.transform.position + new Vector3(-1.0f, 1.04f, 0.12f), view.playerCamera));
        targets.Add(Fixture(scene, "Ekstra skjerm", EquipmentPoint.Monitor, "Ekstra skjerm · IT-kontoret",
            desk.transform.position + new Vector3(0.95f, 1.04f, 0.06f), view.playerCamera));
        targets.Add(Fixture(scene, "Klargjøringspult", EquipmentPoint.SetupDesk, "Klargjøringspult · IT-kontoret",
            desk.transform.position + new Vector3(-1.76f, 1.04f, -1.18f), view.playerCamera));
        targets.Add(Fixture(scene, "Utstyrslager", EquipmentPoint.Storage, "Utstyrslager · IT-kontoret",
            desk.transform.position + new Vector3(1.54f, 1.04f, -1.28f), view.playerCamera));

        session = Undo.AddComponent<ShiftSession>(player);
        var time = new SerializedObject(clock);
        time.FindProperty("dayLengthInMinutes").floatValue = 20f;
        time.ApplyModifiedProperties();
        var settings = new SerializedObject(session);
        settings.FindProperty("view").objectReferenceValue = view;
        settings.FindProperty("cycle").objectReferenceValue = clock;
        var references = settings.FindProperty("targets");
        references.arraySize = targets.Count;
        for (int i = 0; i < targets.Count; i++) references.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        settings.ApplyModifiedProperties();

        EnsureInput(scene);
        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Shift OS og gameplay er koblet til SampleScene. Lagre scenen før utprøving.", session);
    }

    private static ShiftTarget Fixture(Scene scene, string name, EquipmentPoint point, string label, Vector3 position, Transform camera)
    {
        GameObject obj = RootObjects(scene).FirstOrDefault(candidate => candidate.name == name);
        if (obj == null)
        {
            obj = WallClockSetup.CreateObject(name, scene);
            obj.transform.position = position;
        }
        Mark(obj, name, camera);
        return Bind(obj, point, label, Vector3.zero);
    }

    private static void Mark(GameObject owner, string label, Transform camera)
    {
        if (owner.transform.Find("Shift-skilt") != null) return;
        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Undo.RegisterCreatedObjectUndo(marker, "Lag utstyrsmarkør");
        marker.name = "Shift-markør";
        Undo.SetTransformParent(marker.transform, owner.transform, false, "Plasser utstyrsmarkør");
        marker.transform.localPosition = Vector3.zero;
        marker.transform.localScale = new Vector3(0.32f, 0.30f, 0.25f);
        Undo.DestroyObjectImmediate(marker.GetComponent<BoxCollider>());
        Material shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/Blue.mat");
        if (shared != null) marker.GetComponent<MeshRenderer>().sharedMaterial = shared;

        GameObject sign = new GameObject("Shift-skilt", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(sign, "Lag utstyrsskilt");
        Undo.SetTransformParent(sign.transform, owner.transform, false, "Plasser utstyrsskilt");
        sign.transform.localPosition = Vector3.up * 0.28f;
        var text = Undo.AddComponent<TextMeshPro>(sign);
        text.text = label;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(2f, 0.42f);
        StyleSign(sign, camera);
    }

    private static void StyleSign(GameObject sign, Transform camera)
    {
        TextMeshPro text = sign.GetComponent<TextMeshPro>();
        if (text == null || sign.GetComponent<ShiftWorldLabel>() != null) return;

        Undo.RecordObject(text, "Tilpass utstyrsskilt");
        text.fontSize = 1.65f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color32(224, 235, 245, 235);
        Disable(sign.GetComponent<FaceCamera>());
        var facing = new SerializedObject(Undo.AddComponent<ShiftWorldLabel>(sign));
        facing.FindProperty("playerCamera").objectReferenceValue = camera;
        facing.ApplyModifiedProperties();
    }

    private static ShiftTarget Bind(GameObject obj, EquipmentPoint point, string label, Vector3 offset)
    {
        ShiftTarget target = obj.GetComponent<ShiftTarget>();
        if (target == null)
        {
            target = Undo.AddComponent<ShiftTarget>(obj);
            target.Configure(point, label, obj.transform.InverseTransformVector(offset));
        }
        return target;
    }

    private static void EnsureInput(Scene scene)
    {
        EventSystem system = Components<EventSystem>(scene).FirstOrDefault();
        if (system == null) system = Undo.AddComponent<EventSystem>(WallClockSetup.CreateObject("EventSystem", scene));
        if (system.GetComponent<BaseInputModule>() == null) Undo.AddComponent<StandaloneInputModule>(system.gameObject);
    }

    private static GameObject Find(Scene scene, string name)
        => RootObjects(scene).Single(obj => obj.name == name);

    private static GameObject[] RootObjects(Scene scene) => scene.GetRootGameObjects();

    private static IEnumerable<T> Components<T>(Scene scene) where T : Component
        => RootObjects(scene).SelectMany(obj => obj.GetComponentsInChildren<T>(true));

    private static void Disable(Behaviour component)
    {
        if (component == null || !component.enabled) return;
        Undo.RecordObject(component, "Deaktiver eldre oppgavesystem");
        component.enabled = false;
    }

    private static void Deactivate(GameObject obj)
    {
        if (obj == null || !obj.activeSelf) return;
        Undo.RecordObject(obj, "Skjul eldre grensesnitt");
        obj.SetActive(false);
    }
}
