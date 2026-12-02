using System;
using System.Collections.Generic;
using UnityEngine;

public class PuzzleTargetZone : MonoBehaviour
{
    [Header("Identification")]
    [Tooltip("ID of this target zone, e.g. 'alcohol_analyzer'.")]
    [SerializeField] private string targetId;

    [Tooltip("ID of the correct object that should end up here, e.g. 'sample_alcohol'.")]
    [SerializeField] private string requiredObjectId;

    [Header("Cart Dock")]
    [SerializeField] private bool requireCenteredBoard;

    [Header("State")]
    [SerializeField] private bool hasCorrectObject;

    public string TargetId => targetId;
    public string RequiredObjectId => requiredObjectId;
    public bool HasCorrectObject => hasCorrectObject;

    public event Action<PuzzleTargetZone> OnCorrectObjectEntered;
    public event Action<PuzzleTargetZone, PushableObject> OnWrongObjectEntered;
    public event Action<PuzzleTargetZone> OnObjectLeft;

    private readonly Dictionary<PushableObject, int> wrongObjectOverlapCounts =
        new Dictionary<PushableObject, int>();

    private void OnTriggerEnter2D(Collider2D other)
    {
        PushableObject pushable = other.GetComponentInParent<PushableObject>();
        if (pushable == null) return;

        if (pushable.name == requiredObjectId)
        {
            SetCorrectObject(!requireCenteredBoard || IsBoardSeated(pushable));
        }
        else
        {
            if (wrongObjectOverlapCounts.TryGetValue(
                    pushable,
                    out int overlapCount))
            {
                wrongObjectOverlapCounts[pushable] = overlapCount + 1;
            }
            else
            {
                wrongObjectOverlapCounts.Add(pushable, 1);
                OnWrongObjectEntered?.Invoke(this, pushable);
            }
        }
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        if (!requireCenteredBoard) return;
        PushableObject pushable = other.GetComponentInParent<PushableObject>();
        if (pushable != null && pushable.name == requiredObjectId)
            SetCorrectObject(IsBoardSeated(pushable));
    }

    private bool IsBoardSeated(PushableObject cart)
    {
        Collider2D trigger = GetComponent<Collider2D>();
        SpriteRenderer board = cart.GetComponentInChildren<SpriteRenderer>();
        Transform boardArt = cart.transform.Find("MolecularBoardVisual");
        if (boardArt != null)
            board = boardArt.GetComponent<SpriteRenderer>();
        if (trigger == null || board == null || board.sprite == null) return false;

        Bounds deck = trigger.bounds;
        Bounds artwork = board.bounds;
        // The board and its upright frame overhang the two grounded wheels.
        var wheelBase = new Bounds(
            new Vector3(artwork.center.x, artwork.min.y + artwork.size.y * 0.12f,
                deck.center.z),
            new Vector3(artwork.size.x * 0.76f, artwork.size.y * 0.2f, 0f));
        float tolerance = wheelBase.size.x * 0.1f;
        return deck.Contains(wheelBase.min) && deck.Contains(wheelBase.max) &&
            Mathf.Abs(wheelBase.center.x - deck.center.x) <= tolerance &&
            Mathf.Abs(wheelBase.center.y - deck.center.y) <= tolerance;
    }

    private void SetCorrectObject(bool value)
    {
        if (hasCorrectObject == value) return;
        hasCorrectObject = value;
        if (value)
            OnCorrectObjectEntered?.Invoke(this);
        else
            OnObjectLeft?.Invoke(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PushableObject pushable = other.GetComponentInParent<PushableObject>();
        if (pushable == null) return;

        if (wrongObjectOverlapCounts.TryGetValue(
                pushable,
                out int overlapCount))
        {
            if (overlapCount <= 1)
            {
                wrongObjectOverlapCounts.Remove(pushable);
            }
            else
            {
                wrongObjectOverlapCounts[pushable] = overlapCount - 1;
            }
        }

        if (pushable.name == requiredObjectId)
            SetCorrectObject(requireCenteredBoard && IsBoardSeated(pushable));
    }
}
