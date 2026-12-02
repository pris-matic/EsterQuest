using System.Collections;
using UnityEngine;

/// <summary>Updates the three reference readouts when Room 2's final set is checked.</summary>
public sealed class Room2CombinedAnalysisVisual2D : MonoBehaviour
{
    [SerializeField] private SampleSubmissionSlot areneSlot;
    [SerializeField] private SampleSubmissionSlot hydroxylSlot;
    [SerializeField] private SampleSubmissionSlot acidSlot;
    [SerializeField] private Room2AnalyzerFace2D areneFace;
    [SerializeField] private Room2AnalyzerFace2D hydroxylFace;
    [SerializeField] private Room2AnalyzerFace2D acidFace;
    [SerializeField] private float rejectionSeconds = 5f;

    private Coroutine rejectionReset;
    private bool showingRejection;
    private bool solved;

    public bool IsSolved => solved;

    public void BeginRetry()
    {
        if (!showingRejection)
            return;

        CancelReset();
        RestoreInputNames();
    }

    public void PresentFailure() => Present(false);
    public void PresentSuccess() => Present(true);

    private void Present(bool accepted)
    {
        MoleculeSample arene = areneSlot?.SubmittedSample;
        MoleculeSample hydroxyl = hydroxylSlot?.SubmittedSample;
        MoleculeSample acid = acidSlot?.SubmittedSample;
        if (arene == null || hydroxyl == null || acid == null)
            return;

        CancelReset();
        solved = accepted;
        showingRejection = !accepted;

        if (accepted)
        {
            areneFace?.ShowAccepted(arene.SampleId);
            hydroxylFace?.ShowAccepted(hydroxyl.SampleId);
            acidFace?.ShowAccepted(acid.SampleId);
            return;
        }

        areneFace?.ShowRejected(arene.SampleId, arene.SampleDisplayName);
        hydroxylFace?.ShowRejected(hydroxyl.SampleId, hydroxyl.SampleDisplayName);
        acidFace?.ShowRejected(acid.SampleId, acid.SampleDisplayName);
        if (Application.isPlaying && isActiveAndEnabled)
            rejectionReset = StartCoroutine(RestoreAfterRejection());
    }

    private IEnumerator RestoreAfterRejection()
    {
        yield return new WaitForSecondsRealtime(rejectionSeconds);
        rejectionReset = null;
        RestoreInputNames();
    }

    private void RestoreInputNames()
    {
        showingRejection = false;
        areneFace?.ShowName();
        hydroxylFace?.ShowName();
        acidFace?.ShowName();
    }

    private void OnDisable() => CancelReset();
    private void OnDestroy() => CancelReset();

    private void CancelReset()
    {
        if (rejectionReset == null)
            return;

        StopCoroutine(rejectionReset);
        rejectionReset = null;
    }
}
