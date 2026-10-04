using UnityEngine;

// A fixed port is a real world-space endpoint. The tracer reads its transform,
// so moving a label or collector decoration cannot silently repair a route.
public sealed class ReactionSetupFlowPortAnchor2D : MonoBehaviour
{
    [SerializeField] private string portId;
    [SerializeField] private string nodeId;
    [SerializeField] private ReactionSetupPortRole role;
    [SerializeField] private bool isOutput;
    [SerializeField] private Vector2 localNormal = Vector2.right;

    public string PortId => portId;

    public void Configure(string id, string node,
        ReactionSetupPortRole portRole, bool output, Vector2 normal)
    {
        portId = id;
        nodeId = node;
        role = portRole;
        isOutput = output;
        localNormal = normal.normalized;
    }

    public ReactionSetupFlowPort ReadPort()
    {
        Vector2 normal = transform.TransformDirection(localNormal).normalized;
        return new ReactionSetupFlowPort(portId, nodeId, role,
            transform.position, normal, isOutput);
    }
}
