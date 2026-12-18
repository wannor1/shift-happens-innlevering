using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class WallClockSetup
{
    [MenuItem("Døgn syklus/Lag veggklokke")]
    public static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogWarning("Åpne SampleScene og stopp Play Mode før veggklokken settes opp.");
            return;
        }

        DayNightCycle cycle = FindInScene<DayNightCycle>(scene);
        if (cycle == null)
        {
            Debug.LogWarning("Kjør Døgn syklus -> Sett opp dag-natt-syklus først.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sett opp veggklokke");
        GameObject wallClock = CreateOrUpdate(scene, cycle);
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = wallClock;
        Debug.Log("Veggklokken er klar. Plasser Wall Clock på ønsket vegg, og lagre scenen med Ctrl+S.", wallClock);
    }

    public static GameObject CreateOrUpdate(Scene scene, DayNightCycle cycle)
    {
        HideLegacyHud(scene);

        // Gjenbruker veggklokken uten å flytte en plassering som allerede er valgt.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
            {
                if (candidate.name != "Wall Clock")
                {
                    continue;
                }

                GameClockDisplay existingDisplay = candidate.GetComponentInChildren<GameClockDisplay>(true);
                if (existingDisplay != null)
                {
                    AssignReference(existingDisplay, "cycle", cycle);
                    return candidate.gameObject;
                }
            }
        }

        GameObject wallClock = CreateObject("Wall Clock", scene);
        PlaceNearPlayer(wallClock, scene);

        // En enkel ramme og skjerm gir en fysisk klokke som kan flyttes samlet.
        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = "Frame";
        SceneManager.MoveGameObjectToScene(frame, scene);
        Undo.RegisterCreatedObjectUndo(frame, "Opprett klokkeramme");
        Undo.SetTransformParent(frame.transform, wallClock.transform, "Plasser klokkeramme");
        frame.transform.localPosition = new Vector3(0f, 0f, 0.06f);
        frame.transform.localRotation = Quaternion.identity;
        frame.transform.localScale = new Vector3(1.25f, 0.5f, 0.1f);

        GameObject screen = CreateObject("Clock Screen", scene, typeof(RectTransform));
        Undo.SetTransformParent(screen.transform, wallClock.transform, "Plasser klokkeskjerm");
        RectTransform screenRect = (RectTransform)screen.transform;
        screenRect.localPosition = Vector3.zero;
        screenRect.localRotation = Quaternion.identity;
        screenRect.localScale = Vector3.one * 0.0025f;
        screenRect.sizeDelta = new Vector2(440f, 160f);
        Canvas canvas = Undo.AddComponent<Canvas>(screen);
        canvas.renderMode = RenderMode.WorldSpace;
        Image background = Undo.AddComponent<Image>(screen);
        background.color = new Color(0.015f, 0.025f, 0.025f, 1f);
        background.raycastTarget = false;

        GameObject textObject = CreateObject("Clock Text", scene, typeof(RectTransform));
        Undo.SetTransformParent(textObject.transform, screen.transform, "Plasser klokketekst");
        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.localScale = Vector3.one;
        textRect.localRotation = Quaternion.identity;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(12f, 8f);
        textRect.offsetMax = new Vector2(-12f, -8f);
        textRect.anchoredPosition3D = Vector3.zero;
        TextMeshProUGUI text = Undo.AddComponent<TextMeshProUGUI>(textObject);
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 100f;
        text.color = new Color(0.65f, 1f, 0.8f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        int minute = cycle.MinuteOfDay;
        text.text = $"{minute / 60:00}:{minute % 60:00}";

        GameClockDisplay display = Undo.AddComponent<GameClockDisplay>(screen);
        AssignReference(display, "cycle", cycle);
        AssignReference(display, "clockText", text);
        return wallClock;
    }

    internal static void HideLegacyHud(Scene scene)
    {
        // Beholder den gamle HUD-klokken avslått slik at oppsettet kan angres.
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Canvas legacyCanvas in root.GetComponentsInChildren<Canvas>(true))
            {
                if (legacyCanvas.name == "Day Night HUD")
                {
                    Undo.RecordObject(legacyCanvas.gameObject, "Skjul tidligere HUD-klokke");
                    legacyCanvas.gameObject.SetActive(false);
                }
            }
        }
    }

    internal static void PlaceNearPlayer(GameObject wallClock, Scene scene)
    {
        // Første plassering er synlig foran kameraet; klokken følger ikke spilleren.
        Camera camera = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Camera candidate in root.GetComponentsInChildren<Camera>(true))
            {
                if (candidate.CompareTag("MainCamera"))
                {
                    camera = candidate;
                    break;
                }
            }
        }

        if (camera == null)
        {
            wallClock.transform.position = new Vector3(0f, 2f, 4f);
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        if (forward.sqrMagnitude < 0.01f)
        {
            forward = Vector3.forward;
        }

        wallClock.transform.position = camera.transform.position + forward * 2f;
        wallClock.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
    }

    internal static GameObject CreateObject(string name, Scene scene, params System.Type[] components)
    {
        GameObject created = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(created, scene);
        Undo.RegisterCreatedObjectUndo(created, "Opprett " + name);
        return created;
    }

    internal static T FindInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            T component = root.GetComponentInChildren<T>(true);
            if (component != null)
            {
                return component;
            }
        }

        return null;
    }

    internal static void AssignReference(Object target, string propertyName, Object value)
    {
        // Lagrer komponentkoblingene på samme måte som Inspector.
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }
}
