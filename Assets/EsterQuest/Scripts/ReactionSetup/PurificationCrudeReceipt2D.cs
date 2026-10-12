using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PurificationCrudeReceipt2D : MonoBehaviour
{
    private void Update()
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress == null || progress.State.room4CrudeState != Room4CrudeState.Carried) return;
        progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        JournalManager.Instance?.AddDiscovery("progress_room4_sample_delivered");
    }
}
