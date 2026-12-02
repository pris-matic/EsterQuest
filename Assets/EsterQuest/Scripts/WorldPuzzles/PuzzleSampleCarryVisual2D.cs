using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Direction = PlayerSpriteAnimator2D.Direction;

// Selection still owns the sample. Only its art leaves the shelf or table.
internal sealed class PuzzleSampleCarryVisual2D
{
    private const float LiftDuration = 0.28f;

    private InteractableObject item;
    private SpriteRenderer sourceArt;
    private SpriteRenderer heldArt;
    private TMP_Text sourceFormula;
    private TMP_Text sourceName;
    private TMP_Text heldFormula;
    private Renderer heldFormulaRenderer;
    private Vector3 liftOrigin;
    private Quaternion liftRotation;
    private Vector3 liftScale;
    private float liftElapsed;
    private bool isPaper;

    public bool IsHolding => heldArt != null && heldArt.enabled;

    public void SyncSelection(Transform player)
    {
        var selection = PuzzleSelectionManager.Instance;
        InteractableObject next = selection != null && selection.isActiveAndEnabled
            ? selection.SelectedObject : null;
        if (next == null || !next.isActiveAndEnabled || next.gameObject.scene != SceneManager.GetActiveScene())
            next = null;
        if (ReferenceEquals(item, next)) return;

        Clear();
        item = next;
        switch (next)
        {
            case MoleculeSample paper:
                Transform art = paper.transform.Find("Room2PickupArt");
                Lift(player, art?.Find("WhiteFormulaPlaque")?.GetComponent<SpriteRenderer>(),
                    art?.Find("Formula")?.GetComponent<TMP_Text>(), true);
                TMP_Text label = art?.Find("SampleName")?.GetComponent<TMP_Text>();
                if (IsHolding && label != null && label.isActiveAndEnabled)
                {
                    sourceName = label;
                    sourceName.enabled = false;
                }
                break;
            case ProducedEsterSample jar when jar.IsActiveSample:
                Lift(player, jar.MiniatureArt, null, false);
                break;
        }
    }

    private void Lift(Transform player, SpriteRenderer original, TMP_Text formula, bool paper)
    {
        if (original == null || !original.enabled || original.sprite == null) return;
        if (heldArt == null)
        {
            var prop = new GameObject("HeldPuzzleSample");
            prop.transform.SetParent(player, false);
            heldArt = prop.AddComponent<SpriteRenderer>();
        }

        sourceArt = original;
        isPaper = paper;
        liftOrigin = original.transform.position;
        liftRotation = original.transform.rotation;
        liftScale = original.transform.lossyScale;
        liftElapsed = 0f;
        heldArt.sprite = original.sprite;
        heldArt.sharedMaterial = original.sharedMaterial;
        heldArt.color = original.color;
        heldArt.flipX = original.flipX;
        heldArt.flipY = original.flipY;
        heldArt.enabled = true;

        if (formula != null && formula.isActiveAndEnabled)
        {
            sourceFormula = formula;
            heldFormula = Object.Instantiate(formula, heldArt.transform, false);
            heldFormula.transform.localPosition = original.transform.InverseTransformPoint(formula.transform.position);
            heldFormulaRenderer = heldFormula.GetComponent<Renderer>();
            sourceFormula.enabled = false;
        }
        sourceArt.enabled = false;
    }

    public void UpdatePose(SpriteRenderer playerArt, Direction facing, int walkFrame, float deltaTime)
    {
        if (!IsHolding || playerArt.sprite == null) return;

        // Follow the raised palms across the frames of each carry pose.
        float pixel = Mathf.Abs(playerArt.transform.lossyScale.y) / playerArt.sprite.pixelsPerUnit;
        float gripX = facing switch
        {
            Direction.Left => isPaper ? 2f : 4f,
            Direction.Right => isPaper ? -2f : -4f,
            Direction.Up => isPaper ? 0f : -4f,
            _ => isPaper ? 0f : 4f
        };
        float angle = GetAngle(facing);
        Vector2 size = heldArt.sprite.bounds.size;
        float targetScale = pixel * (isPaper ? 16f : 13f) / Mathf.Max(size.x, size.y);
        float radians = angle * Mathf.Deg2Rad;
        float halfHeight = 0.5f * targetScale *
            (Mathf.Abs(Mathf.Sin(radians)) * size.x + Mathf.Abs(Mathf.Cos(radians)) * size.y);
        Vector3 target = playerArt.bounds.center;
        target.x += gripX * pixel;
        target.y = playerArt.bounds.max.y + halfHeight - (walkFrame == 0 ? 6.5f : 6f) * pixel;
        target.z = playerArt.transform.position.z - 0.02f;

        liftElapsed = Mathf.Min(LiftDuration, liftElapsed + Mathf.Max(0f, deltaTime));
        float blend = Mathf.SmoothStep(0f, 1f, liftElapsed / LiftDuration);
        Vector3 position = Vector3.Lerp(liftOrigin, target, blend);
        position.y += 3f * pixel * Mathf.Sin(Mathf.PI * blend);
        Vector3 worldScale = Vector3.Lerp(liftScale, new Vector3(targetScale, targetScale, 1f), blend);
        Transform prop = heldArt.transform;
        prop.SetPositionAndRotation(position, Quaternion.Slerp(liftRotation, Quaternion.Euler(0f, 0f, angle), blend));
        Vector3 parentScale = prop.parent.lossyScale;
        prop.localScale = new Vector3(worldScale.x / parentScale.x, worldScale.y / parentScale.y, 1f);
        heldArt.sortingLayerID = playerArt.sortingLayerID;
        heldArt.sortingOrder = playerArt.sortingOrder + 1;
        if (heldFormulaRenderer != null)
        {
            heldFormulaRenderer.sortingLayerID = heldArt.sortingLayerID;
            heldFormulaRenderer.sortingOrder = heldArt.sortingOrder + 1;
        }
    }

    private float GetAngle(Direction facing) => facing switch
    {
        Direction.Right => isPaper ? 90f : -12f,
        Direction.Up => isPaper ? 180f : 6f,
        Direction.Left => isPaper ? -90f : 12f,
        _ => 0f
    };

    public void Clear()
    {
        if (sourceArt != null) sourceArt.enabled = true;
        if (sourceFormula != null) sourceFormula.enabled = true;
        if (sourceName != null) sourceName.enabled = true;
        if (heldArt != null)
        {
            heldArt.enabled = false;
            heldArt.sprite = null;
        }
        if (heldFormula != null)
        {
            heldFormula.gameObject.SetActive(false);
            Object.Destroy(heldFormula.gameObject);
        }
        item = null;
        sourceArt = null;
        sourceFormula = null;
        sourceName = null;
        heldFormula = null;
        heldFormulaRenderer = null;
    }
}
