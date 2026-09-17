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

        string objectId = pushable.gameObject.name; // temporary; we'll improve this

        // For now, treat name as ID; later we can add a PushableObject.objectId field
        if (objectId == requiredObjectId)
        {
            hasCorrectObject = true;
            OnCorrectObjectEntered?.Invoke(this);
        }
        else
        {
            hasCorrectObject = false;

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

        // If the leaving object was the one inside, clear state
        string objectId = pushable.gameObject.name;
        if (objectId == requiredObjectId || hasCorrectObject)
        {
            hasCorrectObject = false;
            OnObjectLeft?.Invoke(this);
        }
    }
}
