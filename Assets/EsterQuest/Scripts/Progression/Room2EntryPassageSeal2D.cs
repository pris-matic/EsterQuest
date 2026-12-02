using UnityEngine;
using UnityEngine.SceneManagement;

// Seals the passage from Room 2's arrival area into its first puzzle.
public sealed class Room2EntryPassageSeal2D : MonoBehaviour
{
    private const string RequiredLevel = "room1_level1";
    private const float Clearance = 1f;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private SpriteRenderer openDoorVisual;
    private BoxCollider2D barrier;
    private PlayerController player;
    private FellowLabmateDirector2D labmate;
    private Room2ChemistADirector2D chemist;
    private bool visitedEntrySide;
    private bool sealedBehind;

    private void Awake()
    {
        barrier = GetComponent<BoxCollider2D>();
        if (visual == null)
            visual = GetComponent<SpriteRenderer>();
        if (barrier == null || visual == null)
        {
            Debug.LogError("Room 2 entry passage needs a solid collider and door sprite.", this);
            enabled = false;
            return;
        }

        SetOpen(false);
        OpenIfReady();
    }

    private void Update()
    {
        if (sealedBehind || gameObject.scene != SceneManager.GetActiveScene()) return;
        if (barrier.enabled && !OpenIfReady()) return;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        Vector2 playerPosition = player.transform.position;
        if (InFirstRoom(playerPosition) &&
            playerPosition.x > transform.position.x + Clearance)
            visitedEntrySide = true;

        if (!visitedEntrySide || !PastDoor(playerPosition)) return;

        if (labmate == null) labmate = FindAnyObjectByType<FellowLabmateDirector2D>();
        if (labmate != null && !PastDoor(labmate.transform.position)) return;

        if (chemist == null)
            chemist = FindAnyObjectByType<Room2ChemistADirector2D>();
        if (chemist != null && !chemist.HasClearedFirstPassage) return;

        SetOpen(false);
        sealedBehind = true;
    }

    private bool OpenIfReady()
    {
        var progression = LevelProgressionManager.Instance;
        if (progression == null || !progression.IsLevelCleared(RequiredLevel)) return false;
        SetOpen(true);
        return true;
    }

    private void SetOpen(bool open)
    {
        barrier.enabled = !open;
        visual.enabled = !open;
        if (openDoorVisual != null)
            openDoorVisual.enabled = open;
    }

    private bool PastDoor(Vector2 position) =>
        // Actors can continue into 2-2 or 2-3 while this passage is still
        // waiting for Chemist A. Leaving 2-1 must not undo their crossing.
        position.x > 14.5f && position.x < 55.5f &&
        (position.y > 32f && position.y < 50.5f ||
         InFirstRoom(position) &&
         position.x < transform.position.x - Clearance);

    private static bool InFirstRoom(Vector2 position) =>
        position.x > 14.5f && position.x < 55.5f &&
        position.y > 17.5f && position.y < 32f;
}
