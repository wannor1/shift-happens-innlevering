using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class ShiftOfficeSetup
{
    [MenuItem("Shift Happens/Kontor/Opprett redigerbare oppgraderingspunkter")]
    private static void Create()
    {
        if (Application.isPlaying) return;
        Scene scene = SceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();
        ShiftOfficeAnchors existing = roots.SelectMany(root => root.GetComponentsInChildren<ShiftOfficeAnchors>(true)).FirstOrDefault();
        if (existing != null) { Selection.activeGameObject = existing.gameObject; return; }
        ShiftTarget[] targets = roots.SelectMany(root => root.GetComponentsInChildren<ShiftTarget>(false)).ToArray();
        if (targets.Length == 0) { Debug.LogWarning("Åpne spillscenen før du oppretter kontorpunktene."); return; }
        var rootObject = new GameObject("Kontoroppgraderinger");
        var layout = rootObject.AddComponent<ShiftOfficeAnchors>();
        ShiftOfficeLayout.BuildDefaults(layout, targets, scene);
        Undo.RegisterCreatedObjectUndo(rootObject, "Opprett kontoroppgraderinger");
        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = rootObject;
    }
}
