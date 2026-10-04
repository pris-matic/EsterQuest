using System;
using UnityEngine;

[Serializable]
public sealed class ReactionComponentDefinition
{
    public string componentId;
    public string displayName;
    public string formula;
    [TextArea] public string description;
}
