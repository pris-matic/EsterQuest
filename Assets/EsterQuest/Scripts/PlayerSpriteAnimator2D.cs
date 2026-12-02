using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerController))]
public sealed class PlayerSpriteAnimator2D : MonoBehaviour
{
    internal enum Direction { Down, Left, Right, Up }
    private static readonly int[] WalkCycle = { 1, 0, 2, 0 };

    [SerializeField] private PlayerController player;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] downFrames;
    [SerializeField] private Sprite[] leftFrames;
    [SerializeField] private Sprite[] rightFrames;
    [SerializeField] private Sprite[] upFrames;
    [SerializeField] private Sprite[] carryDownFrames;
    [SerializeField] private Sprite[] carryLeftFrames;
    [SerializeField] private Sprite[] carryRightFrames;
    [SerializeField] private Sprite[] carryUpFrames;
    [SerializeField, Min(1f)] private float framesPerSecond = 5f;

    private readonly HashSet<Object> carryOwners = new HashSet<Object>();
    private readonly PuzzleSampleCarryVisual2D heldSample = new PuzzleSampleCarryVisual2D();
    private readonly DecorativeFurnitureOcclusion2D furnitureOcclusion = new DecorativeFurnitureOcclusion2D();
    private Collider2D body;
    private Direction facing = Direction.Down;
    private float stepElapsed;
    private bool wasMoving;

    private void Awake()
    {
        if (player == null) player = GetComponent<PlayerController>();
        if (visual == null) visual = transform.Find("PlayerVisual")?.GetComponent<SpriteRenderer>();
        body = GetComponent<Collider2D>();
        if (player != null) facing = Cardinal(player.FacingDirection);
        ShowFrame(0);
    }

    private void LateUpdate()
    {
        Advance(Time.deltaTime);
        furnitureOcclusion.Update(SceneManager.GetActiveScene(), body, visual);
    }

    public void SetCarryPose(Object owner, bool active)
    {
        if (ReferenceEquals(owner, null)) return;
        if (active && owner != null) carryOwners.Add(owner);
        else carryOwners.Remove(owner);
        ShowFrame(0);
    }

    internal bool TryGetHexagonGrip(out Vector3 position, out float angle, out float tileHeight,
        out int sortingLayer, out int sortingOrder)
    {
        position = default;
        angle = tileHeight = 0f;
        sortingLayer = sortingOrder = 0;
        if (visual == null || visual.sprite == null) return false;

        float pixel = Mathf.Abs(visual.transform.lossyScale.y) / visual.sprite.pixelsPerUnit;
        bool sideFacing = facing == Direction.Left || facing == Direction.Right;
        float side = facing == Direction.Left ? -1f : 1f;
        position = visual.bounds.center;
        position.x += sideFacing ? side * 2f * pixel : 0f;
        position.y = visual.bounds.max.y + 1.5f * pixel;
        position.z = visual.transform.position.z - 0.02f;
        angle = sideFacing ? side * -15f : facing == Direction.Up ? 7f : 0f;
        tileHeight = 15f * pixel;
        sortingLayer = visual.sortingLayerID;
        sortingOrder = visual.sortingOrder;
        return true;
    }

    private void OnDisable()
    {
        furnitureOcclusion.Clear();
        carryOwners.Clear();
        heldSample.Clear();
        ShowFrame(0);
    }

    private void Advance(float deltaTime)
    {
        if (player == null || visual == null) return;
        carryOwners.RemoveWhere(owner => owner == null);
        heldSample.SyncSelection(transform);

        Vector2 movement = player.MovementInput;
        bool moving = movement.sqrMagnitude > 0.0001f;
        Direction nextFacing = Cardinal(moving ? movement : player.FacingDirection);
        int frame = 0;
        if (moving)
        {
            stepElapsed = !wasMoving || nextFacing != facing
                ? 0f : stepElapsed + Mathf.Max(0f, deltaTime);
            frame = WalkCycle[Mathf.FloorToInt(stepElapsed * framesPerSecond) % WalkCycle.Length];
        }
        else stepElapsed = 0f;

        facing = nextFacing;
        wasMoving = moving;
        ShowFrame(frame);
        heldSample.UpdatePose(visual, facing, frame, deltaTime);
    }

    private void ShowFrame(int index)
    {
        if (visual == null) return;
        Sprite[] frames = (carryOwners.Count > 0 || heldSample.IsHolding) ? facing switch
        {
            Direction.Left => carryLeftFrames,
            Direction.Right => carryRightFrames,
            Direction.Up => carryUpFrames,
            _ => carryDownFrames
        } : facing switch
        {
            Direction.Left => leftFrames,
            Direction.Right => rightFrames,
            Direction.Up => upFrames,
            _ => downFrames
        };
        if (frames != null && index < frames.Length && frames[index] != null)
            visual.sprite = frames[index];
    }

    private static Direction Cardinal(Vector2 direction)
    {
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            return direction.x < 0f ? Direction.Left : Direction.Right;
        return direction.y > 0f ? Direction.Up : Direction.Down;
    }
}
