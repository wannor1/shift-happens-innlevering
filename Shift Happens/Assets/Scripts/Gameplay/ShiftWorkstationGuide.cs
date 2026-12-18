using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class ShiftWorkstationGuide
{
    private const float OutlineWidth = 0.025f;
    private const float OutlineLift = 0.025f;

    private readonly Dictionary<ShiftTarget, Renderer> desks = new Dictionary<ShiftTarget, Renderer>();
    private readonly LineRenderer outline;
    private readonly Material material;
    private readonly Vector3[] corners = new Vector3[4];
    private Renderer shownDesk;

    public ShiftWorkstationGuide(Transform owner, IEnumerable<ShiftTarget> targets)
    {
        var tops = new List<Renderer>();
        foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            if (renderer.gameObject.scene != owner.gameObject.scene || !IsDeskName(renderer.name)) continue;
            Vector3 size = renderer.localBounds.size;
            Transform part = renderer.transform;
            if (part.TransformVector(Vector3.right * size.x).magnitude >= 0.35f
                && part.TransformVector(Vector3.forward * size.z).magnitude >= 0.35f
                && part.TransformVector(Vector3.up * size.y).magnitude <= 0.45f)
                tops.Add(renderer);
        }

        foreach (ShiftTarget target in targets)
        {
            if (target.Point != EquipmentPoint.Workstation) continue;
            HideChild(target, "Shift-markør");
            HideChild(target, "Shift-skilt");
            desks.Add(target, target.WorkstationTop != null ? target.WorkstationTop : FindDesk(target.Anchor, tops));
        }

        Shader shader = Resources.Load<Shader>("ShiftGameplay/DeskOutline");
        if (desks.Count == 0 || shader == null) return;
        material = new Material(shader);
        var marker = new GameObject("Aktiv pultkant");
        // En egen rot hindrer at skalering eller bevegelse hos spilleren endrer streken.
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(marker, owner.gameObject.scene);
        outline = marker.AddComponent<LineRenderer>();
        outline.sharedMaterial = material;
        outline.positionCount = corners.Length;
        outline.loop = true;
        outline.useWorldSpace = true;
        outline.widthMultiplier = OutlineWidth;
        outline.numCornerVertices = 2;
        outline.shadowCastingMode = ShadowCastingMode.Off;
        outline.receiveShadows = false;
        outline.enabled = false;
    }

    public Renderer GetDesk(ShiftTarget target)
        => target != null && desks.TryGetValue(target, out Renderer desk) ? desk : null;

    public void Show(ShiftTarget target)
    {
        if (outline == null) return;
        Renderer next = GetDesk(target);
        if (shownDesk == next && outline.enabled == (next != null)) return;
        shownDesk = next;
        outline.enabled = next != null;
        if (next == null) return;

        Bounds bounds = next.localBounds;
        Vector3 min = bounds.min;
        Vector3 max = bounds.max;
        corners[0] = LiftedCorner(next.transform, min.x, max.y, min.z);
        corners[1] = LiftedCorner(next.transform, max.x, max.y, min.z);
        corners[2] = LiftedCorner(next.transform, max.x, max.y, max.z);
        corners[3] = LiftedCorner(next.transform, min.x, max.y, max.z);
        outline.SetPositions(corners);
    }

    public void Dispose()
    {
        if (outline != null) UnityEngine.Object.Destroy(outline.gameObject);
        if (material != null) UnityEngine.Object.Destroy(material);
    }

    private static bool IsDeskName(string name) => name.Equals("table", StringComparison.OrdinalIgnoreCase)
        || name.StartsWith("table ", StringComparison.OrdinalIgnoreCase);

    private static void HideChild(ShiftTarget target, string name)
    {
        Transform child = target.transform.Find(name);
        if (child != null) child.gameObject.SetActive(false);
    }

    private static Vector3 LiftedCorner(Transform top, float x, float y, float z)
        => top.TransformPoint(new Vector3(x, y, z)) + top.up * OutlineLift;

    private static Renderer FindDesk(Vector3 anchor, List<Renderer> tops)
    {
        Renderer nearest = null;
        float best = 1.6f * 1.6f;
        foreach (Renderer top in tops)
        {
            Bounds bounds = top.localBounds;
            Vector3 offset = LiftedCorner(top.transform, bounds.center.x, bounds.max.y, bounds.center.z) - anchor;
            // Plasseringen ved pulten avgjør koblingen, også når bordnumrene avviker.
            if (Mathf.Abs(offset.y) > 0.75f || offset.sqrMagnitude >= best) continue;
            best = offset.sqrMagnitude;
            nearest = top;
        }
        return nearest;
    }
}
