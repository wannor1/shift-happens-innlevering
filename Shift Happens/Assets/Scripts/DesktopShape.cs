using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class DesktopShape : MaskableGraphic
{
    public enum ShapeKind { RoundedRectangle, Circle, Pear, Gear }
    [SerializeField] private ShapeKind shape;
    [SerializeField] private float cornerRadius = 12f;

    protected override void OnEnable()
    {
        // Alle egendefinerte UI-figurer trenger en renderer før de registreres for klikk.
        if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
        base.OnEnable();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (shape == ShapeKind.Pear)
        {
            // To overlappende ovaler, stilk og blad gir et enkelt pæresymbol.
            AddOval(mesh, rect, new Vector2(0.5f, 0.33f), new Vector2(0.34f, 0.3f));
            AddOval(mesh, rect, new Vector2(0.5f, 0.59f), new Vector2(0.19f, 0.25f));
            AddPolygon(mesh, rect, new[] { new Vector2(0.47f, 0.75f), new Vector2(0.51f, 0.99f), new Vector2(0.57f, 0.99f), new Vector2(0.54f, 0.75f) });
            AddPolygon(mesh, rect, new[] { new Vector2(0.54f, 0.82f), new Vector2(0.64f, 0.99f), new Vector2(0.85f, 0.96f), new Vector2(0.72f, 0.82f) });
            return;
        }
        if (shape == ShapeKind.Circle)
        {
            AddOval(mesh, rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            return;
        }
        if (shape == ShapeKind.Gear)
        {
            List<Vector2> points = new List<Vector2>();
            for (int index = 0; index < 64; index++)
            {
                float angle = index * Mathf.PI * 2f / 64f;
                float radius = index % 8 < 4 ? 0.48f : 0.37f;
                points.Add(new Vector2(0.5f + Mathf.Cos(angle) * radius, 0.5f + Mathf.Sin(angle) * radius));
            }
            AddPolygon(mesh, rect, points);
            return;
        }

        // Avrundede rektangler brukes til vinduer, dock, knapper og appikoner.
        float radiusX = Mathf.Min(cornerRadius, rect.width * 0.5f) / Mathf.Max(1f, rect.width);
        float radiusY = Mathf.Min(cornerRadius, rect.height * 0.5f) / Mathf.Max(1f, rect.height);
        List<Vector2> outline = new List<Vector2>();
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 center = new Vector2(corner == 0 || corner == 3 ? 1f - radiusX : radiusX, corner < 2 ? 1f - radiusY : radiusY);
            for (int segment = 0; segment <= 8; segment++)
            {
                float angle = (corner * 90f + segment * 90f / 8f) * Mathf.Deg2Rad;
                outline.Add(center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY));
            }
        }
        AddPolygon(mesh, rect, outline);
    }

    private void AddOval(VertexHelper mesh, Rect rect, Vector2 center, Vector2 radius)
    {
        List<Vector2> points = new List<Vector2>();
        for (int index = 0; index < 48; index++)
        {
            float angle = index * Mathf.PI * 2f / 48f;
            points.Add(center + new Vector2(Mathf.Cos(angle) * radius.x, Mathf.Sin(angle) * radius.y));
        }
        AddPolygon(mesh, rect, points);
    }

    private void AddPolygon(VertexHelper mesh, Rect rect, IList<Vector2> points)
    {
        int first = mesh.currentVertCount;
        Vector2 center = Vector2.zero;
        foreach (Vector2 point in points) center += point;
        center /= points.Count;
        mesh.AddVert(new Vector3(rect.xMin + center.x * rect.width, rect.yMin + center.y * rect.height), color, Vector2.zero);
        foreach (Vector2 point in points)
            mesh.AddVert(new Vector3(rect.xMin + point.x * rect.width, rect.yMin + point.y * rect.height), color, Vector2.zero);
        for (int index = 0; index < points.Count; index++)
            mesh.AddTriangle(first, first + 1 + index, first + 1 + (index + 1) % points.Count);
    }
}
