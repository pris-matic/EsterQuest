using UnityEngine;

// Internal dividers close after everyone needed in the next chamber has crossed.
// The destination room is still entered through its normal progression gate.
public sealed class ChamberGateSeal2D : MonoBehaviour
{
    private const float CompanionCatchUpDelay = 2.5f;
    private LevelGate gate;
    private RoomCameraZone2D source;
    private RoomCameraZone2D destination;
    private bool northward;
    private PlayerController player;
    private FellowLabmateDirector2D labmate;
    private FellowLabmateRoute2D destinationRoute;
    private Room3ChemistBDirector chemist;
    private float companionWaitSeconds;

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
        if (!gate.IsUnlocked ||
            !destination.Contains(player.transform.position) ||
            !HasClearedDoor(player.transform.position))
        {
            companionWaitSeconds = 0f;
            return;
        }

        if (labmate == null) labmate = FindAnyObjectByType<FellowLabmateDirector2D>();
        if (labmate != null && !HasEnteredDestination(labmate.transform.position))
        {
            companionWaitSeconds += Time.deltaTime;
            if (companionWaitSeconds < CompanionCatchUpDelay ||
                !CatchUpLabmateToDestination()) return;
        }
        companionWaitSeconds = 0f;
        if (gameObject.scene.name == "EsterificationChambers")
        {
            if (chemist == null) chemist = FindAnyObjectByType<Room3ChemistBDirector>();
            if (chemist != null && !HasEnteredDestination(chemist.transform.position))
                return;
        }
        gate.SealBehind();
    }

    private bool CatchUpLabmateToDestination()
    {
        if (destinationRoute == null)
        {
            string zoneId = destination.ZoneId;
            if (string.IsNullOrEmpty(zoneId)) return false;
            int divider = zoneId.LastIndexOf('_');
            if (divider < 0) return false;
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

        if (destinationRoute == null || destinationRoute.CompanionEntry == null)
            return false;
        var follower = labmate.GetComponent<FellowLabmateFollower2D>();
        var solid = labmate.GetComponent<Collider2D>();
        if (follower == null || solid == null) return false;

        Vector2 entry = destinationRoute.CompanionEntry.position;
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

    private bool HasEnteredDestination(Vector2 position) =>
        destination.Contains(position) && HasClearedDoor(position);

    private bool HasClearedDoor(Vector2 position)
    {
        const float clearance = 1f;
        return northward
            ? position.y > transform.position.y + clearance
            : position.x > transform.position.x + clearance;
    }
}
