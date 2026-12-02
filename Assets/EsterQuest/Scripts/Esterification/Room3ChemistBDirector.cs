using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class ChemistTravelRoute
{
    public Transform[] waypoints;
}

// One Chemist B serves all three checking tables in this room.
public sealed class Room3ChemistBDirector : MonoBehaviour
{
    private const float RoomTravelSpeedFactor = 0.75f;
    [SerializeField] private NpcInkInteractable chemist;
    [SerializeField] private Transform[] tablePositions;
    [SerializeField] private ChemistTravelRoute[] paths;
    [SerializeField] private float travelSpeed = 3f;
    [SerializeField] private Transform entranceStand;
    [SerializeField] private GameObject interactionZone;
    [SerializeField] private string welcomeKnot;
    [SerializeField] private string welcomeKey;
    [SerializeField] private float collisionSkin = 0.03f;

    private readonly RaycastHit2D[] travelHits = new RaycastHit2D[16];
    private Collider2D solidCollider;
    private InkDialogueController subscribedDialogue;
    private Transform[] activeWaypoints;
    private int waypointCursor;
    private int currentTableIndex;
    private int pendingTableIndex = -1;
    private int destinationTableIndex = -1;
    private bool welcomeInProgress;
    private bool welcomeHandled;

    public int CurrentTableIndex => currentTableIndex;
    public bool IsTraveling => activeWaypoints != null;

    public void Configure(NpcInkInteractable npc,
        Transform[] positions, ChemistTravelRoute[] routes)
    {
        chemist = npc;
        tablePositions = positions;
        paths = routes;
        activeWaypoints = null;
        pendingTableIndex = -1;
        destinationTableIndex = -1;
        currentTableIndex = 0;
        if (tablePositions != null && tablePositions.Length > 0 &&
            tablePositions[0] != null)
            transform.position = tablePositions[0].position;
    }

    public void ConfigureEntranceWelcome(Transform stand, GameObject zone,
        string knot, string automaticKey)
    {
        entranceStand = stand;
        interactionZone = zone;
        welcomeKnot = knot;
        welcomeKey = automaticKey;
        welcomeInProgress = false;
        welcomeHandled = false;
        currentTableIndex = -1;
        if (entranceStand != null) transform.position = entranceStand.position;
        SetInteractionEnabled(false);
    }

    public bool IsAtTable(int tableIndex)
    {
        return tableIndex == currentTableIndex && !IsTraveling &&
            pendingTableIndex < 0;
    }

    public void QueueAdvance(int nextTableIndex)
    {
        if (tablePositions == null || nextTableIndex <= currentTableIndex ||
            nextTableIndex >= tablePositions.Length || IsTraveling)
            return;
        pendingTableIndex = nextTableIndex;
    }

    // The table uses this if Ink could not open, so a cleared room cannot strand B.
    public void BeginQueuedTravelNow()
    {
        if (pendingTableIndex < 0) return;
        SetInteractionEnabled(false);
        destinationTableIndex = pendingTableIndex;
        pendingTableIndex = -1;
        ChemistTravelRoute route = paths != null &&
            destinationTableIndex < paths.Length
                ? paths[destinationTableIndex] : null;
        activeWaypoints = route?.waypoints;
        waypointCursor = 0;
        if (activeWaypoints == null || activeWaypoints.Length == 0)
            Arrive();
    }

    private void Start()
    {
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (tablePositions == null) return;
        if (entranceStand != null)
        {
            currentTableIndex = -1;
            transform.position = entranceStand.position;
            SetInteractionEnabled(false);
            InkDialogueController dialogue = InkDialogueController.Instance;
            if (progress != null &&
                (progress.IsLevelCleared("room3_level1") ||
                 (dialogue != null &&
                  dialogue.HasPlayedAutomaticDialogue(welcomeKey))))
                RestoreAtCurrentTable(progress);
            return;
        }

        if (progress != null) RestoreAtCurrentTable(progress);
    }

    private void OnEnable() => SubscribeToDialogue();

    private void OnDisable()
    {
        if (subscribedDialogue == null) return;
        subscribedDialogue.DialogueEnded -= OnDialogueEnded;
        subscribedDialogue = null;
    }

    private void Update()
    {
        if (subscribedDialogue == null) SubscribeToDialogue();
        TryStartEntranceWelcome();
    }

    private void FixedUpdate()
    {
        AdvanceTravel(Time.fixedDeltaTime);
    }

    private void Awake()
    {
        solidCollider = GetComponent<Collider2D>();
    }

