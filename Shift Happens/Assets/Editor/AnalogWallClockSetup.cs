using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class AnalogWallClockSetup
{
    [MenuItem("Døgn syklus/Lag rund veggklokke")]
    public static void SetUp()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/Scenes/SampleScene.unity")
        {
            Debug.LogWarning("Åpne SampleScene og stopp Play Mode før den runde klokken settes opp.");
            return;
        }

        DayNightCycle cycle = WallClockSetup.FindInScene<DayNightCycle>(scene);
        if (cycle == null)
        {
            Debug.LogWarning("Kjør Døgn syklus -> Sett opp dag-natt-syklus først.");
            return;
        }

        Undo.IncrementCurrentGroup();
        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Sett opp rund veggklokke");
        WallClockSetup.HideLegacyHud(scene);

        // Gjenbruker en analog klokke som allerede er plassert, også under en vegg.
        AnalogWallClock existing = WallClockSetup.FindInScene<AnalogWallClock>(scene);
        if (existing != null)
        {
            WallClockSetup.AssignReference(existing, "cycle", cycle);
            FinishSetup(scene, existing.gameObject, undoGroup);
            return;
        }

        Material frameMaterial = GetMaterial("Analog Frame", new Color(0.045f, 0.05f, 0.06f));
        Material faceMaterial = GetMaterial("Analog Face", new Color(0.94f, 0.93f, 0.88f));
        Material inkMaterial = GetMaterial("Analog Ink", new Color(0.035f, 0.04f, 0.045f));
        GameObject clock = WallClockSetup.CreateObject("Analog Wall Clock", scene);
        WallClockSetup.PlaceNearPlayer(clock, scene);

        // Runde sylindre gir ramme og urskive, med forsiden mot lokal minus Z.
        CreateDisk("Frame", clock.transform, 1.1f, 0.12f, 0.06f, frameMaterial, scene);
        CreateDisk("Dial", clock.transform, 1f, 0.02f, -0.01f, faceMaterial, scene);
        BoxCollider bodyCollider = Undo.AddComponent<BoxCollider>(clock);
        bodyCollider.center = new Vector3(0f, 0f, 0.06f);
        bodyCollider.size = new Vector3(1.1f, 1.1f, 0.12f);

        GameObject markers = WallClockSetup.CreateObject("Minute Marks", scene);
        Undo.SetTransformParent(markers.transform, clock.transform, "Plasser minuttstreker");
        markers.transform.localPosition = Vector3.zero;
        markers.transform.localRotation = Quaternion.identity;

        // Lengre streker markerer timene; de korte markerer de øvrige minuttene.
        for (int minute = 0; minute < 60; minute++)
        {
            bool hourMark = minute % 5 == 0;
            float angle = minute * 6f;
            float radians = angle * Mathf.Deg2Rad;
            GameObject mark = CreateShape("Mark " + minute, PrimitiveType.Cube, markers.transform, inkMaterial, scene);
            mark.transform.localPosition = new Vector3(Mathf.Sin(radians) * 0.45f, Mathf.Cos(radians) * 0.45f, -0.027f);
            mark.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
            mark.transform.localScale = new Vector3(hourMark ? 0.018f : 0.008f, hourMark ? 0.065f : 0.025f, 0.008f);
        }

        CreateNumbers(clock.transform, scene);
        Transform hourHand = CreateHand("Hour Hand", clock.transform, 0.28f, 0.045f, -0.055f, inkMaterial, scene);
        Transform minuteHand = CreateHand("Minute Hand", clock.transform, 0.38f, 0.025f, -0.078f, inkMaterial, scene);
        CreateDisk("Center Cap", clock.transform, 0.075f, 0.016f, -0.095f, inkMaterial, scene);

        AnalogWallClock display = Undo.AddComponent<AnalogWallClock>(clock);
        WallClockSetup.AssignReference(display, "cycle", cycle);
        WallClockSetup.AssignReference(display, "hourHand", hourHand);
        WallClockSetup.AssignReference(display, "minuteHand", minuteHand);
        display.SetTime(cycle.Hour);
        FinishSetup(scene, clock, undoGroup);
    }

    private static void CreateNumbers(Transform parent, Scene scene)
    {
        // Tallene ligger fast på urskiven og vender ikke etter kameraet.
        GameObject labels = WallClockSetup.CreateObject("Numbers", scene, typeof(RectTransform));
        Undo.SetTransformParent(labels.transform, parent, "Plasser tallskive");
        RectTransform canvasRect = (RectTransform)labels.transform;
        canvasRect.localPosition = new Vector3(0f, 0f, -0.035f);
        canvasRect.localRotation = Quaternion.identity;
        canvasRect.localScale = Vector3.one * 0.001f;
        canvasRect.sizeDelta = new Vector2(1000f, 1000f);
        Canvas canvas = Undo.AddComponent<Canvas>(labels);
        canvas.renderMode = RenderMode.WorldSpace;

        for (int number = 1; number <= 12; number++)
        {
            float radians = number * 30f * Mathf.Deg2Rad;
            GameObject label = WallClockSetup.CreateObject(number.ToString(), scene, typeof(RectTransform));
            Undo.SetTransformParent(label.transform, labels.transform, "Plasser timetall");
            RectTransform rect = (RectTransform)label.transform;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = rect.anchorMin;
            rect.sizeDelta = new Vector2(140f, 120f);
            rect.anchoredPosition3D = new Vector3(Mathf.Sin(radians) * 340f, Mathf.Cos(radians) * 340f, 0f);
            TextMeshProUGUI text = Undo.AddComponent<TextMeshProUGUI>(label);
            text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = 88f;
            text.color = new Color(0.04f, 0.045f, 0.05f);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.text = number.ToString();
        }
    }

    private static Transform CreateHand(string name, Transform parent, float length, float width, float depth, Material material, Scene scene)
    {
        // Eget dreiepunkt i midten lar viseren rotere uten å flytte urskiven.
        GameObject pivot = WallClockSetup.CreateObject(name, scene);
        Undo.SetTransformParent(pivot.transform, parent, "Plasser viser");
        pivot.transform.localPosition = new Vector3(0f, 0f, depth);
        pivot.transform.localRotation = Quaternion.identity;
        GameObject shape = CreateShape("Hand", PrimitiveType.Cube, pivot.transform, material, scene);
        shape.transform.localPosition = new Vector3(0f, length * 0.5f - 0.025f, 0f);
        shape.transform.localRotation = Quaternion.identity;
        shape.transform.localScale = new Vector3(width, length, 0.014f);
        return pivot.transform;
    }

    private static void CreateDisk(string name, Transform parent, float diameter, float thickness, float depth, Material material, Scene scene)
    {
        GameObject disk = CreateShape(name, PrimitiveType.Cylinder, parent, material, scene);
        disk.transform.localPosition = new Vector3(0f, 0f, depth);
        disk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        disk.transform.localScale = new Vector3(diameter, thickness * 0.5f, diameter);
    }

    private static GameObject CreateShape(string name, PrimitiveType type, Transform parent, Material material, Scene scene)
    {
        GameObject shape = GameObject.CreatePrimitive(type);
        shape.name = name;
        SceneManager.MoveGameObjectToScene(shape, scene);
        Undo.RegisterCreatedObjectUndo(shape, "Opprett " + name);
        Undo.SetTransformParent(shape.transform, parent, "Plasser " + name);

        // Bare klokkekroppen trenger collider; små dekorasjoner skal ikke blokkere spilleren.
        Collider collider = shape.GetComponent<Collider>();
        if (collider != null)
        {
            Undo.DestroyObjectImmediate(collider);
        }

        Renderer renderer = shape.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return shape;
    }

    private static Material GetMaterial(string name, Color color)
    {
        // Materialressurser gjør at fargene bevares når scenen åpnes på nytt.
        if (!AssetDatabase.IsValidFolder("Assets/Material")) AssetDatabase.CreateFolder("Assets", "Material");
        if (!AssetDatabase.IsValidFolder("Assets/Material/Clocks")) AssetDatabase.CreateFolder("Assets/Material", "Clocks");
        string path = "Assets/Material/Clocks/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.color = color;
            material.SetFloat("_Smoothness", 0.25f);
            AssetDatabase.CreateAsset(material, path);
        }

        return material;
    }

    private static void FinishSetup(Scene scene, GameObject clock, int undoGroup)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = clock;
        Debug.Log("Den runde klokken er klar. Plasser Analog Wall Clock på ønsket vegg, og lagre med Ctrl+S.", clock);
    }
}
