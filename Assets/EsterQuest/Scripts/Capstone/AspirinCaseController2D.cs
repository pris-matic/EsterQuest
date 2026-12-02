using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-900)]
public sealed class AspirinCaseController2D : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private TMP_Text[] slotLabels;

    private readonly Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice> selected =
        new Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice>();
    private bool acceptedReviewEmitted;

    public event Action<AspirinEvidenceStation, AspirinEvidenceChoice> EvidenceChanged;
    public event Action<AspirinEvidenceStation> EvidenceInspected;
    public event Action<AspirinCaseReview> Reviewed;
    public bool IsComplete => LevelProgressionManager.Instance?.IsLevelCleared(
        "room6_level1") ?? false;

    public void Configure(TMP_Text[] labels)
    {
        slotLabels = labels;
        RefreshSlots();
    }

    public AspirinEvidenceChoice GetSelection(AspirinEvidenceStation station)
    {
        AspirinEvidenceChoice choice;
        return selected.TryGetValue(station, out choice) ? choice : AspirinEvidenceChoice.None;
    }

    public bool TrySelect(AspirinEvidenceStation station, AspirinEvidenceChoice choice)
    {
        if (!IsActiveRoom || IsComplete ||
            !AspirinCaseRules.IsChoiceForStation(station, choice))
            return false;
        if (GetSelection(station) == choice) return true;
        selected[station] = choice;
        RefreshSlots();
        EvidenceChanged?.Invoke(station, choice);
        JournalManager.Instance?.SetObjective(GetObjectiveOnEntry());
        return true;
    }

    public bool NotifyInspected(AspirinEvidenceStation station)
    {
        if (!IsActiveRoom) return false;
        EvidenceInspected?.Invoke(station);
        return true;
    }

    public AspirinCaseReview Review()
    {
        if (!IsActiveRoom)
            return new AspirinCaseReview(AspirinReviewStatus.Incomplete,
                AspirinEvidenceStation.Structure, AspirinEvidenceChoice.None);
        if (IsComplete)
            return new AspirinCaseReview(AspirinReviewStatus.Accepted,
                AspirinEvidenceStation.Application,
                AspirinEvidenceChoice.ApplicationResearchCandidate);

        AspirinCaseReview review = AspirinCaseRules.Evaluate(selected);
        if (review.Status != AspirinReviewStatus.Accepted)
            Reviewed?.Invoke(review);
        else if (!acceptedReviewEmitted &&
                 !(LevelProgressionManager.Instance?.IsLevelCleared("room6_level1") ?? false))
        {
            acceptedReviewEmitted = true;
            Reviewed?.Invoke(review);
        }
        return review;
    }

    public string GetObjectiveOnEntry()
    {
        if (LevelProgressionManager.Instance?.IsLevelCleared("room6_level1") ?? false)
            return "The aspirin case is complete. Talk with Mentor or review your journal.";
        foreach (AspirinEvidenceStation station in (AspirinEvidenceStation[])Enum.GetValues(
                     typeof(AspirinEvidenceStation)))
            if (GetSelection(station) == AspirinEvidenceChoice.None)
                return "Inspect the four aspirin evidence stations and choose one record at each.";
        return "Present your four evidence records at Mentor's review table.";
    }

    private bool IsActiveRoom
    {
        get
        {
            LevelProgressionManager progress = LevelProgressionManager.Instance;
            return isActiveAndEnabled &&
                SceneManager.GetActiveScene().handle == gameObject.scene.handle &&
                progress?.State != null && progress.State.currentRoomId == "room6" &&
                progress.State.currentLevelId == "room6_level1";
        }
    }

    private void OnEnable() { RefreshSlots(); }

    private void Start()
    {
        // Upgrade older saved copies of Room 6 during play. The editor scene
        // migration replaces the same subtree permanently when it can run.
        if (Application.isPlaying && gameObject.scene.name == "AspirinApplicationChamber" &&
            transform.name == "Room6_Capstone" && transform.parent != null)
            AspirinTrialRoomBuilder2D.Build(transform.parent);
    }

    private void RefreshSlots()
    {
        if (slotLabels == null) return;
        for (int i = 0; i < slotLabels.Length && i < 4; i++)
        {
            if (slotLabels[i] == null) continue;
            AspirinEvidenceStation station = (AspirinEvidenceStation)i;
            slotLabels[i].text = StationLabel(station) + "\n" +
                ShortLabel(GetSelection(station));
        }
    }

    public static string StationLabel(AspirinEvidenceStation station)
    {
        switch (station)
        {
            case AspirinEvidenceStation.Structure: return "JAR";
            case AspirinEvidenceStation.Reaction: return "MAKE";
            case AspirinEvidenceStation.Isolation: return "KEEP";
            default: return "USE";
        }
    }

    public static string ShortLabel(AspirinEvidenceChoice choice)
    {
        switch (choice)
        {
            case AspirinEvidenceChoice.None: return "?";
            case AspirinEvidenceChoice.StructureIsolatedAspirin: return "ASPIRIN";
            case AspirinEvidenceChoice.StructureCrudeAspirin: return "CRUDE";
            case AspirinEvidenceChoice.StructureSalicylicAcid: return "STARTER";
            case AspirinEvidenceChoice.StructureMethylSalicylate: return "METHYL";
            case AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm: return "ACETYL";
            case AspirinEvidenceChoice.ReactionFischerWater: return "ALCOHOL";
            case AspirinEvidenceChoice.ReactionWrongDonor: return "DONOR?";
            case AspirinEvidenceChoice.ReactionMissingConditions: return "SKIPPED";
            case AspirinEvidenceChoice.IsolationCoolFilterSolid: return "SOLID";
            case AspirinEvidenceChoice.IsolationFilterFirst: return "EARLY";
            case AspirinEvidenceChoice.IsolationFiltrate: return "LIQUID";
            case AspirinEvidenceChoice.IsolationAppearanceMeansPure: return "LOOKS";
            case AspirinEvidenceChoice.ApplicationResearchCandidate: return "STUDY";
            case AspirinEvidenceChoice.ApplicationSameAsSalicylic: return "SAME";
            case AspirinEvidenceChoice.ApplicationScentProof: return "SCENT";
            default: return "PATIENT";
        }
    }
}