    private void SubscribeToDialogue()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        if (dialogue == null || subscribedDialogue == dialogue) return;
        if (subscribedDialogue != null)
            subscribedDialogue.DialogueEnded -= OnDialogueEnded;
        subscribedDialogue = dialogue;
        subscribedDialogue.DialogueEnded += OnDialogueEnded;
    }

    private void OnDialogueEnded()
    {
        if (welcomeInProgress)
        {
            welcomeInProgress = false;
            welcomeHandled = true;
            QueueAdvance(0);
        }
        BeginQueuedTravelNow();
    }

    private void TryStartEntranceWelcome()
    {
        if (entranceStand == null || welcomeHandled || welcomeInProgress ||
            IsTraveling || currentTableIndex >= 0)
            return;

        // Additive scenes start updating before SceneFlowManager moves the player.
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle)
            return;

        LevelProgressionManager progress = LevelProgressionManager.Instance;
        InkDialogueController dialogue = InkDialogueController.Instance;
        DialogueBoxUI ui = DialogueBoxUI.Instance;
        if (progress == null || dialogue == null || ui == null) return;
        if (dialogue.HasPlayedAutomaticDialogue(welcomeKey))
        {
            RestoreAtCurrentTable(progress);
            return;
        }

        if (progress.State == null ||
            progress.State.currentLevelId != "room3_level0" ||
            dialogue.IsDialogueActive || ui.IsOpen)
            return;

        if (dialogue.StartDialogue("Senior Chemist B", welcomeKnot,
            welcomeKey, chemist))
        {
            welcomeInProgress = true;
            return;
        }

        Debug.LogWarning("Senior Chemist B's entrance welcome could not start.");
        welcomeHandled = true;
        QueueAdvance(0);
        BeginQueuedTravelNow();
    }

    private void RestoreAtCurrentTable(LevelProgressionManager progress)
    {
        int index = progress.IsLevelCleared("room3_level2") ? 2 :
            progress.IsLevelCleared("room3_level1") ? 1 : 0;
        if (index >= tablePositions.Length || tablePositions[index] == null)
            return;
        currentTableIndex = index;
        transform.position = tablePositions[index].position;
        FaceCheckingTable();
        welcomeHandled = true;
        SetInteractionEnabled(true);
    }

    private void SetInteractionEnabled(bool enabled)
    {
        if (!enabled && chemist != null)
            chemist.SetInteractionFocus(false);
        if (interactionZone != null)
            interactionZone.SetActive(enabled);
    }

    private void AdvanceTravel(float deltaTime)
    {
        if (!IsTraveling || deltaTime <= 0f) return;
        if (subscribedDialogue != null && subscribedDialogue.IsDialogueActive &&
            subscribedDialogue.ActiveNpc == chemist)
            return;

        while (waypointCursor < activeWaypoints.Length &&
            activeWaypoints[waypointCursor] == null)
            waypointCursor++;
        if (waypointCursor >= activeWaypoints.Length)
        {
            Arrive();
            return;
        }

        Vector3 target = activeWaypoints[waypointCursor].position;
        Vector2 offset = target - transform.position;
        float distance = offset.magnitude;
        if (distance > 0f)
        {
            float moveDistance = Mathf.Min(
                travelSpeed * RoomTravelSpeedFactor * deltaTime, distance);
            Vector2 direction = offset / distance;
            if (solidCollider != null)
            {
                var filter = new ContactFilter2D();
                filter.SetLayerMask(Physics2D.AllLayers);
                filter.useTriggers = false;
                Physics2D.SyncTransforms();
                int hitCount = solidCollider.Cast(direction, filter,
                    travelHits, moveDistance + collisionSkin);
                for (int index = 0; index < hitCount; index++)
                {
                    if (travelHits[index].collider != null)
                    {
                        moveDistance = Mathf.Min(moveDistance,
                            Mathf.Max(0f,
                                travelHits[index].distance - collisionSkin));
                    }
                }
            }

            transform.position += (Vector3)(direction * moveDistance);
        }
        if (Vector2.Distance(transform.position, target) <= 0.04f)
        {
            waypointCursor++;
            if (waypointCursor >= activeWaypoints.Length) Arrive();
        }
    }

    private void Arrive()
    {
        if (destinationTableIndex >= 0 && tablePositions != null &&
            destinationTableIndex < tablePositions.Length &&
            tablePositions[destinationTableIndex] != null)
        {
            currentTableIndex = destinationTableIndex;
            transform.position = tablePositions[currentTableIndex].position;
            FaceCheckingTable();
        }
        activeWaypoints = null;
        destinationTableIndex = -1;
        waypointCursor = 0;
        SetInteractionEnabled(true);
    }

    private void FaceCheckingTable()
    {
        Transform table = tablePositions[currentTableIndex].parent;
        if (table != null && TryGetComponent(out NpcSpriteAnimator2D animator))
            animator.FaceWorkstation(table.position);
    }
}
