using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class AspirinTrialConveyor2D : MonoBehaviour
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialProcessCamera2D processCamera;
    [SerializeField] private AspirinTrialRail2D[] rails;
    [SerializeField] private Transform sampleMarker;
    [SerializeField] private TMP_Text statusLabel;
    private Coroutine playback;
    private int generation;
    public bool IsPlaying => playback != null;
    public bool IsCameraBusy => processCamera != null && processCamera.IsBusy;

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialProcessCamera2D camera, AspirinTrialRail2D[] tracks,
        Transform marker, TMP_Text status)
    {
        owner = controller; processCamera = camera;
        rails = tracks; sampleMarker = marker; statusLabel = status;
        if (sampleMarker != null) sampleMarker.gameObject.SetActive(false);
        Refresh();
    }

    public void Refresh()
    {
        if (owner == null || rails == null) return;
        List<AspirinTrialRailKind> path = ChosenPath(owner.State, out _);
        foreach (AspirinTrialRail2D rail in rails)
            if (rail != null) rail.SetSelected(path.Contains(rail.Kind));
        if (statusLabel != null && !IsPlaying)
            statusLabel.text = owner.State.CurrentJar != null
                ? owner.State.CurrentJar.HasRetainedCrystals
                    ? "CRUDE COLLECTOR READY\nRINSE, THEN TAKE"
                    : "DIAGNOSTIC COLLECTOR READY\nTAKE TO MENTOR"
                : owner.State.FedReaction != null ? "VIAL LOADED\nSET + SEND"
                : "WAIT FOR VIAL FROM STATION 3";
    }

    public void View()
    {
        if (owner == null || !owner.IsActiveRoom) return;
        if (processCamera == null || !processCamera.BeginOverview())
            owner.Notice("The process camera is unavailable. Move into Station 4 and try VIEW again.");
    }

    public bool Send()
    {
        if (owner == null || !owner.IsActiveRoom || playback != null) return false;
        List<AspirinTrialRailKind> route = ChosenPath(owner.State, out string missing);
        if (processCamera == null || !processCamera.BeginPlayback())
        {
            owner.Notice("The process camera is unavailable. Move into Station 4 and try SEND again.");
            return false;
        }
        if (Application.isPlaying)
        {
            playback = StartCoroutine(Play(route, missing, ++generation));
        }
        else
        {
            owner.FinishSend();
            processCamera?.EndPlayback();
        }
        return true;
    }

    private IEnumerator Play(List<AspirinTrialRailKind> route, string missing, int run)
    {
        if (sampleMarker != null)
        {
            sampleMarker.gameObject.SetActive(true);
            AspirinTrialRail2D first = Find(AspirinTrialRailKind.Feed);
            if (first != null) sampleMarker.position = first.Position(0f);
        }
        yield return new WaitForSecondsRealtime(0.4f);
        foreach (AspirinTrialRailKind kind in route)
        {
            if (run != generation) yield break;
            AspirinTrialRail2D rail = Find(kind);
            if (rail == null || sampleMarker == null) continue;
            float duration = Mathf.Max(0.25f,
                Vector2.Distance(rail.Position(0f), rail.Position(1f)) * 0.12f);
            rail.IsMoving = true;
            GameAudioController.Instance?.StartConveyor(this, GameAudioController.Cue.AspirinConveyor);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                sampleMarker.position = rail.Position(elapsed / duration);
                yield return null;
            }
            rail.IsMoving = false;
        }
        GameAudioController.Instance?.StopConveyor(this);
        if (!string.IsNullOrEmpty(missing))
        {
            owner.Notice(missing);
            if (owner.State.FedReaction != null)
            {
                bool filterSetup = owner.State.Separation != AspirinTrialSeparation.Distillation &&
                    owner.State.Separation != AspirinTrialSeparation.Unset &&
                    (owner.State.FilterPaper == AspirinTrialFilterPaper.Unset ||
                     !owner.State.VacuumConnected);
                string key = filterSetup ? "room6:filter_setup" : "room6:isolation";
                LabmateMistakeTracker.Instance?.RecordMistake("room6_level1", key);
                JournalManager.Instance?.AddHint("hint_" + key.Replace(':', '_'));
            }
            if (statusLabel != null) statusLabel.text = "ROUTE STOPPED\n" + missing;
            yield return new WaitForSecondsRealtime(1.25f);
        }
        else
        {
            owner.FinishSend();
            yield return new WaitForSecondsRealtime(0.45f);
        }
        if (run != generation) yield break;
        if (sampleMarker != null) sampleMarker.gameObject.SetActive(false);
        playback = null;
        processCamera?.EndPlayback();
        if (string.IsNullOrEmpty(missing)) Refresh();
    }

    public void Cancel()
    {
        generation++;
        if (playback != null) StopCoroutine(playback);
        playback = null;
        if (rails != null)
            foreach (AspirinTrialRail2D rail in rails)
                if (rail != null) rail.IsMoving = false;
        GameAudioController.Instance?.StopConveyor(this);
        if (sampleMarker != null) sampleMarker.gameObject.SetActive(false);
        processCamera?.Cancel();
    }
    private void OnDisable() => Cancel();

    private AspirinTrialRail2D Find(AspirinTrialRailKind kind)
    {
        if (rails == null) return null;
        foreach (AspirinTrialRail2D rail in rails)
            if (rail != null && rail.Kind == kind) return rail;
        return null;
    }

    public static List<AspirinTrialRailKind> ChosenPath(AspirinTrialState state,
        out string missing)
    {
        var path = new List<AspirinTrialRailKind>();
        if (state.FedReaction == null)
        {
            missing = "Feed the current trial vial first.";
            return path;
        }
        path.Add(AspirinTrialRailKind.Feed);
        path.Add(AspirinTrialRailKind.Aqueous);
        if (!state.IsWaterAdded)
        {
            missing = "Add ice water to the current reaction mixture first.";
            return path;
        }
        if (state.Separation == AspirinTrialSeparation.Distillation)
        {
            path.Add(AspirinTrialRailKind.Distillation);
            path.Add(AspirinTrialRailKind.Distillate);
            missing = string.Empty;
            return path;
        }
        if (state.Cooling == AspirinTrialCooling.Unset)
        {
            missing = "Choose cooling or bypass.";
            return path;
        }
        if (state.Separation == AspirinTrialSeparation.Unset)
        {
            path.Add(state.Cooling == AspirinTrialCooling.Cool
                ? AspirinTrialRailKind.Cooling : AspirinTrialRailKind.BypassCooling);
            missing = "Choose a separation route.";
            return path;
        }
        if (state.Separation == AspirinTrialSeparation.FilterBeforeCooling)
            path.Add(AspirinTrialRailKind.FilterBeforeCooling);
        else
        {
            path.Add(state.Cooling == AspirinTrialCooling.Cool
                ? AspirinTrialRailKind.Cooling : AspirinTrialRailKind.BypassCooling);
            path.Add(AspirinTrialRailKind.FilterAfterCooling);
        }
        if (state.FilterPaper == AspirinTrialFilterPaper.Unset)
        {
            missing = "Fit paper in the first filter before SEND.";
            return path;
        }
        if (!state.VacuumConnected)
        {
            missing = "Connect the first filter's vacuum line before SEND.";
            return path;
        }
        if (state.Outlet == AspirinTrialOutlet.Unset)
        {
            missing = "Choose the solid or liquid outlet.";
            return path;
        }
        path.Add(state.Outlet == AspirinTrialOutlet.RetainedSolid
            ? AspirinTrialRailKind.RetainedSolid : AspirinTrialRailKind.Filtrate);
        missing = string.Empty;
        return path;
    }
}
