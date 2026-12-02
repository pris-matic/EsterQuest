using System;

public enum PurificationEsterControlId { PreFilter, Wash, Outlet, Drying, Distillation }
public enum WorkupUseChoice { Unset, Bypass, Use }
public enum WorkupWashChoice { Unset, None, Water, Bicarbonate, Hydroxide }
public enum WorkupOutletChoice { Unset, Organic, Aqueous }

// All five positions require a deliberate choice. Bypass is different from unset.
public sealed class PurificationEsterWorkupChoices
{
    public WorkupUseChoice PreFilter { get; private set; }
    public WorkupWashChoice Wash { get; private set; }
    public WorkupOutletChoice Outlet { get; private set; }
    public WorkupUseChoice Drying { get; private set; }
    public WorkupUseChoice Distillation { get; private set; }

    public bool IsComplete => !FirstMissing.HasValue;
    public PurificationEsterControlId? FirstMissing =>
        PreFilter == WorkupUseChoice.Unset ? PurificationEsterControlId.PreFilter :
        Wash == WorkupWashChoice.Unset ? PurificationEsterControlId.Wash :
        Outlet == WorkupOutletChoice.Unset ? PurificationEsterControlId.Outlet :
        Drying == WorkupUseChoice.Unset ? PurificationEsterControlId.Drying :
        Distillation == WorkupUseChoice.Unset ? PurificationEsterControlId.Distillation :
        (PurificationEsterControlId?)null;

    public void SetPreFilter(WorkupUseChoice value) { PreFilter = value; }
    public void SetWash(WorkupWashChoice value) { Wash = value; }
    public void SetOutlet(WorkupOutletChoice value) { Outlet = value; }
    public void SetDrying(WorkupUseChoice value) { Drying = value; }
    public void SetDistillation(WorkupUseChoice value) { Distillation = value; }
    public void Reset()
    {
        PreFilter = WorkupUseChoice.Unset;
        Wash = WorkupWashChoice.Unset;
        Outlet = WorkupOutletChoice.Unset;
        Drying = WorkupUseChoice.Unset;
        Distillation = WorkupUseChoice.Unset;
    }
}
