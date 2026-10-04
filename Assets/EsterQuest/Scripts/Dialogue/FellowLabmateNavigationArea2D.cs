using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class FellowLabmateNavigationArea2D : MonoBehaviour
{
    [SerializeField] private BoxCollider2D walkableBounds;
    [SerializeField] private float nodeSize = 0.5f;
    [SerializeField] private LayerMask obstacleMask = 1;

    public Bounds Bounds => walkableBounds != null
        ? walkableBounds.bounds
        : new Bounds(transform.position, Vector3.zero);
    public float NodeSize => nodeSize;
    public LayerMask ObstacleMask => obstacleMask;

    public void Configure(
        BoxCollider2D bounds,
        float graphNodeSize,
        LayerMask obstacles)
    {
        walkableBounds = bounds;
        nodeSize = Mathf.Max(0.2f, graphNodeSize);
        obstacleMask = obstacles;
    }

    public bool Validate(out string error)
    {
        if (walkableBounds == null || !walkableBounds.isTrigger)
        {
            error = "Navigation bounds need a trigger BoxCollider2D.";
            return false;
        }

        if (walkableBounds.bounds.size.x < nodeSize * 2f ||
            walkableBounds.bounds.size.y < nodeSize * 2f)
        {
            error = "Navigation bounds are too small for the grid.";
            return false;
        }

        if (obstacleMask.value == 0)
        {
            error = "Navigation needs a 2D obstacle layer mask.";
            return false;
        }

        error = string.Empty;
        return true;
    }
}
