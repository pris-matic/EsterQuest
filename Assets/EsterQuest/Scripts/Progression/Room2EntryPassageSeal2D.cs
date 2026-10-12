using UnityEngine;
using UnityEngine.SceneManagement;

// Seals the passage from Room 2's arrival area into its first puzzle.
public sealed class Room2EntryPassageSeal2D : MonoBehaviour
{
    private const float Clearance = 1f;
    private BoxCollider2D barrier;
    private SpriteRenderer visual;
    private PlayerController player;
    private FellowLabmateDirector2D labmate;
    private bool visitedEntrySide;
    private bool sealedBehind;

    private void Awake()
    {
        barrier = GetComponent<BoxCollider2D>();
        visual = GetComponent<SpriteRenderer>();
        if (barrier == null || visual == null)
        {
            Debug.LogError("Room 2 entry passage needs a solid collider and door sprite.", this);
            enabled = false;
            return;
        }

        barrier.enabled = false;
        visual.enabled = false;
    }

    private void Update()
    {
        if (sealedBehind || gameObject.scene != SceneManager.GetActiveScene()) return;
        if (player == null) player = FindAnyObjectByType<PlayerController>();
        if (player == null) return;

        Vector2 playerPosition = player.transform.position;
        if (InFirstRoom(playerPosition) &&
            playerPosition.x > transform.position.x + Clearance)
            visitedEntrySide = true;

        if (!visitedEntrySide || !PastDoor(playerPosition)) return;

        if (labmate == null) labmate = FindAnyObjectByType<FellowLabmateDirector2D>();
        if (labmate != null && !PastDoor(labmate.transform.position)) return;

        barrier.enabled = true;
        visual.enabled = true;
        sealedBehind = true;
    }

    private bool PastDoor(Vector2 position) =>
        InFirstRoom(position) && position.x < transform.position.x - Clearance;

    private static bool InFirstRoom(Vector2 position) =>
        position.x > 14.5f && position.x < 55.5f &&
        position.y > 17.5f && position.y < 32f;
}
