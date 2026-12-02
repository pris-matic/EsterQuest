using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PurificationCrudeReceipt2D : MonoBehaviour
{
    private void Update()
    {
        if (SceneManager.GetActiveScene().handle != gameObject.scene.handle) return;
        LevelProgressionManager progress = LevelProgressionManager.Instance;
        if (progress == null) return;
        if (progress.State.room4CrudeState == Room4CrudeState.Carried)
            progress.SetRoom4CrudeState(Room4CrudeState.Delivered);
        if (progress.State.room4CrudeState != Room4CrudeState.Delivered) return;
        JournalManager journal = JournalManager.Instance;
        if (journal == null) return;
        if (!journal.IsEntryUnlocked("progress_room4_sample_delivered"))
            journal.AddDiscovery("progress_room4_sample_delivered");
        if (!journal.IsEntryUnlocked("note_room5_arrival"))
            journal.AddDiscovery("note_room5_arrival");
    }
}
