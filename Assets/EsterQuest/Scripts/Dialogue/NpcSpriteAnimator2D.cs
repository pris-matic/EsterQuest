using UnityEngine;

[DisallowMultipleComponent]
public sealed class NpcSpriteAnimator2D : MonoBehaviour
{
    public enum Direction { Down, Right, Left, Up }
    private static readonly int[] WalkCycle = { 1, 0, 2, 0 };

    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] downFrames;
    [SerializeField] private Sprite[] rightFrames;
    [SerializeField] private Sprite[] leftFrames;
    [SerializeField] private Sprite[] upFrames;
    [SerializeField] private Direction idleFacing;
    [SerializeField, Min(1f)] private float framesPerSecond = 4f;

    // Existing scenes serialized 5 fps. Keep their walk poses visible long
    // enough to read without requiring an art migration of every NPC.
    private const float MaximumVisibleFramesPerSecond = 4f;
    // Movement is produced in FixedUpdate, which can skip a render frame.
    private const float IdleGraceSeconds = 0.08f;

    private Vector3 previousPosition;
    private Direction facing = Direction.Down;
    private Direction facingBeforeConversation;
    private float stepElapsed;
    private float stationaryElapsed;
    private bool initialized;
    private bool wasMoving;
    private bool facingConversation;

    public void Configure(SpriteRenderer renderer, Sprite[] frames)
    {
        visual = renderer;
        downFrames = CopyThree(frames, 0);
        rightFrames = CopyThree(frames, 3);
        leftFrames = CopyThree(frames, 6);
        upFrames = CopyThree(frames, 9);
        previousPosition = transform.position;
        initialized = true;
        wasMoving = false;
        stationaryElapsed = 0f;
        facing = idleFacing;
        ShowFrame(0);
    }

    public void ConfigureIdleFacing(Direction direction)
    {
        idleFacing = direction;
        facing = direction;
        previousPosition = transform.position;
        wasMoving = false;
        stepElapsed = 0f;
        stationaryElapsed = 0f;
        ShowFrame(0);
    }

    internal void FaceWorkstation(Vector2 position)
    {
        Vector2 offset = position - (Vector2)transform.position;
        if (offset.sqrMagnitude >= 0.000009f)
            ConfigureIdleFacing(DirectionToward(offset));
    }

    internal void FaceDuringConversation(Vector2 playerPosition)
    {
        Vector2 towardsPlayer = playerPosition - (Vector2)transform.position;
        if (towardsPlayer.sqrMagnitude < 0.000009f) return;

        if (!facingConversation) facingBeforeConversation = facing;
        facingConversation = true;
        facing = DirectionToward(towardsPlayer);
        ShowFrame(0);
    }

    internal void EndConversationFacing()
    {
        if (!facingConversation) return;
        facingConversation = false;
        facing = facingBeforeConversation;
        ShowFrame(0);
    }

    private void OnEnable()
    {
        previousPosition = transform.position;
        initialized = true;
        wasMoving = false;
        stationaryElapsed = 0f;
        facingConversation = false;
        facing = idleFacing;
        ShowFrame(0);
    }

    private void LateUpdate()
    {
        Advance(Time.deltaTime);
    }

    private void Advance(float deltaTime)
    {
        if (visual == null) return;
        if (!initialized)
        {
            previousPosition = transform.position;
            initialized = true;
            ShowFrame(0);
            return;
        }

        Vector2 delta = transform.position - previousPosition;
        previousPosition = transform.position;
        if (facingConversation)
        {
            wasMoving = false;
            stepElapsed = 0f;
            stationaryElapsed = 0f;
            return;
        }
        // Room transitions and companion recovery teleport an NPC. They are
        // not walking steps and must not leave the sprite in a walk pose.
        if (delta.sqrMagnitude > 4f)
        {
            wasMoving = false;
            stepElapsed = 0f;
            stationaryElapsed = 0f;
            ShowFrame(0);
            return;
        }

        if (delta.sqrMagnitude < 0.000009f)
        {
            stationaryElapsed += Mathf.Max(0f, deltaTime);
            if (wasMoving && stationaryElapsed < IdleGraceSeconds)
            {
                stepElapsed += Mathf.Max(0f, deltaTime);
                ShowWalkFrame();
            }
            else
            {
                wasMoving = false;
                stepElapsed = 0f;
                ShowFrame(0);
            }
            return;
        }

        stationaryElapsed = 0f;

        // A* paths make small diagonal corrections near obstacles. Do not
        // restart the walking cycle or flip the sprite at each correction.
        bool horizontal = facing == Direction.Left || facing == Direction.Right;
        float x = Mathf.Abs(delta.x);
        float y = Mathf.Abs(delta.y);
        bool useHorizontal = horizontal ? x * 1.35f >= y : x > y * 1.35f;
        Direction nextFacing = useHorizontal
            ? (delta.x > 0f ? Direction.Right : Direction.Left)
            : (delta.y > 0f ? Direction.Up : Direction.Down);
        stepElapsed = !wasMoving ? 0f : stepElapsed + Mathf.Max(0f, deltaTime);
        facing = nextFacing;
        wasMoving = true;
        ShowWalkFrame();
    }

    private void ShowWalkFrame()
    {
        float visibleFrameRate = Mathf.Min(framesPerSecond,
            MaximumVisibleFramesPerSecond);
        ShowFrame(WalkCycle[Mathf.FloorToInt(
            stepElapsed * visibleFrameRate) % WalkCycle.Length]);
    }

    private static Direction DirectionToward(Vector2 offset) =>
        Mathf.Abs(offset.x) > Mathf.Abs(offset.y)
            ? (offset.x > 0f ? Direction.Right : Direction.Left)
            : (offset.y > 0f ? Direction.Up : Direction.Down);

    private void ShowFrame(int index)
    {
        if (visual == null) return;
        Sprite[] frames = facing switch
        {
            Direction.Right => rightFrames,
            Direction.Left => leftFrames,
            Direction.Up => upFrames,
            _ => downFrames
        };
        if (frames != null && index < frames.Length && frames[index] != null)
            visual.sprite = frames[index];
    }

    private static Sprite[] CopyThree(Sprite[] frames, int offset)
    {
        if (frames == null || frames.Length < offset + 3) return null;
        return new[] { frames[offset], frames[offset + 1], frames[offset + 2] };
    }
}
