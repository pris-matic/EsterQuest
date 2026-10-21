using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class AspirinCaseController2D : MonoBehaviour, ILevelObjectiveState
{
    [SerializeField] private TMP_Text[] slotLabels;

    private readonly Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice> selected =
        new Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice>();
    private bool acceptedReviewEmitted;

    public event Action<AspirinEvidenceStation, AspirinEvidenceChoice> EvidenceChanged;
    public event Action<AspirinEvidenceStation> EvidenceInspected;
    public event Action<AspirinCaseReview> Reviewed;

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
        if (!IsActiveRoom || !AspirinCaseRules.IsChoiceForStation(station, choice))
            return false;
        if (GetSelection(station) == choice) return true;
        selected[station] = choice;
        RefreshSlots();
        EvidenceChanged?.Invoke(station, choice);
        JournalManager.Instance?.SetObjective(GetObjectiveOnEntry());
        return true;
    }

    public void NotifyInspected(AspirinEvidenceStation station)
    {
        if (IsActiveRoom) EvidenceInspected?.Invoke(station);
    }

    public AspirinCaseReview Review()
    {
        if (!IsActiveRoom)
            return new AspirinCaseReview(AspirinReviewStatus.Incomplete,
                AspirinEvidenceStation.Structure, AspirinEvidenceChoice.None);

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

    private void RefreshSlots()
    {
        if (slotLabels == null) return;
        for (int i = 0; i < slotLabels.Length && i < 4; i++)
        {
            if (slotLabels[i] == null) continue;
            AspirinEvidenceStation station = (AspirinEvidenceStation)i;
            slotLabels[i].text = station.ToString().ToUpperInvariant() + "\n" +
                ShortLabel(GetSelection(station));
        }
    }

    public static string ShortLabel(AspirinEvidenceChoice choice)
    {
        switch (choice)
        {
            case AspirinEvidenceChoice.None: return "CHOOSE";
            case AspirinEvidenceChoice.StructureIsolatedAspirin: return "ISOLATED ASPIRIN";
            case AspirinEvidenceChoice.StructureCrudeAspirin: return "CRUDE ASPIRIN";
            case AspirinEvidenceChoice.StructureSalicylicAcid: return "SALICYLIC ACID";
            case AspirinEvidenceChoice.StructureMethylSalicylate: return "METHYL SALICYLATE";
            case AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm: return "ANHYDRIDE + ACID + WARM";
            case AspirinEvidenceChoice.ReactionFischerWater: return "ACID + ALCOHOL";
            case AspirinEvidenceChoice.ReactionWrongDonor: return "WRONG DONOR";
            case AspirinEvidenceChoice.ReactionMissingConditions: return "NO CONDITIONS";
            case AspirinEvidenceChoice.IsolationCoolFilterSolid: return "COOL, FILTER, SOLID";
            case AspirinEvidenceChoice.IsolationFilterFirst: return "FILTER FIRST";
            case AspirinEvidenceChoice.IsolationFiltrate: return "KEEP FILTRATE";
            case AspirinEvidenceChoice.IsolationAppearanceMeansPure: return "LOOKS PURE";
            case AspirinEvidenceChoice.ApplicationResearchCandidate: return "RESEARCH SAMPLE";
            case AspirinEvidenceChoice.ApplicationSameAsSalicylic: return "SAME AS START";
            case AspirinEvidenceChoice.ApplicationScentProof: return "SCENT PROVES IT";
            default: return "PATIENT READY";
        }
    }
}
