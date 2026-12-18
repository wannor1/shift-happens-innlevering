using UnityEngine;
using UnityEngine.UI;

internal enum ShiftGlyph
{
    Ticket, Web, Shield, Settings, Start, Exit, Minimize, Maximize, Restore, Close, Back, Package, Badge,
    Account, Update, Performance
}

// Tegner de små symbolene med samme strek og uten avhengighet av et ikonfontsett.
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class ShiftDesktopGlyph : MaskableGraphic
{
    private ShiftGlyph glyph;

    public static ShiftDesktopGlyph Add(Transform parent, ShiftGlyph symbol, Color color)
    {
        GameObject iconObject = ShiftUi.Rect(parent, "Piktogram").gameObject;
        iconObject.AddComponent<CanvasRenderer>();
        var icon = iconObject.AddComponent<ShiftDesktopGlyph>();
        icon.SetGlyph(symbol);
        icon.color = color;
        icon.raycastTarget = false;
        return icon;
    }

    public void SetGlyph(ShiftGlyph symbol)
    {
        glyph = symbol;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        switch (glyph)
        {
            case ShiftGlyph.Ticket:
                Path(mesh, true, (5, 3), (15, 3), (19, 7), (19, 21), (5, 21));
                Path(mesh, false, (15, 3), (15, 7), (19, 7));
                Path(mesh, false, (8, 11), (15, 11));
                Path(mesh, false, (8, 15), (14, 15));
                break;
            case ShiftGlyph.Web:
                Circle(mesh, 12, 12, 8, 8);
                Circle(mesh, 12, 12, 4, 8);
                Path(mesh, false, (4, 12), (20, 12));
                break;
            case ShiftGlyph.Shield:
                Path(mesh, true, (12, 3), (20, 6), (19, 14), (16, 18), (12, 21), (8, 18), (5, 14), (4, 6));
                Path(mesh, false, (8, 12), (11, 15), (16, 9));
                break;
            case ShiftGlyph.Settings:
                Path(mesh, true, (10, 3), (14, 3), (15, 6), (18, 5), (20, 8), (18, 11), (20, 15),
                    (18, 18), (15, 17), (14, 21), (10, 21), (9, 17), (6, 18), (4, 15), (6, 11), (4, 8), (6, 5), (9, 6));
                Circle(mesh, 12, 12, 3, 3);
                break;
            case ShiftGlyph.Start:
                Path(mesh, false, (5, 5), (19, 5));
                Path(mesh, false, (5, 12), (16, 12));
                Path(mesh, false, (5, 19), (12, 19));
                break;
            case ShiftGlyph.Exit:
                Path(mesh, false, (11, 4), (5, 4), (5, 20), (11, 20));
                Path(mesh, false, (9, 12), (21, 12));
                Path(mesh, false, (16, 7), (21, 12), (16, 17));
                break;
            case ShiftGlyph.Minimize:
                Path(mesh, false, (5, 14), (19, 14));
                break;
            case ShiftGlyph.Maximize:
                Path(mesh, true, (5, 5), (19, 5), (19, 19), (5, 19));
                break;
            case ShiftGlyph.Restore:
                Path(mesh, false, (9, 6), (9, 3), (21, 3), (21, 15), (18, 15));
                Path(mesh, true, (4, 8), (16, 8), (16, 20), (4, 20));
                break;
            case ShiftGlyph.Close:
                Path(mesh, false, (6, 6), (18, 18));
                Path(mesh, false, (18, 6), (6, 18));
                break;
            case ShiftGlyph.Back:
                Path(mesh, false, (12, 6), (6, 12), (12, 18));
                Path(mesh, false, (6, 12), (20, 12));
                break;
            case ShiftGlyph.Package:
                Path(mesh, true, (4, 7), (12, 3), (20, 7), (20, 17), (12, 21), (4, 17));
                Path(mesh, false, (4, 7), (12, 11), (20, 7));
                Path(mesh, false, (12, 11), (12, 21));
                break;
            case ShiftGlyph.Badge:
                Disc(mesh);
                break;
            case ShiftGlyph.Account:
                Circle(mesh, 12, 8, 3, 3);
                Path(mesh, false, (5, 20), (5, 17), (8, 14), (16, 14), (19, 17), (19, 20));
                break;
            case ShiftGlyph.Update:
                Path(mesh, false, (5, 11), (5, 8), (8, 5), (16, 5), (19, 8), (19, 11));
                Path(mesh, false, (16, 9), (19, 12), (22, 9));
                Path(mesh, false, (19, 14), (19, 17), (16, 20), (8, 20), (5, 17), (5, 14));
                Path(mesh, false, (2, 16), (5, 13), (8, 16));
                break;
            case ShiftGlyph.Performance:
                Path(mesh, false, (3, 20), (21, 20));
                Path(mesh, false, (4, 15), (9, 10), (13, 13), (20, 5));
                Path(mesh, false, (15, 5), (20, 5), (20, 10));
                break;
        }
    }

    private void Path(VertexHelper mesh, bool closed, params (float x, float y)[] points)
    {
        for (int i = 1; i < points.Length; i++) Stroke(mesh, Point(points[i - 1]), Point(points[i]));
        if (closed) Stroke(mesh, Point(points[points.Length - 1]), Point(points[0]));
    }

    private void Circle(VertexHelper mesh, float x, float y, float radiusX, float radiusY)
    {
        const int sides = 24;
        Vector2 previous = Point((x + radiusX, y));
        for (int i = 1; i <= sides; i++)
        {
            float angle = 2f * Mathf.PI * i / sides;
            Vector2 next = Point((x + Mathf.Cos(angle) * radiusX, y + Mathf.Sin(angle) * radiusY));
            Stroke(mesh, previous, next);
            previous = next;
        }
    }

    private void Disc(VertexHelper mesh)
    {
        const int sides = 24;
        mesh.AddVert(Point((12f, 12f)), color, Vector2.zero);
        for (int side = 0; side <= sides; side++)
        {
            float angle = side * 2f * Mathf.PI / sides;
            mesh.AddVert(Point((12f + 12f * Mathf.Cos(angle), 12f + 12f * Mathf.Sin(angle))), color, Vector2.zero);
            if (side > 0) mesh.AddTriangle(0, side, side + 1);
        }
    }

    private Vector2 Point((float x, float y) point)
    {
        Rect rect = GetPixelAdjustedRect();
        float side = Mathf.Min(rect.width, rect.height);
        return rect.center + new Vector2(point.x - 12f, 12f - point.y) * (side / 24f);
    }

    private void Stroke(VertexHelper mesh, Vector2 from, Vector2 to)
    {
        Vector2 delta = to - from;
        Vector2 normal = new Vector2(-delta.y, delta.x).normalized * (GetPixelAdjustedRect().width / 30f);
        int first = mesh.currentVertCount;
        mesh.AddVert(from - normal, color, Vector2.zero);
        mesh.AddVert(from + normal, color, Vector2.zero);
        mesh.AddVert(to + normal, color, Vector2.zero);
        mesh.AddVert(to - normal, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }
}
