using UnityEngine;

// Internal dividers close after everyone needed in the next chamber has crossed.
// The destination room is still entered through its normal progression gate.
public sealed class ChamberGateSeal2D : MonoBehaviour
{
    private const float CompanionCatchUpDelay = 2.5f;
    private const float ChemistCatchUpDelay = 8f;
    private LevelGate gate;
    private RoomCameraZone2D source;
    private RoomCameraZone2D destination;
    private bool northward;
    private PlayerController player;
    private FellowLabmateDirector2D labmate;
    private FellowLabmateRoute2D destinationRoute;
    private Room3ChemistBDirector chemist;
    private Room2ChemistADirector2D room2Chemist;
    private Room4ChemistCPlacement2D reactionChemist;
    private Room5ChemistDDirector2D purificationChemist;
    private float companionWaitSeconds;
    private float chemistWaitSeconds;
    private bool playerEnteredDestination;

    public static void AttachIfInternalDivider(LevelGate levelGate)
    {
        if (levelGate == null) return;
        string scene = levelGate.gameObject.scene.name;
        string name = levelGate.gameObject.name;
        string from = null;
        string to = null;
        bool north = false;

        if (scene == "FunctionalGroupHall")
        {
            if (name == "GateToLevel2")
            { from = "room2_1"; to = "room2_2"; north = true; }
            else if (name == "GateToLevel3")
            { from = "room2_2"; to = "room2_3"; }
        }
        else if (scene == "EsterificationChambers")
        {
            if (name == "GateToLevel2")
            { from = "room3_1"; to = "room3_2"; }
            else if (name == "GateToLevel3")
            { from = "room3_2"; to = "room3_3"; }
        }
        else if (scene == "ReactionSetupWing" && name == "GateToLevel2")
        { from = "room4_1"; to = "room4_2"; }
        else if (scene == "PurificationLab" && name == "GateToLevel2")
        { from = "room5_1"; to = "room5_2"; }

        if (from == null) return;
        var seal = levelGate.GetComponent<ChamberGateSeal2D>();
        if (seal == null) seal = levelGate.gameObject.AddComponent<ChamberGateSeal2D>();
        seal.gate = levelGate;
        seal.northward = north;
        foreach (GameObject root in levelGate.gameObject.scene.GetRootGameObjects())
        {
            foreach (RoomCameraZone2D zone in root.GetComponentsInChildren<RoomCameraZone2D>(true))
            {
                if (zone.ZoneId == from) seal.source = zone;
                if (zone.ZoneId == to) seal.destination = zone;
            }
        }
        if (seal.source == null || seal.destination == null)
            Debug.LogError($"{scene}/{name} needs camera zones {from} and {to} to seal behind the player.");
    }

    private void Update()
    {
        if (gate == null || gate.IsSealedBehind || source == null || destination == null)
            return;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;
        // Remember the actual crossing. A fast player may move into the next
        // chamber while the NPCs are still walking through this divider.
        if (HasEnteredDestination(player.transform.position))
            playerEnteredDestination = true;
        if (!gate.IsUnlocked ||
            !playerEnteredDestination ||
            !HasClearedDoor(player.transform.position))
        {
            companionWaitSeconds = 0f;
            chemistWaitSeconds = 0f;
            return;
        }

        if (labmate == null) labmate = FindAnyObjectByType<FellowLabmateDirector2D>();
        if (labmate != null && !HasEnteredDestination(labmate.transform.position))
        {
            companionWaitSeconds += Time.deltaTime;
            if (companionWaitSeconds < CompanionCatchUpDelay) return;
            if (gameObject.scene.name == "FunctionalGroupHall")
            {
                labmate.RequestRoom2DividerCrossing(this);
                return;
            }
            if (!CatchUpLabmateToDestination()) return;
        }
        companionWaitSeconds = 0f;
        if (gameObject.scene.name == "FunctionalGroupHall" &&
            gameObject.name == "GateToLevel2")
        {
            if (room2Chemist == null)
                room2Chemist = FindAnyObjectByType<Room2ChemistADirector2D>();
            if (room2Chemist != null &&
                !HasEnteredDestination(room2Chemist.transform.position))
                return;
        }
        else if (gameObject.scene.name == "EsterificationChambers")
        {
            if (chemist == null) chemist = FindAnyObjectByType<Room3ChemistBDirector>();
            if (chemist != null && !HasEnteredDestination(chemist.transform.position))
                return;
        }
        else if (gameObject.scene.name == "ReactionSetupWing")
        {
            if (reactionChemist == null)
                reactionChemist = FindAnyObjectByType<Room4ChemistCPlacement2D>();
            if (reactionChemist != null &&
                !HasReactionChemistClearedDoor())
            {
                chemistWaitSeconds += Time.deltaTime;
                if (chemistWaitSeconds < ChemistCatchUpDelay ||
                    !reactionChemist.CatchUpToSecondBay()) return;
            }
        }
        else if (gameObject.scene.name == "PurificationLab")
        {
            if (purificationChemist == null)
                purificationChemist = FindAnyObjectByType<Room5ChemistDDirector2D>();
            if (purificationChemist != null &&
                !HasEnteredDestination(purificationChemist.transform.position))
            {
                chemistWaitSeconds += Time.deltaTime;
                if (chemistWaitSeconds < ChemistCatchUpDelay ||
                    !purificationChemist.CatchUpToSecondBay()) return;
            }
        }
        gate.SealBehind();
    }

