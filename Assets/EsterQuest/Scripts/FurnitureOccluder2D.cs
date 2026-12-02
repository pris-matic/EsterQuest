using UnityEngine;

// Opts illustrated furniture outside RoomDecor into the player's depth ordering.
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public sealed class FurnitureOccluder2D : MonoBehaviour
{
}
