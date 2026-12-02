using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
[RequireComponent(typeof(CanvasRenderer))]
internal sealed class JournalNotebookMark : MaskableGraphic
{
    private Vector2[] points;
    private float strokeWidth;
    private bool arrow;

    internal void SetPath(Vector2[] path, float width = 0f, bool arrowhead = false)
    {
        points = path;
        strokeWidth = width;
        arrow = arrowhead;
        raycastTarget = false;
        SetAllDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (points == null || points.Length < 2) return;

        if (strokeWidth <= 0f)
        {
            // Paper edges have shallow notches that are visible from the center of the insert.
            Vector2 center = new Vector2(rectTransform.rect.width, rectTransform.rect.height) * 0.5f;
            AddVertex(mesh, center);
            for (int i = 0; i < points.Length; i++)
                AddVertex(mesh, points[i]);
            for (int i = 0; i < points.Length; i++)
                mesh.AddTriangle(0, i + 1, (i + 1) % points.Length + 1);
            return;
        }

        AddStroke(mesh, points);
        if (arrow)
        {
            Vector2 tip = points[points.Length - 1];
            Vector2 direction = (tip - points[points.Length - 2]).normalized;
            Vector2 side = new Vector2(-direction.y, direction.x) * 3.8f;
            Vector2 basePoint = tip - direction * 6f;
            AddStroke(mesh, new[] { basePoint + side, tip, basePoint - side });
        }
    }

    private void AddStroke(VertexHelper mesh, Vector2[] path)
    {
        int first = mesh.currentVertCount;
        for (int i = 0; i < path.Length; i++)
        {
            Vector2 tangent = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            Vector2 offset = new Vector2(-tangent.y, tangent.x) * (strokeWidth * 0.5f);
            AddVertex(mesh, path[i] + offset);
            AddVertex(mesh, path[i] - offset);
            if (i == 0) continue;
            int pair = first + 2*i;
            mesh.AddTriangle(pair - 2, pair - 1, pair);
            mesh.AddTriangle(pair, pair - 1, pair + 1);
        }
    }

    private void AddVertex(VertexHelper mesh, Vector2 point) =>
        mesh.AddVert(new Vector3(point.x, -point.y), color, Vector2.zero);
}
