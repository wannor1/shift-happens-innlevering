using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DayNightCycleSetup
{
    [MenuItem("Døgn syklus/Sett opp dag-natt-syklus")]
    public static void SetUp()
    {
        // Oppsettet gjelder hovedscenen og kjøres utenfor Play Mode.
        Scene scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogWarning("Åpne SampleScene og stopp Play Mode før dag–natt-oppsettet kjøres.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sett opp dag–natt-syklus");

        // Gjenbruker scenens lys og tidligere oppsett uten å lage duplikater.
        DayNightCycle cycle = FindInScene<DayNightCycle>(scene);
        if (cycle == null)
        {
            GameObject cycleObject = CreateObject("Day Night Cycle", scene);
            cycle = Undo.AddComponent<DayNightCycle>(cycleObject);
        }

        Light sun = FindLight(scene, "Directional Light");
        if (sun == null)
        {
            GameObject sunObject = CreateObject("Directional Light", scene);
            sun = Undo.AddComponent<Light>(sunObject);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
        }

        Undo.RecordObject(sun, "Klargjør sollys");
        sun.lightmapBakeType = LightmapBakeType.Realtime;
        AssignReference(cycle, "sun", sun);
        AssignReference(cycle, "fillLight", FindLight(scene, "Fill Light"));

        // Klokken leses fra en fast veggklokke i stedet for et HUD.
        WallClockSetup.CreateOrUpdate(scene, cycle);

        // Lar oppsettet lagres sammen med andre sceneendringer og angres med Undo.
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = cycle.gameObject;
        Debug.Log("Dag–natt-syklusen er satt opp. Lagre scenen med Ctrl+S og trykk Play. " +
                  "Veggklokken kan plasseres på ønsket vegg. Start Hour og Day Length In Minutes " +
                  "kan justeres på Day Night Cycle.", cycle);
    }

    private static GameObject CreateObject(string name, Scene scene, params System.Type[] components)
    {
        GameObject created = new GameObject(name, components);
        SceneManager.MoveGameObjectToScene(created, scene);
        Undo.RegisterCreatedObjectUndo(created, "Opprett " + name);
        return created;
    }

    private static T FindInScene<T>(Scene scene) where T : Component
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

    private static Light FindLight(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Light light in root.GetComponentsInChildren<Light>(true))
            {
                if (light.name == name && light.type == LightType.Directional)
                {
                    return light;
                }
            }
        }

        return null;
    }

    private static void AssignReference(Object target, string propertyName, Object value)
    {
        // SerializedObject lagrer koblinger på samme måte som Inspector.
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(propertyName).objectReferenceValue = value;
        serialized.ApplyModifiedProperties();
    }
}