    private FellowLabmateRoute2D FindDestinationRoute()
    {
        if (destinationRoute == null)
        {
            string zoneId = destination.ZoneId;
            if (string.IsNullOrEmpty(zoneId)) return null;
            int divider = zoneId.LastIndexOf('_');
            if (divider < 0) return null;
            string roomId = zoneId.Substring(0, divider);
            string levelId = roomId + "_level" + zoneId.Substring(divider + 1);
            foreach (FellowLabmateRoute2D route in
                FindObjectsByType<FellowLabmateRoute2D>(FindObjectsInactive.Include))
            {
                if (route.gameObject.scene == gameObject.scene &&
                    route.Matches(roomId, levelId))
                {
                    destinationRoute = route;
                    break;
                }
            }
        }
        return destinationRoute;
    }

    private bool CatchUpLabmateToDestination()
    {
        var route = FindDestinationRoute();
        if (route == null || route.CompanionEntry == null)
            return false;
        var follower = labmate.GetComponent<FellowLabmateFollower2D>();
        var solid = labmate.GetComponent<Collider2D>();
        if (follower == null || solid == null) return false;

        Vector2 entry = route.CompanionEntry.position;
        Vector2[] offsets = {
            Vector2.zero, Vector2.up * 1.25f, Vector2.right * 1.25f,
            Vector2.left * 1.25f, Vector2.down * 1.25f
        };
        Physics2D.SyncTransforms();
        foreach (Vector2 offset in offsets)
        {
            Vector2 candidate = entry + offset;
            if (!HasEnteredDestination(candidate)) continue;
            bool occupied = false;
            foreach (Collider2D overlap in Physics2D.OverlapBoxAll(candidate,
                (Vector2)solid.bounds.size + Vector2.one * 0.06f, 0f))
            {
                if (overlap == null || overlap.isTrigger ||
                    overlap.transform.IsChildOf(labmate.transform)) continue;
                // Other additively loaded rooms can occupy the same world
                // coordinates, but their walls are not in this chamber.
                if (overlap.gameObject.scene != gameObject.scene &&
                    overlap.GetComponentInParent<PlayerController>() == null)
                    continue;
                occupied = true;
                break;
            }
            if (occupied) continue;

            follower.TeleportTo(candidate);
            follower.ClearHistory();
            Physics2D.SyncTransforms();
            return HasEnteredDestination(labmate.transform.position);
        }
        return false;
    }

    internal bool HasEnteredDestination(Vector2 position) =>
        HasClearedDoor(position) &&
        // Room 2's first divider is northward. Once an actor clears it,
        // moving east into 2-3 must not prevent the passage from sealing.
        (northward || destination.Contains(position));

    private Vector2 CrossingDirection => northward ? Vector2.up : Vector2.right;
    internal Vector2 ApproachPoint => (Vector2)transform.position - 2.5f * CrossingDirection;
    internal Vector2 ExitPoint => (Vector2)transform.position + 2.5f * CrossingDirection;

    internal Vector2 AlignWithDoor(Vector2 position)
    {
        Vector2 center = transform.position;
        return center + Vector2.Dot(position - center, CrossingDirection) * CrossingDirection;
    }

    internal Vector2 AlignWithApproachAisle(Vector2 position) =>
        position + Vector2.Dot(ApproachPoint - position, CrossingDirection) * CrossingDirection;

    internal bool IsAlignedToCross(Vector2 position)
    {
        Vector2 relative = position - (Vector2)transform.position;
        return Vector2.Dot(relative, CrossingDirection) >= -3f &&
            Mathf.Abs(Vector2.Dot(relative, Vector2.Perpendicular(CrossingDirection))) <= 0.4f;
    }

    private bool HasReactionChemistClearedDoor()
    {
        if (!HasEnteredDestination(reactionChemist.transform.position)) return false;
        Collider2D body = reactionChemist.GetComponent<Collider2D>();
        BoxCollider2D barrier = gate.GetComponent<BoxCollider2D>();
        if (body == null || barrier == null) return true;
        Physics2D.SyncTransforms();
        // C's movement casts a padded box. Keep the divider open until that
        // entire cast is beyond the door. The collider is disabled while
        // open, so its bounds are empty; use its configured shape instead.
        float doorRight = barrier.transform.TransformPoint(new Vector3(
            barrier.offset.x + barrier.size.x * 0.5f,
            barrier.offset.y, 0f)).x;
        return body.bounds.min.x > doorRight +
            Room4ChemistCPlacement2D.CollisionClearance;
    }

    private bool HasClearedDoor(Vector2 position)
    {
        const float clearance = 1f;
        return northward
            ? position.y > transform.position.y + clearance
            : position.x > transform.position.x + clearance;
    }
}
