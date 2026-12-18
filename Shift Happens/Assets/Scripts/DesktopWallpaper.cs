using UnityEngine;
using UnityEngine.UI;

// En enkel fargeovergang gir skrivebordet en bakgrunn uten en ekstern bildefil.
[RequireComponent(typeof(CanvasRenderer))]
public class DesktopWallpaper : MaskableGraphic
{
    private bool dark;

    protected override void OnEnable()
    {
        // Eldre sceneobjekter kan mangle rendereren selv etter at scriptet er oppdatert.
        if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
        base.OnEnable();
    }

    public void SetDarkMode(bool value)
    {
        dark = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        Color bottom = dark ? new Color(0.055f, 0.13f, 0.23f) : new Color(0.22f, 0.57f, 0.66f);
        Color top = dark ? new Color(0.12f, 0.07f, 0.23f) : new Color(0.38f, 0.29f, 0.59f);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin), bottom, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMax), top, Vector2.up);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax), top, Vector2.one);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMin), bottom, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
