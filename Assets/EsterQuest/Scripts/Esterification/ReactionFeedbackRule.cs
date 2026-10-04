using System;
using UnityEngine;

[Serializable]
public sealed class ReactionFeedbackRule
{
    public string slotId;
    public string componentId;
    public string mistakeKey;
    [TextArea] public string message;
}
