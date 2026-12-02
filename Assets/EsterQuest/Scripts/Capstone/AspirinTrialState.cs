using System;

public enum AspirinTrialStarter { None, SalicylicAcid, BenzoicAcid, MethylSalicylate, Phenol }
public enum AspirinTrialSiteChoice { Unset, PhenolicOH, CarboxylGroup, AromaticRing, NoSuitablePhenolicOH }
public enum AspirinTrialPartner { None, EthanoicAnhydride, EthanoicAcid, Ethanol, PropanoicAnhydride }
public enum AspirinTrialCatalyst { None, SulfuricAcid, PhosphoricAcid, Water }
public enum AspirinTrialCooling { Unset, Cool, Bypass }
public enum AspirinTrialSeparation { Unset, FilterAfterCooling, FilterBeforeCooling, Distillation }
public enum AspirinTrialOutlet { Unset, RetainedSolid, Filtrate }
public enum AspirinTrialFilterPaper { Unset, Matching, Undersized }
public enum AspirinTrialRinse { Unset, Cold, Hot, Skip }
public enum AspirinTrialSolvent { Unset, ModestWarm, ExcessWarm, Skip }
public enum AspirinTrialRecollection { Unset, CoolThenFilter, FilterWhileWarm }
public enum AspirinTrialPolishOutcome { CleanCrystals, LowYield, BroadRange, NoCrystals, NonTarget }
public enum AspirinTrialWorkupStage { Unloaded, FirstPass, Rinsed, Dissolved, Cooling, Cooled, RemovedEarly, Filtered, Dry, WashedWet }
public enum AspirinTrialWorkupAction { PickUp, RinseCold, RinseHot, DissolveModest, DissolveExcess, PlaceCooling, TakeCooling, Filter, Dry, Restart, FinalWashCold, FinalWashHot, AddWarmEthanolPortion, SelectColdRinseWater, SelectHotRinseWater }
public enum AspirinTrialPhase { DockInputs, PrepareReaction, FeedReaction, ConfigureRoute, Polish, CheckQuality, PresentSample, DispatchStarter, DiagnoseStructure, PrepareCharge }
public enum AspirinTrialReactionOutcome { CrudeAspirin, NonTarget, IncompleteConversion, ProlongedExposure }
public enum AspirinTrialProductIdentity { Aspirin, OPropionylSalicylicAcid, OtherNonTarget }
public enum AspirinTrialQualityPattern { NearAspirinReference, NarrowShifted, BroadOrDepressed }
public enum AspirinTrialCoProduct { None, EthanoicAcid, PropanoicAcid }
public enum AspirinTrialJarOutcome { IsolatedAspirinCrystals, NonTargetResult, NoCrystalsAtFilter, AspirinInFiltrate, DistillationNoCrystals, RetainedAnalogCrystals, AnalogInFiltrate, RetainedNonTargetSolid, FilterGapLoss }
public enum AspirinTrialReviewStatus { MissingSample, WrongReaction, WrongIsolation, MissingPolish, WrongPolish, WetSample, MissingQuality, WrongQuality, Accepted, WrongDiagnosis, IncompleteWarm, ProlongedWarm, ReagentLimited, InsufficientSample }

// A hold is local to one apparatus. Cancelling never invokes chemistry state.
public sealed class AspirinTrialHoldProgress
{
    private readonly float duration;
    private float elapsed;
    public bool IsActive { get; private set; }
    public float Fraction => IsActive ? Math.Min(1f, elapsed / duration) : 0f;

    public AspirinTrialHoldProgress(float seconds)
    {
        duration = Math.Max(0.1f, seconds);
    }

    public void Begin() { elapsed = 0f; IsActive = true; }
    public void Cancel() { elapsed = 0f; IsActive = false; }
    public bool Advance(float seconds, bool keyHeld)
    {
        if (!IsActive) return false;
        if (!keyHeld) { Cancel(); return false; }
        elapsed += Math.Max(0f, seconds);
        if (elapsed < duration) return false;
        Cancel();
        return true;
    }
}

public sealed class AspirinTrialStarterCarrier
{
    public AspirinTrialStarter Starter { get; }
    public int SelectionVersion { get; }

    internal AspirinTrialStarterCarrier(AspirinTrialStarter starter, int version)
    {
        Starter = starter;
        SelectionVersion = version;
    }
}

public sealed class AspirinTrialPreparedCharge
{
    public AspirinTrialStarterCarrier SourceCarrier { get; }
    public float MassGrams { get; }
    public bool IsFlaskDry { get; }
    public int PreparationVersion { get; }

    internal AspirinTrialPreparedCharge(AspirinTrialStarterCarrier carrier,
        float massGrams, bool isFlaskDry, int version)
    {
        SourceCarrier = carrier;
        MassGrams = massGrams;
        IsFlaskDry = isFlaskDry;
        PreparationVersion = version;
    }
}

public sealed class AspirinTrialDiagnosis
{
    public AspirinTrialStarterCarrier SourceCarrier { get; }
    public AspirinTrialSiteChoice SiteChoice { get; }
    public bool IsAccurate { get; }
    public bool IsTargetSuitable { get; }
    public string Observation { get; }

    internal AspirinTrialDiagnosis(AspirinTrialStarterCarrier carrier,
        AspirinTrialSiteChoice site, bool accurate, bool suitable, string observation)
    {
        SourceCarrier = carrier;
        SiteChoice = site;
        IsAccurate = accurate;
        IsTargetSuitable = suitable;
        Observation = observation;
    }
}

public sealed class AspirinTrialReaction
{
    public AspirinTrialPreparedCharge SourceCharge { get; }
    public AspirinTrialStarterCarrier SourceCarrier { get; }
    public AspirinTrialStarter Starter { get; }
    public float StarterMassGrams => SourceCharge.MassGrams;
    public bool IsFlaskDry => SourceCharge.IsFlaskDry;
    public AspirinTrialPartner Partner { get; }
    public float PartnerVolumeMl { get; }
    public AspirinTrialCatalyst Catalyst { get; }
    public int CatalystDropCount { get; }
    public float AnhydrideEquivalents { get; }
    public bool IsReagentLimited { get; }
    public float EstimatedCrudeMassGrams { get; }
    public bool HeaterDocked { get; }
    public int InputVersion { get; }
    public int RunVersion { get; }
    public AspirinTrialReactionOutcome Outcome { get; }
    public ModeledWarmExposure Exposure { get; }
    public ModeledWarmStopMethod StopMethod { get; }
    public AspirinTrialProductIdentity ProductIdentity { get; }
    public AspirinTrialCoProduct CoProduct { get; }
    public bool ContainsAspirin => ProductIdentity == AspirinTrialProductIdentity.Aspirin;
    public string MistakeKey { get; }
    public string Observation { get; }

    internal AspirinTrialReaction(AspirinTrialPreparedCharge charge,
        AspirinTrialStarter starter, AspirinTrialPartner partner,
        float partnerVolumeMl, AspirinTrialCatalyst catalyst, int catalystDropCount,
        float anhydrideEquivalents, bool isReagentLimited,
        float estimatedCrudeMassGrams, bool heaterDocked,
        int inputVersion, int runVersion,
        AspirinTrialReactionOutcome outcome, AspirinTrialProductIdentity identity,
        AspirinTrialCoProduct coProduct, ModeledWarmExposure exposure,
        ModeledWarmStopMethod stopMethod,
        string mistakeKey, string observation)
    {
        SourceCharge = charge; SourceCarrier = charge.SourceCarrier;
        Starter = starter; Partner = partner; Catalyst = catalyst;
        PartnerVolumeMl = partnerVolumeMl; CatalystDropCount = catalystDropCount;
        AnhydrideEquivalents = anhydrideEquivalents;
        IsReagentLimited = isReagentLimited;
        EstimatedCrudeMassGrams = estimatedCrudeMassGrams;
        HeaterDocked = heaterDocked; InputVersion = inputVersion; RunVersion = runVersion;
        Outcome = outcome; ProductIdentity = identity; CoProduct = coProduct;
        Exposure = exposure; StopMethod = stopMethod;
        MistakeKey = mistakeKey; Observation = observation;
    }
}

public sealed class AspirinTrialJar
{
    public AspirinTrialReaction SourceReaction { get; }
    public int InputVersion { get; }
    public int SourceRunVersion { get; }
    public int RouteVersion { get; }
    public int SendVersion { get; }
    public AspirinTrialCooling Cooling { get; }
    public AspirinTrialSeparation Separation { get; }
    public AspirinTrialOutlet Outlet { get; }
    public bool AqueousStepApplied { get; }
    public AspirinTrialRinse FirstRinse { get; }
    public float RecoveredMassGrams { get; }
    public AspirinTrialJarOutcome Outcome { get; }
    public bool ContainsIdentifiedAspirin => SourceReaction.ContainsAspirin;
    public bool IsolatedAspirinCrystals => Outcome == AspirinTrialJarOutcome.IsolatedAspirinCrystals;
    public bool HasRetainedCrystals => IsolatedAspirinCrystals ||
        Outcome == AspirinTrialJarOutcome.RetainedAnalogCrystals ||
        Outcome == AspirinTrialJarOutcome.RetainedNonTargetSolid;
    public bool ResidueContainsAspirin => SourceReaction.ContainsAspirin &&
        Outcome == AspirinTrialJarOutcome.DistillationNoCrystals;
    public string MistakeKey { get; }
    public string Observation { get; }

    internal AspirinTrialJar(AspirinTrialReaction source, int routeVersion, int sendVersion,
        AspirinTrialCooling cooling, AspirinTrialSeparation separation, AspirinTrialOutlet outlet,
        AspirinTrialJarOutcome outcome, string mistakeKey, string observation,
        bool aqueousStepApplied, AspirinTrialRinse firstRinse, float recoveredMassGrams)
    {
        SourceReaction = source; InputVersion = source.InputVersion;
        SourceRunVersion = source.RunVersion; RouteVersion = routeVersion;
        SendVersion = sendVersion; Cooling = cooling; Separation = separation;
        Outlet = outlet; Outcome = outcome; MistakeKey = mistakeKey;
        AqueousStepApplied = aqueousStepApplied; FirstRinse = firstRinse;
        RecoveredMassGrams = recoveredMassGrams;
        Observation = observation;
    }
}

public sealed class AspirinTrialPolishedSample
{
    public AspirinTrialJar SourceJar { get; }
    public int PolishVersion { get; }
    public int RunVersion { get; }
    public AspirinTrialRinse Rinse { get; }
    public AspirinTrialRinse FinalWash { get; }
    public float RecoveredMassGrams { get; }
    public AspirinTrialSolvent Solvent { get; }
    public AspirinTrialRecollection Recollection { get; }
    public AspirinTrialPolishOutcome Outcome { get; }
    public bool IsDry { get; }
    public string MistakeKey { get; }
    public string Observation { get; }

    internal AspirinTrialPolishedSample(AspirinTrialJar jar, int polishVersion,
        int runVersion, AspirinTrialRinse rinse, AspirinTrialSolvent solvent,
        AspirinTrialRecollection recollection, AspirinTrialPolishOutcome outcome,
        bool dry, string key, string observation,
        AspirinTrialRinse finalWash = AspirinTrialRinse.Unset,
        float recoveredMassGrams = 0f)
    {
        SourceJar = jar; PolishVersion = polishVersion; RunVersion = runVersion;
        Rinse = rinse; FinalWash = finalWash;
        RecoveredMassGrams = recoveredMassGrams;
        Solvent = solvent; Recollection = recollection;
        Outcome = outcome; IsDry = dry; MistakeKey = key;
        Observation = observation;
    }
}

public sealed class AspirinTrialQualityObservation
{
    public AspirinTrialPolishedSample SourceSample { get; }
    public bool Supportive { get; }
    public AspirinTrialQualityPattern Pattern { get; }
    public string Observation { get; }

    internal AspirinTrialQualityObservation(AspirinTrialPolishedSample sample,
        bool supportive, AspirinTrialQualityPattern pattern, string observation)
    {
        SourceSample = sample; Supportive = supportive; Pattern = pattern;
        Observation = observation;
    }
}

public sealed class AspirinTrialReview
{
    public AspirinTrialReviewStatus Status { get; }
    public AspirinTrialReaction SourceReaction { get; }
    public AspirinTrialJar Jar { get; }
    public AspirinTrialPolishedSample PolishedSample { get; }
    public AspirinTrialQualityObservation Quality { get; }
    public string MistakeKey { get; }
    public string Observation { get; }
    public bool Accepted => Status == AspirinTrialReviewStatus.Accepted;

    internal AspirinTrialReview(AspirinTrialReviewStatus status,
        AspirinTrialReaction reaction, AspirinTrialJar jar,
        AspirinTrialPolishedSample polished,
        AspirinTrialQualityObservation quality, string mistakeKey,
        string observation)
    {
        Status = status; SourceReaction = reaction; Jar = jar;
        PolishedSample = polished; Quality = quality;
        MistakeKey = mistakeKey; Observation = observation;
    }
}

// Pure Room 6 model. No earlier room controller can complete progression here.
public sealed class AspirinTrialState
{
    public const float MinimumReviewMassGrams = 0.25f;
    private readonly ModeledWarmCycle warmCycle = new ModeledWarmCycle();
    private AspirinTrialPolishedSample sampleAcceptedByMentor;
    public ModeledWarmStage WarmStage => warmCycle.Stage;
    public float WarmCoolingRemainingSeconds => warmCycle.CoolingRemainingSeconds;
    public AspirinTrialStarter Starter { get; private set; }
    public AspirinTrialStarter HeldStarterCandidate { get; private set; }
    public AspirinTrialStarterCarrier CurrentStarterCarrier { get; private set; }
    public AspirinTrialStarterCarrier HeldStarterCarrier { get; private set; }
    public AspirinTrialStarterCarrier FedAnalyzerCarrier { get; private set; }
    public AspirinTrialStarterCarrier HeldDiagnosedCarrier { get; private set; }
    public AspirinTrialStarterCarrier LoadedSynthesisCarrier { get; private set; }
    public AspirinTrialStarterCarrier ReceivedPreparationCarrier { get; private set; }
    public AspirinTrialPreparedCharge CurrentPreparedCharge { get; private set; }
    public AspirinTrialPreparedCharge HeldPreparedCharge { get; private set; }
    public AspirinTrialPreparedCharge LoadedSynthesisCharge { get; private set; }
    public float PreparationMassGrams { get; private set; }
    public bool IsPreparationBalanceTared { get; private set; }
    public bool IsPreparationFlaskDry { get; private set; } = true;
    public int PreparationVersion { get; private set; }
    public AspirinTrialSiteChoice SiteChoice { get; private set; }
    public AspirinTrialDiagnosis CurrentDiagnosis { get; private set; }
    public int SelectionVersion { get; private set; }
    public AspirinTrialPartner Partner { get; private set; }
    public AspirinTrialCatalyst Catalyst { get; private set; }
    public AspirinTrialCatalyst ChargedCatalyst { get; private set; }
    public float MeasuredPartnerVolumeMl { get; private set; }
    public float PouredPartnerVolumeMl { get; private set; }
    public int CatalystDropCount { get; private set; }
    public bool BathPlaced { get; private set; }
    public bool VesselPlaced { get; private set; }
    public bool HeaterDocked { get; private set; }
    public AspirinTrialCooling Cooling { get; private set; }
    public AspirinTrialSeparation Separation { get; private set; }
    public AspirinTrialOutlet Outlet { get; private set; }
    public AspirinTrialFilterPaper FilterPaper { get; private set; }
    public bool VacuumConnected { get; private set; }
    public AspirinTrialReaction CurrentReaction { get; private set; }
    public AspirinTrialReaction FedReaction { get; private set; }
    public bool IsWaterAdded { get; private set; }
    public AspirinTrialJar CurrentJar { get; private set; }
    public AspirinTrialReaction HeldReaction { get; private set; }
    public AspirinTrialJar HeldResult { get; private set; }
    public AspirinTrialJar FedPolishingJar { get; private set; }
    public AspirinTrialRinse Rinse { get; private set; }
    public AspirinTrialSolvent Solvent { get; private set; }
    public AspirinTrialRecollection Recollection { get; private set; }
    public AspirinTrialPolishedSample CurrentPolishedSample { get; private set; }
    public AspirinTrialPolishedSample HeldPolishedSample { get; private set; }
    public bool MentorHasCurrentSample => CurrentPolishedSample != null &&
        ReferenceEquals(CurrentPolishedSample, sampleAcceptedByMentor);
    public AspirinTrialQualityObservation CurrentQuality { get; private set; }
    public int InputVersion { get; private set; }
    public int RouteVersion { get; private set; }
    public int RunVersion { get; private set; }
    public int SendVersion { get; private set; }
    public int PolishVersion { get; private set; }
    public int PolishRunVersion { get; private set; }
    public AspirinTrialWorkupStage WorkupStage { get; private set; }
    public bool IsWorkupCarried { get; private set; }
    public bool IsWorkupParkedAtFeed { get; private set; }
    public int WorkupVersion { get; private set; }
    public int EthanolPortions { get; private set; }
    public float DissolutionFraction01 => Math.Min(1f, EthanolPortions / 2f);
    public bool CrystalsVisible => WorkupStage == AspirinTrialWorkupStage.Cooled ||
        (CurrentPolishedSample != null &&
         CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals);
    public AspirinTrialRinse SelectedRinseWater { get; private set; }
    public bool HasFilledWashBottle { get; private set; }
    public bool IsWorkupWaterAdded { get; private set; }
    private const float WorkupCoolingSeconds = 2.6f;
    private float workupCoolingRemaining;
    public float WorkupCoolingFraction => WorkupStage == AspirinTrialWorkupStage.Cooling
        ? 1f - workupCoolingRemaining / WorkupCoolingSeconds :
        WorkupStage == AspirinTrialWorkupStage.Cooled ? 1f : 0f;

    // A station finishes when it has produced the artifact needed by the next one.
    // Intermediate choices inside a station do not advance the room objective.
    public int ActiveStation
    {
        get
        {
            if (CurrentStarterCarrier == null) return 1;
            if (CurrentPreparedCharge == null) return 2;
            if (CurrentReaction == null) return 3;
            if (CurrentJar == null || !CurrentJar.HasRetainedCrystals ||
                (!ReferenceEquals(HeldResult, CurrentJar) &&
                 !ReferenceEquals(FedPolishingJar, CurrentJar))) return 4;
            if (CurrentPolishedSample == null || !CurrentPolishedSample.IsDry)
                return 5;
            return 6;
        }
    }

    public AspirinTrialPhase ObjectivePhase
    {
        get
        {
            if (CurrentStarterCarrier == null) return AspirinTrialPhase.DispatchStarter;
            if (CurrentPreparedCharge == null) return AspirinTrialPhase.PrepareCharge;
            if (CurrentReaction == null) return AspirinTrialPhase.PrepareReaction;
            if (FedReaction == null) return AspirinTrialPhase.FeedReaction;
            if (CurrentJar == null || !CurrentJar.HasRetainedCrystals ||
                (!ReferenceEquals(HeldResult, CurrentJar) &&
                 !ReferenceEquals(FedPolishingJar, CurrentJar)))
                return AspirinTrialPhase.ConfigureRoute;
            if (CurrentPolishedSample == null || !CurrentPolishedSample.IsDry)
                return AspirinTrialPhase.Polish;
            return AspirinTrialPhase.PresentSample;
        }
    }

    public void SetStarter(AspirinTrialStarter value)
    {
        if (Starter == value) return;
        HeldStarterCandidate = AspirinTrialStarter.None;
        Starter = value;
        ClearStarterHandoffs();
        InvalidateInput();
    }

    public bool TryPickStarterCandidate(AspirinTrialStarter value, out string reason)
    {
        if (value == AspirinTrialStarter.None)
        { reason = "Choose a sample from the rack."; return false; }
        ParkHeldArtifact();
        HeldStarterCandidate = value;
        reason = "Carry this sample to the dispatch pad. Its structure can be inspected at the rack.";
        return true;
    }

    public bool TryReturnStarterCandidate(out string reason)
    {
        if (HeldStarterCandidate == AspirinTrialStarter.None)
        { reason = "No rack sample is being carried."; return false; }
        HeldStarterCandidate = AspirinTrialStarter.None;
        reason = "The sample is back on the rack; the current batch remains available.";
        return true;
    }

    public bool TryDispatchHeldStarter(out string reason)
    {
        if (HeldStarterCandidate == AspirinTrialStarter.None)
        { reason = "Pick up a rack sample before dispatching."; return false; }
        AspirinTrialStarter candidate = HeldStarterCandidate;
        bool dispatched = TryDispatchStarter(candidate, out reason);
        if (dispatched) HeldStarterCandidate = AspirinTrialStarter.None;
        return dispatched;
    }

    public bool TryDispatchStarter(AspirinTrialStarter value, out string reason)
    {
        if (value == AspirinTrialStarter.None)
        { reason = "Pick up a starter sample for the dispatch pad."; return false; }
        Starter = value;
        HeldStarterCandidate = AspirinTrialStarter.None;
        ClearStarterHandoffs();
        InvalidateInput();
        CurrentStarterCarrier = new AspirinTrialStarterCarrier(value, SelectionVersion);
        reason = "The selected starter is in a labeled carrier. Receive it at the preparation intake.";
        return true;
    }

    public bool TryHoldStarterCarrier(AspirinTrialStarterCarrier carrier, out string reason)
    {
        if (carrier == null || !ReferenceEquals(carrier, CurrentStarterCarrier) ||
            ReferenceEquals(carrier, FedAnalyzerCarrier) ||
            ReferenceEquals(carrier, LoadedSynthesisCarrier))
        { reason = "That starter carrier is no longer on the dispatch shelf."; return false; }
        ParkHeldArtifact();
        HeldStarterCarrier = carrier;
        HeldStarterCandidate = AspirinTrialStarter.None;
        reason = "The selected starter is moving to the preparation intake.";
        return true;
    }

    public bool TryReceiveStarterAtPreparation(out string reason)
    {
        if (CurrentStarterCarrier == null)
        { reason = "Dispatch a starter before using the preparation intake."; return false; }
        if (CurrentPreparedCharge != null || LoadedSynthesisCharge != null)
        { reason = "This starter already has a prepared flask. Reset the bench to weigh it again."; return false; }
        ReceivedPreparationCarrier = CurrentStarterCarrier;
        HeldStarterCarrier = null;
        reason = "The dispatched starter reached the balance. Hold E there to tare, then weigh solid.";
        return true;
    }

    public bool TryTarePreparationBalance(out string reason)
    {
        if (!ReferenceEquals(ReceivedPreparationCarrier, CurrentStarterCarrier) ||
            CurrentStarterCarrier == null)
        { reason = "Receive the current starter at the preparation bench first."; return false; }
        if (CurrentPreparedCharge != null)
        { reason = "The measured charge is sealed. Reset the bench to weigh another."; return false; }
        IsPreparationBalanceTared = true;
        reason = "Balance tared. Hold E to add solid toward the posted 1.0 g reference.";
        return true;
    }

    public bool TryAdjustChargeMass(float deltaGrams, out string reason)
    {
        if (!ReferenceEquals(ReceivedPreparationCarrier, CurrentStarterCarrier) ||
            CurrentStarterCarrier == null || !IsPreparationBalanceTared)
        { reason = "Receive the current starter and tare the balance first."; return false; }
        if (CurrentPreparedCharge != null)
        { reason = "The flask is sealed. Reset the preparation bench before changing mass."; return false; }
        if (float.IsNaN(deltaGrams) || float.IsInfinity(deltaGrams) || deltaGrams == 0f)
        { reason = "Use a nonzero, finite mass adjustment."; return false; }
        PreparationMassGrams = Math.Max(0f, PreparationMassGrams + deltaGrams);
        reason = $"Balance reads {PreparationMassGrams:0.00} g.";
        return true;
    }

    public bool TryMarkPreparationFlaskWet(out string reason)
    {
        if (!ReferenceEquals(ReceivedPreparationCarrier, CurrentStarterCarrier) ||
            CurrentStarterCarrier == null || CurrentPreparedCharge != null)
        { reason = "Inspect the unsealed flask at the current preparation bench."; return false; }
        IsPreparationFlaskDry = false;
        reason = "Rinsing left moisture in this flask. The drying rack can remove it before loading.";
        return true;
    }

    public bool TryDryPreparationFlask(out string reason)
    {
        if (!ReferenceEquals(ReceivedPreparationCarrier, CurrentStarterCarrier) ||
            CurrentStarterCarrier == null || CurrentPreparedCharge != null)
        { reason = "Receive an unsealed flask before using the drying rack."; return false; }
        IsPreparationFlaskDry = true;
        reason = "The reaction flask is clean and dry.";
        return true;
    }

    public bool TrySealPreparedCharge(out string reason)
    {
        if (!ReferenceEquals(ReceivedPreparationCarrier, CurrentStarterCarrier) ||
            CurrentStarterCarrier == null || !IsPreparationBalanceTared)
        { reason = "Receive the current starter and tare the balance first."; return false; }
        if (CurrentPreparedCharge != null)
        { reason = "The prepared flask is already sealed."; return false; }
        if (PreparationMassGrams <= 0f)
        { reason = "Add some measured starter before sealing the flask."; return false; }
        PreparationVersion++;
        CurrentPreparedCharge = new AspirinTrialPreparedCharge(CurrentStarterCarrier,
            PreparationMassGrams, IsPreparationFlaskDry, PreparationVersion);
        HeldPreparedCharge = null;
        LoadedSynthesisCharge = null;
        InvalidateInput();
        reason = $"A flask containing {PreparationMassGrams:0.00} g of the selected starter is ready for the reaction rig.";
        return true;
    }

    public bool TryHoldPreparedCharge(out string reason)
    {
        if (CurrentPreparedCharge == null ||
            !ReferenceEquals(CurrentPreparedCharge.SourceCarrier, CurrentStarterCarrier) ||
            ReferenceEquals(LoadedSynthesisCharge, CurrentPreparedCharge))
        { reason = "Take the current sealed flask from the preparation output."; return false; }
        ParkHeldArtifact();
        HeldPreparedCharge = CurrentPreparedCharge;
        reason = "The measured starter is sealed in its flask. Load it at the reaction rig.";
        return true;
    }

    public bool TryResetPreparation(out string reason)
    {
        if (CurrentStarterCarrier == null)
        { reason = "Dispatch a starter before resetting its preparation bench."; return false; }
        ClearPreparation();
        ReceivedPreparationCarrier = CurrentStarterCarrier;
        InvalidateInput();
        reason = "Preparation reset. The current dispatched starter remains at the balance; hold E to tare and weigh again.";
        return true;
    }

    public bool TryFeedAnalyzer(out string reason)
    {
        if (CurrentStarterCarrier == null ||
            !ReferenceEquals(HeldStarterCarrier, CurrentStarterCarrier))
        { reason = "Take the current starter carrier from the dispatch shelf first."; return false; }
        FedAnalyzerCarrier = CurrentStarterCarrier;
        HeldStarterCarrier = null;
        reason = "The analyzer has this starter's structure. Choose the group expected to change.";
        return true;
    }

    public void SetSiteChoice(AspirinTrialSiteChoice value)
    {
        if (SiteChoice == value) return;
        SiteChoice = value;
        // A lever change edits the proposed note, not the saved scan. Keep the
        // physical batch intact, but require the analyzer to record this note.
        CurrentDiagnosis = null;
    }

    public bool TryAnalyze(out string reason)
    {
        if (CurrentStarterCarrier == null ||
            !ReferenceEquals(FedAnalyzerCarrier, CurrentStarterCarrier))
        { reason = "Feed the current starter carrier into the analyzer first."; return false; }
        if (SiteChoice == AspirinTrialSiteChoice.Unset)
        { reason = "Mark the group expected to change before reading the analyzer."; return false; }
        bool suitable = Starter == AspirinTrialStarter.SalicylicAcid;
        bool accurate = SiteChoice == AspirinTrialSiteChoice.PhenolicOH &&
            (suitable || Starter == AspirinTrialStarter.MethylSalicylate ||
             Starter == AspirinTrialStarter.Phenol) ||
            SiteChoice == AspirinTrialSiteChoice.NoSuitablePhenolicOH &&
            Starter == AspirinTrialStarter.BenzoicAcid;
        reason = Starter == AspirinTrialStarter.BenzoicAcid
            ? "This starter has COOH but no phenolic ring OH to acetylate."
            : Starter == AspirinTrialStarter.MethylSalicylate
                ? "This starter has phenolic OH, but its acid group is already a methyl ester."
                : Starter == AspirinTrialStarter.Phenol
                    ? "This starter has phenolic OH, but no COOH group for aspirin's acid site."
                    : "The scan shows both a phenolic ring OH and a carboxylic acid group. Your marked site is recorded for the final explanation.";
        CurrentDiagnosis = new AspirinTrialDiagnosis(CurrentStarterCarrier,
            SiteChoice, accurate, suitable, reason);
        return true;
    }

    public bool TryHoldDiagnosedCarrier(out string reason)
    {
        if (CurrentDiagnosis == null || CurrentStarterCarrier == null ||
            !ReferenceEquals(CurrentDiagnosis.SourceCarrier, CurrentStarterCarrier) ||
            ReferenceEquals(LoadedSynthesisCarrier, CurrentStarterCarrier))
        { reason = "Analyze the current starter before taking its carrier."; return false; }
        ParkHeldArtifact();
        HeldDiagnosedCarrier = CurrentStarterCarrier;
        HeldStarterCandidate = AspirinTrialStarter.None;
        reason = "Carry this diagnosed starter to the synthesis rig.";
        return true;
    }

    public bool TryLoadSynthesis(out string reason)
    {
        if (CurrentPreparedCharge == null ||
            !ReferenceEquals(CurrentPreparedCharge.SourceCarrier, CurrentStarterCarrier) ||
            !ReferenceEquals(HeldPreparedCharge, CurrentPreparedCharge))
        { reason = "Receive, weigh, seal, and take the current prepared flask first."; return false; }
        LoadedSynthesisCharge = CurrentPreparedCharge;
        LoadedSynthesisCarrier = CurrentStarterCarrier;
        HeldPreparedCharge = null;
        reason = "Measured starter flask loaded. Add measured liquid and catalyst at the vessel.";
        return true;
    }

    public void ResetDispatch()
    {
        Starter = AspirinTrialStarter.None;
        HeldStarterCandidate = AspirinTrialStarter.None;
        ClearStarterHandoffs();
        InvalidateInput();
    }
    public void SetPartner(AspirinTrialPartner value)
    {
        TrySetPartner(value, out _);
    }
    public void SetCatalyst(AspirinTrialCatalyst value)
    {
        // Legacy direct state setup used by existing fixtures. World bottles
        // call TrySetCatalyst and require the separate charging interaction.
        if (TrySetCatalyst(value, out _) && value != AspirinTrialCatalyst.None)
            TryChargeCatalystDropper(out _);
    }

    public bool TrySetPartner(AspirinTrialPartner value, out string reason)
    {
        if (Partner == value)
        { reason = "The same reaction partner remains selected."; return true; }
        if (PouredPartnerVolumeMl > 0f)
        { reason = "Liquid is already in the flask. Reset the rig to change partners."; return false; }
        Partner = value;
        MeasuredPartnerVolumeMl = 0f;
        InvalidateInput();
        reason = "Partner selected. Measure its volume in the graduated cylinder.";
        return true;
    }

    public bool TrySetCatalyst(AspirinTrialCatalyst value, out string reason)
    {
        if (Catalyst == value)
        { reason = "The same source bottle remains selected."; return true; }
        if (CatalystDropCount > 0)
        { reason = "Catalyst drops are already in the flask. Reset the rig before choosing another source."; return false; }
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The flask is already warming. Reset the rig before changing its contents."; return false; }
        if (value != AspirinTrialCatalyst.None &&
            value != AspirinTrialCatalyst.PhosphoricAcid &&
            value != AspirinTrialCatalyst.Water &&
            value != AspirinTrialCatalyst.SulfuricAcid)
        { reason = "Choose a labeled source bottle."; return false; }
        Catalyst = value;
        ChargedCatalyst = AspirinTrialCatalyst.None;
        CatalystDropCount = 0;
        InvalidateInput();
        reason = "Source selected. Charge the separate dropper, then dose the flask.";
        return true;
    }

    public bool TryChargeCatalystDropper(out string reason)
    {
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The flask is warming. Do not refill the dropper during this run."; return false; }
        if (Catalyst == AspirinTrialCatalyst.None)
        { reason = "Choose one labeled source bottle first."; return false; }
        ChargedCatalyst = Catalyst;
        reason = "Dropper charged with " + Catalyst + ". Dose the vessel at its marked point.";
        return true;
    }

    public bool TryMeasurePartnerVolume(float deltaMl, out string reason)
    {
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The reaction is already warming; reset the rig to revise its contents."; return false; }
        if (LoadedSynthesisCharge == null ||
            !ReferenceEquals(LoadedSynthesisCharge, CurrentPreparedCharge))
        { reason = "Load the current prepared flask before measuring liquid."; return false; }
        if (Partner == AspirinTrialPartner.None)
        { reason = "Dock a liquid partner before filling the cylinder."; return false; }
        if (float.IsNaN(deltaMl) || float.IsInfinity(deltaMl) || deltaMl <= 0f)
        { reason = "Add a positive, finite volume to the cylinder."; return false; }
        MeasuredPartnerVolumeMl += deltaMl;
        reason = $"Cylinder reads {MeasuredPartnerVolumeMl:0.00} mL. Pour or discard this measurement.";
        return true;
    }

    public bool TryDiscardMeasuredPartner(out string reason)
    {
        if (MeasuredPartnerVolumeMl <= 0f)
        { reason = "The graduated cylinder is already empty."; return false; }
        MeasuredPartnerVolumeMl = 0f;
        reason = "Cylinder emptied to waste. No liquid was added to the flask.";
        return true;
    }

    public bool TryPourPartner(out string reason)
    {
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The reaction is already warming; reset the rig to revise its contents."; return false; }
        if (LoadedSynthesisCharge == null ||
            !ReferenceEquals(LoadedSynthesisCharge, CurrentPreparedCharge) ||
            Partner == AspirinTrialPartner.None || MeasuredPartnerVolumeMl <= 0f)
        { reason = "Load the prepared flask and measure a partner portion before pouring."; return false; }
        PouredPartnerVolumeMl += MeasuredPartnerVolumeMl;
        MeasuredPartnerVolumeMl = 0f;
        InvalidateInput();
        reason = $"The flask now contains {PouredPartnerVolumeMl:0.00} mL of the selected liquid.";
        return true;
    }

    public bool TryAddCatalystDrop(out string reason)
    {
        if (LoadedSynthesisCharge == null ||
            !ReferenceEquals(LoadedSynthesisCharge, CurrentPreparedCharge))
        { reason = "Load the current prepared flask before adding drops."; return false; }
        if (Catalyst == AspirinTrialCatalyst.None)
        { reason = "Choose a source bottle before adding a drop."; return false; }
        if (ChargedCatalyst != Catalyst)
        { reason = "Charge the dropper from the selected bottle first."; return false; }
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The reaction is already warming; reset the rig to revise its contents."; return false; }
        if (CatalystDropCount >= 5)
        { reason = "Five drops are already visible in the flask."; return false; }
        CatalystDropCount++;
        InvalidateInput();
        reason = $"{CatalystDropCount} drop(s) entered the flask.";
        return true;
    }
    public void SetHeaterDocked(bool value)
    {
        if (HeaterDocked == value) return;
        // In transit the heater is neither at the bath nor PARKED. Do not
        // invalidate an active run until the player reaches a stop action.
        if (WarmStage != ModeledWarmStage.Idle) return;
        HeaterDocked = value;
        // The position of an idle heater cannot alter an already produced
        // vial. The next RUN still requires it to be docked again.
        if (CurrentReaction == null) InvalidateInput();
    }
    public void SetBathPlaced(bool value)
    {
        if (WarmStage != ModeledWarmStage.Idle || BathPlaced == value) return;
        BathPlaced = value;
        if (!value) VesselPlaced = false;
        if (CurrentReaction == null) InvalidateInput();
    }
    public void SetVesselPlaced(bool value)
    {
        if (WarmStage != ModeledWarmStage.Idle || VesselPlaced == value ||
            (value && !BathPlaced)) return;
        VesselPlaced = value;
        if (CurrentReaction == null) InvalidateInput();
    }
    public void SetCooling(AspirinTrialCooling value)
    {
        if (Cooling == value) return;
        Cooling = value; InvalidateRoute();
    }
    public void SetSeparation(AspirinTrialSeparation value)
    {
        if (Separation == value) return;
        Separation = value; InvalidateRoute();
    }
    public void SetOutlet(AspirinTrialOutlet value)
    {
        if (Outlet == value) return;
        Outlet = value; InvalidateRoute();
    }
    public void SetFilterPaper(AspirinTrialFilterPaper value)
    {
        if (FilterPaper == value) return;
        FilterPaper = value;
        InvalidateRoute();
    }
    public void SetVacuumConnected(bool value)
    {
        if (VacuumConnected == value) return;
        VacuumConnected = value;
        InvalidateRoute();
    }
    public void SetRinse(AspirinTrialRinse value)
    {
        if (Rinse == value) return;
        Rinse = value; InvalidatePolish();
    }
    public void SetSolvent(AspirinTrialSolvent value)
    {
        if (Solvent == value) return;
        Solvent = value; InvalidatePolish();
    }
    public void SetRecollection(AspirinTrialRecollection value)
    {
        if (Recollection == value) return;
        Recollection = value; InvalidatePolish();
    }

    public bool TryRun(out string reason)
    {
        if (WarmStage != ModeledWarmStage.Idle)
        { reason = "The bath is already warming or cooling. Stop this run before starting another."; return false; }
        if (CurrentStarterCarrier == null)
        { reason = "Dispatch a starter carrier first."; return false; }
        if (CurrentPreparedCharge == null)
        { reason = "Weigh and seal the selected starter in a prepared flask first."; return false; }
        if (!ReferenceEquals(LoadedSynthesisCharge, CurrentPreparedCharge))
        { reason = "Load the current prepared flask into the synthesis rig."; return false; }
        if (Partner == AspirinTrialPartner.None) { reason = "Dock a reaction partner first."; return false; }
        if (PouredPartnerVolumeMl <= 0f)
        { reason = "Measure and pour a partner liquid into the flask first."; return false; }
        if (!BathPlaced) { reason = "Push the warm-water bath onto the rig support first."; return false; }
        if (!VesselPlaced) { reason = "Push the reaction vessel into the warm-water bath."; return false; }
        if (!HeaterDocked) { reason = "Push the heater to its controlled-warming stop."; return false; }
        if (CatalystDropCount <= 0)
        { reason = "Charge the dropper and add at least one visible drop before RUN."; return false; }
        RunVersion++;
        InvalidateReaction();
        warmCycle.Begin(6f, 18f, 2f);
        reason = "The water bath is warming the vessel. Lift the vessel or push the heater to PARKED when ready.";
        return true;
    }

    public void TickWarm(float seconds)
    {
        warmCycle.Tick(seconds);
        if (warmCycle.TryFinishCooling(out ModeledWarmExposure exposure))
            FinishReaction(exposure, ModeledWarmStopMethod.HeaterRemoved);
    }

    public bool TryLiftVessel(out string reason)
    {
        if (!warmCycle.TryLift(out ModeledWarmExposure exposure))
        { reason = "Start the warm bath before lifting its reaction vessel."; return false; }
        FinishReaction(exposure, ModeledWarmStopMethod.VesselLift);
        reason = CurrentReaction.Observation;
        return true;
    }

    public bool TryRemoveHeater(out string reason)
    {
        if (!warmCycle.TryRemoveHeater())
        { reason = "A warming run is needed before parking the heater."; return false; }
        HeaterDocked = false;
        reason = "Heater parked. The vessel remains in the warm bath while it cools; you can still lift it.";
        return true;
    }

    private void FinishReaction(ModeledWarmExposure exposure,
        ModeledWarmStopMethod stopMethod)
    {
        AspirinTrialPreparedCharge charge = LoadedSynthesisCharge;
        AspirinTrialStarter starter = charge.SourceCarrier.Starter;
        bool suitableCatalyst = CatalystDropCount > 0 &&
            (Catalyst == AspirinTrialCatalyst.SulfuricAcid ||
             Catalyst == AspirinTrialCatalyst.PhosphoricAcid);
        float equivalents = Partner == AspirinTrialPartner.EthanoicAnhydride
            ? 1.46f * PouredPartnerVolumeMl / charge.MassGrams : 0f;
        bool reagentLimited = Partner == AspirinTrialPartner.EthanoicAnhydride &&
            starter == AspirinTrialStarter.SalicylicAcid && equivalents < 1f;
        AspirinTrialProductIdentity identity = starter == AspirinTrialStarter.SalicylicAcid &&
            suitableCatalyst && Partner == AspirinTrialPartner.EthanoicAnhydride
                ? AspirinTrialProductIdentity.Aspirin :
            starter == AspirinTrialStarter.SalicylicAcid && suitableCatalyst &&
            Partner == AspirinTrialPartner.PropanoicAnhydride
                ? AspirinTrialProductIdentity.OPropionylSalicylicAcid :
                AspirinTrialProductIdentity.OtherNonTarget;
        string key = starter == AspirinTrialStarter.BenzoicAcid ? "room6:starter_benzoic" :
            starter == AspirinTrialStarter.MethylSalicylate ? "room6:starter_methyl_salicylate" :
            starter == AspirinTrialStarter.Phenol ? "room6:starter_phenol" :
            !suitableCatalyst ? "room6:condition" :
            Partner == AspirinTrialPartner.PropanoicAnhydride ? "room6:partner_propanoic" :
            identity == AspirinTrialProductIdentity.Aspirin ? string.Empty : "room6:partner";
        if (identity == AspirinTrialProductIdentity.Aspirin)
            key = reagentLimited ? "room6:reagent_limited" :
                exposure == ModeledWarmExposure.Short ? "room6:short_warm" :
                exposure == ModeledWarmExposure.Prolonged ? "room6:prolonged_warm" : key;
        string observation = identity == AspirinTrialProductIdentity.Aspirin
            ? "The modeled reaction produced crude aspirin and ethanoic acid. The phenolic ring oxygen now bears an acetyl group; COOH remains."
            : identity == AspirinTrialProductIdentity.OPropionylSalicylicAcid
                ? "A phenolic ester formed with the longer acyl fragment from propanoic anhydride; COOH remains. Compare the finished solid with the aspirin reference."
                : starter == AspirinTrialStarter.BenzoicAcid
                    ? "Benzoic acid has no phenolic OH to acylate for this target. This trial did not establish aspirin."
                    : starter == AspirinTrialStarter.MethylSalicylate
                        ? "Methyl salicylate has a phenolic OH, but its acid site remains a methyl ester. This is not aspirin."
                        : starter == AspirinTrialStarter.Phenol
                            ? "Phenol may form an ester here, but it has no COOH group to supply aspirin's acid site."
                            : "The completed trial did not establish crude aspirin. Inspect the partner and reaction conditions.";
        if (identity == AspirinTrialProductIdentity.Aspirin &&
            exposure == ModeledWarmExposure.Short)
            observation = "The short warm stage left an aspirin-containing, partly reacted mixture with possible starting-material residue. This is not a controlled research sample.";
        else if (identity == AspirinTrialProductIdentity.Aspirin &&
                 exposure == ModeledWarmExposure.Prolonged)
            observation = "The prolonged warm stage left an aspirin-containing trial with limited, uncertain sample handling. Repeat with a controlled stop for the research sample.";
        else if (exposure != ModeledWarmExposure.Controlled)
            observation += exposure == ModeledWarmExposure.Short
                ? " The warm stage was also stopped early."
                : " The warm stage was also prolonged.";
        if (reagentLimited)
            observation += " Measured anhydride is below one equivalent for the charged starter; unreacted starter may remain.";
        if (!charge.IsFlaskDry)
            observation += " The flask was visibly wet, so some anhydride may have been consumed by water.";
        float recoveredFraction = identity == AspirinTrialProductIdentity.Aspirin
            ? Math.Min(1f, equivalents) : 1f;
        float estimatedCrudeMass = charge.MassGrams * 1.304f * 0.8f * recoveredFraction;
        CurrentReaction = new AspirinTrialReaction(charge,
            starter, Partner, PouredPartnerVolumeMl, Catalyst, CatalystDropCount,
            equivalents, reagentLimited, estimatedCrudeMass,
            true, InputVersion, RunVersion,
            identity == AspirinTrialProductIdentity.Aspirin
                ? reagentLimited || exposure == ModeledWarmExposure.Short
                    ? AspirinTrialReactionOutcome.IncompleteConversion
                    : exposure == ModeledWarmExposure.Prolonged
                        ? AspirinTrialReactionOutcome.ProlongedExposure
                        : AspirinTrialReactionOutcome.CrudeAspirin
                : AspirinTrialReactionOutcome.NonTarget,
            identity,
            identity == AspirinTrialProductIdentity.Aspirin
                ? AspirinTrialCoProduct.EthanoicAcid :
                identity == AspirinTrialProductIdentity.OPropionylSalicylicAcid
                    ? AspirinTrialCoProduct.PropanoicAcid : AspirinTrialCoProduct.None,
            exposure, stopMethod, key, observation);
    }

    public bool TryHoldReaction(AspirinTrialReaction sample, out string reason)
    {
        if (sample == null || !ReferenceEquals(sample, CurrentReaction))
        { reason = "That reaction vial is no longer current."; return false; }
        ParkHeldArtifact();
        HeldReaction = sample;
        HeldStarterCandidate = AspirinTrialStarter.None;
        HeldStarterCarrier = null;
        HeldDiagnosedCarrier = null;
        HeldResult = null;
        HeldPolishedSample = null;
        reason = "The arrived reaction vial is ready for the isolation feed.";
        return true;
    }

    public bool TryFeed(out string reason)
    {
        if (CurrentReaction == null || !ReferenceEquals(HeldReaction, CurrentReaction))
        { reason = "Wait for the current reaction vial at the isolation feed."; return false; }
        FedReaction = CurrentReaction;
        HeldReaction = null;
        IsWaterAdded = false;
        InvalidateResult();
        reason = "The current trial vial entered the isolation feed. Add ice water before SEND.";
        return true;
    }

    public bool TryReceiveReactionFromBelt(int arrivingRunVersion,
        out string reason)
    {
        if (CurrentReaction == null || RunVersion != arrivingRunVersion ||
            CurrentReaction.RunVersion != arrivingRunVersion)
        {
            reason = "That reaction vial is no longer current.";
            return false;
        }
        if (ReferenceEquals(FedReaction, CurrentReaction))
        {
            reason = "This vial is already seated at the isolation feed.";
            return false;
        }
        FedReaction = CurrentReaction;
        HeldReaction = null;
        IsWaterAdded = false;
        InvalidateResult();
        reason = "The current vial reached the isolation feed. Bring ice water to its quench receiver.";
        return true;
    }

    public bool TryAddWater(out string reason)
    {
        if (FedReaction == null || !ReferenceEquals(FedReaction, CurrentReaction))
        { reason = "Feed the current reaction vial before adding ice water."; return false; }
        if (IsWaterAdded)
        { reason = "Ice water has already been added to this vial."; return true; }
        IsWaterAdded = true;
        reason = "Ice water was added to quench the mixture before cooling and filtration.";
        return true;
    }

    public bool TrySend(out string reason)
    {
        if (FedReaction == null || !ReferenceEquals(FedReaction, CurrentReaction))
        { reason = "Feed the current reaction vial first."; return false; }
        if (!IsWaterAdded)
        { reason = "Add ice water to the fed reaction vial before SEND."; return false; }
        if (Separation != AspirinTrialSeparation.Distillation && Cooling == AspirinTrialCooling.Unset)
        { reason = "Choose cooling or bypass before SEND."; return false; }
        if (Separation == AspirinTrialSeparation.Unset)
        { reason = "Choose a separation route before SEND."; return false; }
        if (Separation != AspirinTrialSeparation.Distillation &&
            FilterPaper == AspirinTrialFilterPaper.Unset)
        { reason = "Fit filter paper in the first funnel before SEND."; return false; }
        if (Separation != AspirinTrialSeparation.Distillation && !VacuumConnected)
        { reason = "Connect the first filter's vacuum line before SEND."; return false; }
        if (Separation != AspirinTrialSeparation.Distillation && Outlet == AspirinTrialOutlet.Unset)
        { reason = "Choose retained solid or filtrate before SEND."; return false; }

        SendVersion++;
        InvalidateResult();
        AspirinTrialJarOutcome outcome;
        string key;
        string observation;
        bool analog = FedReaction.ProductIdentity == AspirinTrialProductIdentity.OPropionylSalicylicAcid;
        if (FedReaction.ProductIdentity == AspirinTrialProductIdentity.OtherNonTarget)
        {
            bool retainedStarterSolid = FedReaction.Starter == AspirinTrialStarter.BenzoicAcid &&
                Separation == AspirinTrialSeparation.FilterAfterCooling &&
                Cooling == AspirinTrialCooling.Cool &&
                Outlet == AspirinTrialOutlet.RetainedSolid;
            outcome = retainedStarterSolid
                ? AspirinTrialJarOutcome.RetainedNonTargetSolid
                : AspirinTrialJarOutcome.NonTargetResult;
            key = FedReaction.MistakeKey;
            observation = retainedStarterSolid
                ? "The filter retained a solid from the wrong starter. It can be worked up, but purification cannot make it aspirin."
                : "The chosen route separated material, but this input vial did not contain aspirin. Separation cannot change its reaction identity.";
        }
        else if (Separation == AspirinTrialSeparation.Distillation)
        {
            outcome = AspirinTrialJarOutcome.DistillationNoCrystals;
            key = "room6:isolation";
            observation = analog
                ? "Distillation did not collect crystals of the alternative ester in this jar."
                : "The distillation branch left aspirin-containing residue away from the selected crystal collector; no isolated aspirin crystals entered this jar.";
        }
        else if (Separation == AspirinTrialSeparation.FilterBeforeCooling ||
                 Cooling == AspirinTrialCooling.Bypass)
        {
            outcome = AspirinTrialJarOutcome.NoCrystalsAtFilter;
            key = "room6:isolation";
            observation = "No crystals existed at the filter yet; dissolved material followed the liquid.";
        }
        else if (FilterPaper == AspirinTrialFilterPaper.Undersized)
        {
            outcome = AspirinTrialJarOutcome.FilterGapLoss;
            key = "room6:filter_paper";
            observation = "The paper left a visible gap in the funnel. In this trial model, solid escaped with the liquid, leaving too little usable crude solid in the collector.";
        }
        else if (Outlet == AspirinTrialOutlet.Filtrate)
        {
            outcome = analog ? AspirinTrialJarOutcome.AnalogInFiltrate :
                AspirinTrialJarOutcome.AspirinInFiltrate;
            key = "room6:isolation";
            observation = "Crystals formed, but this jar collected liquid filtrate rather than retained solid.";
        }
        else
        {
            outcome = analog ? AspirinTrialJarOutcome.RetainedAnalogCrystals :
                AspirinTrialJarOutcome.IsolatedAspirinCrystals;
            key = analog ? "room6:partner_propanoic" : string.Empty;
            observation = analog
                ? "Cooling and filtration retained crystals from this trial. Their appearance does not establish aspirin identity."
                : "Cooling formed aspirin crystals; filtration retained wet first-pass solid in this jar. It still needs washing, recrystallization, drying, and a quality check.";
        }
        float recoveredMass = outcome == AspirinTrialJarOutcome.IsolatedAspirinCrystals ||
            outcome == AspirinTrialJarOutcome.RetainedAnalogCrystals ||
            outcome == AspirinTrialJarOutcome.RetainedNonTargetSolid
                ? FedReaction.EstimatedCrudeMassGrams : 0f;
        CurrentJar = new AspirinTrialJar(FedReaction, RouteVersion, SendVersion,
            Cooling, Separation, Outlet, outcome, key, observation,
            IsWaterAdded, AspirinTrialRinse.Unset, recoveredMass);
        reason = "The selected route filled a result jar. Send retained solid to workup, or carry a no-solid result to Mentor.";
        return true;
    }

    public bool TryRinseCrude(AspirinTrialRinse rinse, out string reason)
    {
        if (rinse != AspirinTrialRinse.Cold && rinse != AspirinTrialRinse.Hot)
        { reason = "Choose a cold or hot first rinse at the crude collector."; return false; }
        if (CurrentJar == null || !CurrentJar.HasRetainedCrystals ||
            HeldResult != null || FedPolishingJar != null)
        { reason = "Only the current retained solid at the crude collector can be rinsed."; return false; }
        if (CurrentJar.FirstRinse != AspirinTrialRinse.Unset)
        { reason = "This collected solid has already received its first rinse."; return false; }
        ReplaceCrudeRinse(rinse);
        reason = rinse == AspirinTrialRinse.Cold
            ? "The retained first-pass solid received a brief cold rinse. It remains crude and wet."
            : "A hot first rinse dissolved some retained solid. The remaining material is still crude and wet.";
        return true;
    }

    private void ReplaceCrudeRinse(AspirinTrialRinse rinse)
    {
        AspirinTrialJar prior = CurrentJar;
        SendVersion++;
        float fraction = rinse == AspirinTrialRinse.Cold ? 0.95f :
            rinse == AspirinTrialRinse.Hot ? 0.6f : 1f;
        CurrentJar = new AspirinTrialJar(prior.SourceReaction, prior.RouteVersion,
            SendVersion, prior.Cooling, prior.Separation, prior.Outlet,
            prior.Outcome, prior.MistakeKey, prior.Observation,
            prior.AqueousStepApplied, rinse,
            prior.RecoveredMassGrams * fraction);
        HeldResult = null;
        FedPolishingJar = null;
        InvalidatePolishedSample();
    }

    public bool TryHoldResult(AspirinTrialJar sample, out string reason)
    {
        if (sample == null || !ReferenceEquals(sample, CurrentJar))
        { reason = "That result jar is no longer current."; return false; }
        if (ReferenceEquals(FedPolishingJar, sample))
        { reason = "This first-pass jar is already loaded on the polishing bench."; return false; }
        if (sample.HasRetainedCrystals && sample.FirstRinse == AspirinTrialRinse.Unset)
            ReplaceCrudeRinse(AspirinTrialRinse.Cold);
        ParkHeldArtifact();
        HeldResult = CurrentJar;
        HeldStarterCandidate = AspirinTrialStarter.None;
        HeldStarterCarrier = null;
        HeldDiagnosedCarrier = null;
        HeldReaction = null;
        HeldPolishedSample = null;
        reason = CurrentJar.HasRetainedCrystals
            ? "The cold-rinsed first-pass solid reached the workup intake."
            : "Carry this diagnostic jar to Mentor for a check.";
        return true;
    }

    public bool TryFeedPolishing(out string reason)
    {
        if (CurrentJar == null || !ReferenceEquals(HeldResult, CurrentJar))
        { reason = "Wait for the current first-pass jar at the workup intake."; return false; }
        if (!CurrentJar.HasRetainedCrystals)
        { reason = "This collector has no retained solid. Take it to Mentor for diagnosis."; return false; }
        FedPolishingJar = CurrentJar;
        HeldResult = null;
        Rinse = CurrentJar.FirstRinse;
        Solvent = AspirinTrialSolvent.Unset;
        Recollection = AspirinTrialRecollection.Unset;
        WorkupStage = AspirinTrialWorkupStage.FirstPass;
        IsWorkupCarried = true;
        IsWorkupParkedAtFeed = false;
        EthanolPortions = 0;
        SelectedRinseWater = AspirinTrialRinse.Unset;
        HasFilledWashBottle = false;
        IsWorkupWaterAdded = false;
        WorkupVersion++;
        InvalidatePolishedSample();
        reason = "The crude first-pass solid is on the connected bench. Start at the warm-ethanol bath.";
        return true;
    }

    public bool TryAddWarmEthanolPortion(out string reason)
    {
        if (!CanWorkup(AspirinTrialWorkupAction.AddWarmEthanolPortion,
                out reason)) return false;
        EthanolPortions++;
        Solvent = EthanolPortions < 2 ? AspirinTrialSolvent.Skip :
            EthanolPortions == 2 ? AspirinTrialSolvent.ModestWarm :
            AspirinTrialSolvent.ExcessWarm;
        WorkupStage = AspirinTrialWorkupStage.Dissolved;
        WorkupVersion++;
        reason = EthanolPortions == 1
            ? "One warm-ethanol portion left visible grains in the vessel. Add a little more before cooling."
            : EthanolPortions == 2
                ? "The grains disappeared: this is the first clear solution. Move it to the water and cooling tray."
                : "An extra portion was added after the solution cleared. More product may remain dissolved and reduce the recovered amount.";
        return true;
    }

    public bool TryReturnToCooling(out string reason)
    {
        if (FedPolishingJar == null || !ReferenceEquals(FedPolishingJar, CurrentJar) ||
            WorkupStage != AspirinTrialWorkupStage.RemovedEarly || !IsWorkupCarried)
        { reason = "Only a vessel removed early can return to the cooling tray before filtration."; return false; }
        IsWorkupCarried = false;
        WorkupStage = AspirinTrialWorkupStage.Cooling;
        WorkupVersion++;
        reason = "The still-clear vessel is back on the cooling tray. Wait for crystals to re-form.";
        return true;
    }

    public bool TrySelectRinseWater(AspirinTrialRinse source, out string reason)
    {
        if (source != AspirinTrialRinse.Cold && source != AspirinTrialRinse.Hot)
        { reason = "Fill the wash bottle from ice-cold or hot water."; return false; }
        if (WorkupStage != AspirinTrialWorkupStage.Filtered ||
            CurrentPolishedSample == null ||
            CurrentPolishedSample.Outcome == AspirinTrialPolishOutcome.NoCrystals)
        { reason = "Collect wet crystals on the suction filter before filling a rinse bottle."; return false; }
        SelectedRinseWater = source;
        HasFilledWashBottle = true;
        WorkupVersion++;
        reason = source == AspirinTrialRinse.Cold
            ? "The wash bottle is filled with ice-cold water. Apply it at the filter."
            : "The wash bottle is filled with hot water. Applying it may dissolve and lose some product.";
        return true;
    }

    public bool TryApplySelectedRinse(out string reason)
    {
        if (!HasFilledWashBottle ||
            (SelectedRinseWater != AspirinTrialRinse.Cold &&
             SelectedRinseWater != AspirinTrialRinse.Hot))
        { reason = "Choose a rinse-water source and fill the wash bottle first."; return false; }
        AspirinTrialWorkupAction action = SelectedRinseWater == AspirinTrialRinse.Cold
            ? AspirinTrialWorkupAction.FinalWashCold
            : AspirinTrialWorkupAction.FinalWashHot;
        if (!TryWorkup(action, out reason)) return false;
        HasFilledWashBottle = false;
        return true;
    }

    public bool CanWorkup(AspirinTrialWorkupAction action, out string reason)
    {
        if (action == AspirinTrialWorkupAction.Restart)
        {
            bool loaded = CurrentJar != null &&
                ReferenceEquals(FedPolishingJar, CurrentJar);
            reason = loaded ? string.Empty :
                "Feed the current first-pass jar before restarting this workup.";
            return loaded;
        }
        if (FedPolishingJar == null || !ReferenceEquals(FedPolishingJar, CurrentJar))
        { reason = "Carry the current first-pass jar to the workup feed first."; return false; }
        bool ready;
        switch (action)
        {
            case AspirinTrialWorkupAction.PickUp:
                ready = IsWorkupParkedAtFeed && !IsWorkupCarried &&
                    WorkupStage != AspirinTrialWorkupStage.Cooling &&
                    WorkupStage != AspirinTrialWorkupStage.Filtered &&
                    WorkupStage != AspirinTrialWorkupStage.Dry;
                reason = ready ? string.Empty : "The vessel is already carried or is still on the cooling tray.";
                return ready;
            case AspirinTrialWorkupAction.RinseCold:
            case AspirinTrialWorkupAction.RinseHot:
                reason = "Apply the first rinse at Station 4's crude collector.";
                return false;
            case AspirinTrialWorkupAction.AddWarmEthanolPortion:
                ready = IsWorkupCarried && EthanolPortions < 3 &&
                    (WorkupStage == AspirinTrialWorkupStage.FirstPass ||
                     WorkupStage == AspirinTrialWorkupStage.Dissolved);
                reason = ready ? string.Empty : EthanolPortions >= 3
                    ? "This vessel already has excess warm ethanol. Move it to the cooling tray."
                    : "Bring the current crude vessel to the warm-ethanol bath.";
                return ready;
            case AspirinTrialWorkupAction.SelectColdRinseWater:
            case AspirinTrialWorkupAction.SelectHotRinseWater:
                ready = WorkupStage == AspirinTrialWorkupStage.Filtered &&
                    CurrentPolishedSample != null &&
                    CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals;
                reason = ready ? string.Empty :
                    "Filter re-formed crystals before filling the final wash bottle.";
                return ready;
            case AspirinTrialWorkupAction.DissolveModest:
            case AspirinTrialWorkupAction.DissolveExcess:
                ready = IsWorkupCarried && (WorkupStage == AspirinTrialWorkupStage.FirstPass ||
                    WorkupStage == AspirinTrialWorkupStage.Rinsed);
                reason = ready ? string.Empty : "Carry solid material to the warm-solvent bench.";
                return ready;
            case AspirinTrialWorkupAction.PlaceCooling:
                ready = IsWorkupCarried && (WorkupStage == AspirinTrialWorkupStage.FirstPass ||
                    WorkupStage == AspirinTrialWorkupStage.Rinsed ||
                    WorkupStage == AspirinTrialWorkupStage.Dissolved ||
                    WorkupStage == AspirinTrialWorkupStage.RemovedEarly);
                reason = ready ? string.Empty : "Carry the current vessel to the cooling tray.";
                return ready;
            case AspirinTrialWorkupAction.TakeCooling:
                ready = !IsWorkupCarried && (WorkupStage == AspirinTrialWorkupStage.Cooling ||
                    WorkupStage == AspirinTrialWorkupStage.Cooled);
                reason = ready ? string.Empty : "Place a vessel on this tray before taking it.";
                return ready;
            case AspirinTrialWorkupAction.Filter:
                ready = IsWorkupCarried && (WorkupStage == AspirinTrialWorkupStage.FirstPass ||
                    WorkupStage == AspirinTrialWorkupStage.Rinsed ||
                    WorkupStage == AspirinTrialWorkupStage.Dissolved ||
                    WorkupStage == AspirinTrialWorkupStage.RemovedEarly ||
                    WorkupStage == AspirinTrialWorkupStage.Cooled);
                reason = ready ? string.Empty : "Carry the current vessel to the filter stand.";
                return ready;
            case AspirinTrialWorkupAction.Dry:
                ready = (WorkupStage == AspirinTrialWorkupStage.Filtered ||
                    WorkupStage == AspirinTrialWorkupStage.WashedWet) &&
                    CurrentPolishedSample != null &&
                    CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals;
                reason = ready ? string.Empty : "Retain wet crystals on the suction filter before drying.";
                return ready;
            case AspirinTrialWorkupAction.FinalWashCold:
            case AspirinTrialWorkupAction.FinalWashHot:
                ready = WorkupStage == AspirinTrialWorkupStage.Filtered &&
                    CurrentPolishedSample != null &&
                    CurrentPolishedSample.Outcome != AspirinTrialPolishOutcome.NoCrystals;
                reason = ready ? string.Empty :
                    "Retain wet second-pass crystals on the filter before the final wash.";
                return ready;
            default:
                reason = "This workup operation is unavailable.";
                return false;
        }
    }

    public bool TryWorkup(AspirinTrialWorkupAction action, out string reason)
    {
        if (!CanWorkup(action, out reason)) return false;
        switch (action)
        {
            case AspirinTrialWorkupAction.Restart:
                return TryRestartWorkup(out reason);
            case AspirinTrialWorkupAction.PickUp:
                ParkHeldArtifact();
                HeldStarterCandidate = AspirinTrialStarter.None;
                IsWorkupCarried = true;
                IsWorkupParkedAtFeed = false;
                reason = "The current workup vessel is back in hand.";
                return true;
            case AspirinTrialWorkupAction.RinseCold:
            case AspirinTrialWorkupAction.RinseHot:
                reason = "Apply the first rinse at Station 4's crude collector.";
                return false;
            case AspirinTrialWorkupAction.AddWarmEthanolPortion:
                return TryAddWarmEthanolPortion(out reason);
            case AspirinTrialWorkupAction.SelectColdRinseWater:
                return TrySelectRinseWater(AspirinTrialRinse.Cold, out reason);
            case AspirinTrialWorkupAction.SelectHotRinseWater:
                return TrySelectRinseWater(AspirinTrialRinse.Hot, out reason);
            case AspirinTrialWorkupAction.DissolveModest:
            case AspirinTrialWorkupAction.DissolveExcess:
                Solvent = action == AspirinTrialWorkupAction.DissolveModest
                    ? AspirinTrialSolvent.ModestWarm : AspirinTrialSolvent.ExcessWarm;
                WorkupStage = AspirinTrialWorkupStage.Dissolved;
                reason = "The solid has dissolved in warm solvent. Carry the solution to the cooling tray.";
                return true;
            case AspirinTrialWorkupAction.PlaceCooling:
                if (WorkupStage == AspirinTrialWorkupStage.RemovedEarly)
                    return TryReturnToCooling(out reason);
                IsWorkupCarried = false;
                IsWorkupParkedAtFeed = false;
                IsWorkupWaterAdded = true;
                WorkupStage = AspirinTrialWorkupStage.Cooling;
                workupCoolingRemaining = WorkupCoolingSeconds;
                WorkupVersion++;
                reason = Solvent == AspirinTrialSolvent.Unset
                    ? "The vessel is cooling, though no warm dissolution was performed."
                    : "The warm solution is cooling in the tray. Return when crystals have formed.";
                return true;
            case AspirinTrialWorkupAction.TakeCooling:
                IsWorkupCarried = true;
                IsWorkupParkedAtFeed = false;
                WorkupStage = WorkupStage == AspirinTrialWorkupStage.Cooled
                    ? AspirinTrialWorkupStage.Cooled : AspirinTrialWorkupStage.RemovedEarly;
                WorkupVersion++;
                reason = WorkupStage == AspirinTrialWorkupStage.Cooled
                    ? "The cooled vessel is in hand. Carry it to the filter stand."
                    : "The vessel is in hand before cooling finished; the liquid is still clear.";
                return true;
            case AspirinTrialWorkupAction.Filter:
                if (Solvent == AspirinTrialSolvent.Unset) Solvent = AspirinTrialSolvent.Skip;
                Recollection = Solvent != AspirinTrialSolvent.Skip &&
                    WorkupStage != AspirinTrialWorkupStage.Cooled
                    ? AspirinTrialRecollection.FilterWhileWarm
                    : AspirinTrialRecollection.CoolThenFilter;
                if (!TryPolish(out reason)) return false;
                WorkupStage = AspirinTrialWorkupStage.Filtered;
                IsWorkupCarried = false;
                IsWorkupParkedAtFeed = false;
                reason = CurrentPolishedSample.Outcome == AspirinTrialPolishOutcome.NoCrystals
                    ? "The retained-solid collector looks nearly empty. You can carry it to Mentor for an explanation."
                    : "A wet second-pass solid remains on the filter. Apply a final cold wash there, then dry it.";
                return true;
            case AspirinTrialWorkupAction.FinalWashCold:
            case AspirinTrialWorkupAction.FinalWashHot:
                AspirinTrialPolishedSample beforeWash = CurrentPolishedSample;
                AspirinTrialRinse wash = action == AspirinTrialWorkupAction.FinalWashCold
                    ? AspirinTrialRinse.Cold : AspirinTrialRinse.Hot;
                float fraction = wash == AspirinTrialRinse.Cold ? 0.95f : 0.55f;
                AspirinTrialPolishOutcome washedOutcome = wash == AspirinTrialRinse.Hot &&
                    beforeWash.Outcome == AspirinTrialPolishOutcome.CleanCrystals
                        ? AspirinTrialPolishOutcome.LowYield : beforeWash.Outcome;
                CurrentPolishedSample = new AspirinTrialPolishedSample(beforeWash.SourceJar,
                    beforeWash.PolishVersion, beforeWash.RunVersion,
                    beforeWash.Rinse, beforeWash.Solvent, beforeWash.Recollection,
                    washedOutcome, false,
                    wash == AspirinTrialRinse.Hot && string.IsNullOrEmpty(beforeWash.MistakeKey)
                        ? "room6:polish_final_wash" : beforeWash.MistakeKey,
                    beforeWash.Observation + (wash == AspirinTrialRinse.Cold
                        ? " A brief cold final wash removed soluble residue."
                        : " A hot final wash dissolved and lost some product."),
                    wash, beforeWash.RecoveredMassGrams * fraction);
                // The wet solid stays on the suction filter for its wash and
                // drying steps; there is no intermediate carry requirement.
                HeldPolishedSample = null;
                CurrentQuality = null;
                WorkupStage = AspirinTrialWorkupStage.WashedWet;
                WorkupVersion++;
                reason = wash == AspirinTrialRinse.Cold
                    ? "The wet crystals received a brief cold final wash. Dry them next."
                    : "The hot final wash lost some product. Dry the remaining wet crystals.";
                return true;
            case AspirinTrialWorkupAction.Dry:
                if (!TryDry(out reason)) return false;
                WorkupStage = AspirinTrialWorkupStage.Dry;
                return true;
            default:
                reason = "This workup operation is unavailable.";
                return false;
        }
    }

    public void TickWorkupCooling(float seconds)
    {
        if (seconds <= 0f || WorkupStage != AspirinTrialWorkupStage.Cooling ||
            FedPolishingJar == null || !ReferenceEquals(FedPolishingJar, CurrentJar)) return;
        workupCoolingRemaining -= seconds;
        if (workupCoolingRemaining > 0f) return;
        workupCoolingRemaining = 0f;
        WorkupStage = AspirinTrialWorkupStage.Cooled;
        WorkupVersion++;
    }

    public bool TryRestartWorkup(out string reason)
    {
        if (CurrentJar == null || !ReferenceEquals(FedPolishingJar, CurrentJar))
        { reason = "Feed the current first-pass jar before restarting this workup."; return false; }
        PolishVersion++;
        WorkupVersion++;
        Rinse = CurrentJar.FirstRinse;
        Solvent = AspirinTrialSolvent.Unset;
        Recollection = AspirinTrialRecollection.Unset;
        workupCoolingRemaining = 0f;
        ParkHeldArtifact();
        HeldStarterCandidate = AspirinTrialStarter.None;
        FedPolishingJar = CurrentJar;
        WorkupStage = AspirinTrialWorkupStage.FirstPass;
        IsWorkupCarried = true;
        IsWorkupParkedAtFeed = false;
        EthanolPortions = 0;
        SelectedRinseWater = AspirinTrialRinse.Unset;
        HasFilledWashBottle = false;
        IsWorkupWaterAdded = false;
        InvalidatePolishedSample();
        reason = "The current crude first-pass jar is ready for another recrystallization workup.";
        return true;
    }

    public bool TryPolish(out string reason)
    {
        if (FedPolishingJar == null || !ReferenceEquals(FedPolishingJar, CurrentJar))
        { reason = "Feed the current first-pass jar into the polishing bench."; return false; }
        if (!FedPolishingJar.HasRetainedCrystals)
        { reason = "This collector has no retained solid to recrystallize."; return false; }
        if (Solvent == AspirinTrialSolvent.Unset)
        { reason = "Choose a warm solvent amount before running the polishing bench."; return false; }
        if (Recollection == AspirinTrialRecollection.Unset)
        { reason = "Choose when to collect the solid before running the polishing bench."; return false; }

        PolishRunVersion++;
        InvalidatePolishedSample();
        AspirinTrialPolishOutcome outcome;
        string key;
        string observation;
        AspirinTrialRinse firstRinse = FedPolishingJar.FirstRinse;
        if (FedPolishingJar.SourceReaction.ProductIdentity == AspirinTrialProductIdentity.OtherNonTarget)
        {
            outcome = AspirinTrialPolishOutcome.NonTarget;
            key = FedPolishingJar.SourceReaction.MistakeKey;
            observation = "The starting batch was not identified as aspirin. Polishing cannot change its identity.";
        }
        else if (Recollection == AspirinTrialRecollection.FilterWhileWarm)
        {
            outcome = AspirinTrialPolishOutcome.NoCrystals;
            key = "room6:polish_recollect";
            observation = "The sample was collected before reformed crystals were available; the desired solid stayed with the liquid.";
        }
        else if (firstRinse == AspirinTrialRinse.Skip ||
                 Solvent == AspirinTrialSolvent.Skip)
        {
            outcome = AspirinTrialPolishOutcome.BroadRange;
            key = firstRinse == AspirinTrialRinse.Skip
                ? "room6:crude_rinse" : "room6:polish_solvent";
            observation = "The batch was collected without the full first wash or warm recrystallization. Residual material may remain.";
        }
        else if (firstRinse == AspirinTrialRinse.Hot ||
                 Solvent == AspirinTrialSolvent.ExcessWarm)
        {
            outcome = AspirinTrialPolishOutcome.LowYield;
            key = firstRinse == AspirinTrialRinse.Hot
                ? "room6:crude_rinse" : "room6:polish_solvent";
            observation = "Some product dissolved and was lost with the liquid. The remaining crystals may be clean, but the yield is low.";
        }
        else
        {
            outcome = AspirinTrialPolishOutcome.CleanCrystals;
            key = string.Empty;
            observation = "The first cold rinse reduced soluble residue. Modest warm solvent dissolved the crude solid; cooling reformed crystals for filtration. Apply a final wash and dry the collected solid.";
        }
        float solventRecovery = Solvent == AspirinTrialSolvent.ExcessWarm ? 0.5f :
            Solvent == AspirinTrialSolvent.ModestWarm ? 0.82f : 0.95f;
        float recoveredMass = outcome == AspirinTrialPolishOutcome.NoCrystals
            ? 0f : FedPolishingJar.RecoveredMassGrams * solventRecovery;
        CurrentPolishedSample = new AspirinTrialPolishedSample(FedPolishingJar,
            PolishVersion, PolishRunVersion, firstRinse, Solvent, Recollection,
            outcome, false, key, observation,
            AspirinTrialRinse.Unset, recoveredMass);
        WorkupVersion++;
        WorkupStage = AspirinTrialWorkupStage.Filtered;
        IsWorkupCarried = false;
        IsWorkupParkedAtFeed = false;
        reason = observation;
        return true;
    }

    public bool TryDry(out string reason)
    {
        AspirinTrialPolishedSample sample = CurrentPolishedSample;
        if (sample == null)
        { reason = "Run the polishing bench before using the drying rack."; return false; }
        if (sample.Outcome == AspirinTrialPolishOutcome.NoCrystals)
        { reason = "No collected crystals are available to dry. Cool before filtering."; return false; }
        if (sample.IsDry)
        { reason = "This sample is already dry. Take it from the output shelf to Mentor."; return false; }
        if (WorkupStage != AspirinTrialWorkupStage.Filtered &&
            WorkupStage != AspirinTrialWorkupStage.WashedWet)
        { reason = "Retain the wet solid on the suction filter before drying."; return false; }
        bool skippedFinalWash = sample.FinalWash == AspirinTrialRinse.Unset;
        AspirinTrialPolishOutcome outcome = skippedFinalWash &&
            (sample.Outcome == AspirinTrialPolishOutcome.CleanCrystals ||
             sample.Outcome == AspirinTrialPolishOutcome.LowYield)
                ? AspirinTrialPolishOutcome.BroadRange : sample.Outcome;
        string key = skippedFinalWash &&
            (sample.Outcome == AspirinTrialPolishOutcome.CleanCrystals ||
             sample.Outcome == AspirinTrialPolishOutcome.LowYield)
                ? "room6:polish_final_wash" : sample.MistakeKey;
        CurrentPolishedSample = new AspirinTrialPolishedSample(sample.SourceJar,
            sample.PolishVersion, sample.RunVersion, sample.Rinse, sample.Solvent,
            sample.Recollection, outcome, true, key,
            sample.Observation + (skippedFinalWash
                ? " The final wash was skipped; soluble residue may remain."
                : " The collected solid is now dry."),
            skippedFinalWash ? AspirinTrialRinse.Skip : sample.FinalWash,
            sample.RecoveredMassGrams);
        HeldPolishedSample = null;
        CurrentQuality = null;
        WorkupStage = AspirinTrialWorkupStage.Dry;
        WorkupVersion++;
        reason = "The current collected solid is dry. Take it from the output shelf for Mentor's check.";
        return true;
    }

    public bool TryInspectQuality(out string reason)
    {
        AspirinTrialPolishedSample sample = CurrentPolishedSample;
        if (sample == null)
        { reason = "Produce a polished sample before checking its melting range."; return false; }
        if (!sample.IsDry)
        { reason = "The sample must be dry for a meaningful melting-range check."; return false; }
        if (!ReferenceEquals(HeldPolishedSample, sample))
        { reason = "Take the current dry sample from its shelf to Mentor's table."; return false; }
        if (sample.RecoveredMassGrams < MinimumReviewMassGrams)
        { reason = "Too little dry material remains for the modeled melting-range check."; return false; }
        bool narrow = sample.Outcome == AspirinTrialPolishOutcome.CleanCrystals ||
            sample.Outcome == AspirinTrialPolishOutcome.LowYield;
        bool analog = sample.SourceJar.SourceReaction.ProductIdentity ==
            AspirinTrialProductIdentity.OPropionylSalicylicAcid;
        bool supportive = narrow &&
            sample.SourceJar.SourceReaction.ContainsAspirin &&
            !sample.SourceJar.SourceReaction.IsReagentLimited &&
            sample.SourceJar.SourceReaction.Exposure == ModeledWarmExposure.Controlled;
        AspirinTrialQualityPattern pattern = narrow && analog
            ? AspirinTrialQualityPattern.NarrowShifted :
            narrow && sample.SourceJar.SourceReaction.ContainsAspirin &&
            sample.SourceJar.SourceReaction.Exposure == ModeledWarmExposure.Controlled
                ? AspirinTrialQualityPattern.NearAspirinReference :
                AspirinTrialQualityPattern.BroadOrDepressed;
        reason = pattern == AspirinTrialQualityPattern.NearAspirinReference && supportive
            ? "The dry sample has a narrow range near the aspirin reference. This supports identity and improved purity, not medical approval."
            : pattern == AspirinTrialQualityPattern.NearAspirinReference
                ? "The remaining dry sample is narrow near the aspirin reference, but the hot rinse or excess solvent cost product. Revisit the workup for a better research specimen."
            : pattern == AspirinTrialQualityPattern.NarrowShifted
                ? "The dry crystals have a narrow range, but it is shifted from the aspirin reference. A clean-looking solid may be a different ester."
                : "The range is broad or depressed. Recheck the workup and the starting reaction.";
        CurrentQuality = new AspirinTrialQualityObservation(sample, supportive, pattern, reason);
        return true;
    }

    public bool TryHoldPolished(AspirinTrialPolishedSample sample, out string reason)
    {
        if (sample == null || !ReferenceEquals(sample, CurrentPolishedSample))
        { reason = "That polished sample is no longer current."; return false; }
        ParkHeldArtifact();
        HeldPolishedSample = sample;
        HeldStarterCandidate = AspirinTrialStarter.None;
        HeldStarterCarrier = null;
        HeldDiagnosedCarrier = null;
        HeldResult = null;
        HeldReaction = null;
        reason = sample.Outcome == AspirinTrialPolishOutcome.NoCrystals
            ? "Carry this empty collector to Mentor for feedback, or use RETRY JAR at the workup bench." :
            sample.IsDry
            ? "Carry the current dry sample to Mentor's table for her check."
            : "This sample is still wet; use the drying rack before Mentor's check.";
        return true;
    }

    public void HandAcceptedSampleToMentor(AspirinTrialPolishedSample sample)
    {
        if (sample != null && ReferenceEquals(HeldPolishedSample, sample) &&
            ReferenceEquals(CurrentPolishedSample, sample))
        {
            sampleAcceptedByMentor = sample;
            HeldPolishedSample = null;
        }
    }

    public AspirinTrialReview Review()
    {
        AspirinTrialPolishedSample polished = HeldPolishedSample;
        AspirinTrialJar jar = polished?.SourceJar ?? HeldResult;
        AspirinTrialReaction source = jar?.SourceReaction ?? HeldReaction;
        AspirinTrialQualityObservation quality = CurrentQuality;
        if (source == null ||
            (jar == null && !ReferenceEquals(source, CurrentReaction)) ||
            (jar != null && !ReferenceEquals(jar, CurrentJar)) ||
            (polished != null && !ReferenceEquals(polished, CurrentPolishedSample)))
            return NewReview(AspirinTrialReviewStatus.MissingSample, null,
                null, null, null, string.Empty,
                "Bring the current sample to Mentor.");
        if (!source.ContainsAspirin)
            return NewReview(AspirinTrialReviewStatus.WrongReaction, source, jar,
                polished, quality,
                source.MistakeKey, source.ProductIdentity == AspirinTrialProductIdentity.OPropionylSalicylicAcid
                    ? quality?.Pattern == AspirinTrialQualityPattern.NarrowShifted
                        ? "The narrow but shifted range fits a different ester. Propanoic anhydride supplied the wrong acyl fragment; purification cannot turn it into aspirin."
                        : "Propanoic anhydride supplied a different acyl fragment. This batch is an alternative ester, not aspirin."
                    : "This trial did not establish aspirin; purification cannot change its identity.");
        if (source.IsReagentLimited)
            return NewReview(AspirinTrialReviewStatus.ReagentLimited, source, jar,
                polished, quality, "room6:reagent_limited",
                "Measured ethanoic anhydride was below one equivalent for the charged salicylic acid. Some starter may remain; repeat the reaction with enough reagent for this batch size.");
        if (source.Exposure == ModeledWarmExposure.Short)
            return NewReview(AspirinTrialReviewStatus.IncompleteWarm, source, jar,
                polished, quality, "room6:short_warm",
                "The bath was stopped too early. The aspirin-containing batch may retain starting material; repeat with a controlled warm interval.");
        if (source.Exposure == ModeledWarmExposure.Prolonged)
            return NewReview(AspirinTrialReviewStatus.ProlongedWarm, source, jar,
                polished, quality, "room6:prolonged_warm",
                "The bath stayed warm too long. This trial does not document a controlled aspirin research sample; repeat with a timely stop.");
        if (jar == null || !jar.IsolatedAspirinCrystals)
            return NewReview(AspirinTrialReviewStatus.WrongIsolation, source, jar,
                polished, quality,
                jar?.Outcome == AspirinTrialJarOutcome.FilterGapLoss
                    ? "room6:filter_paper" : "room6:isolation",
                jar?.Observation ?? "This is still a crude reaction vial; isolate the crystals first.");
        if (polished == null)
            return NewReview(AspirinTrialReviewStatus.MissingPolish, source, jar,
                null, null, "room6:polish_missing",
                "These are first-pass crystals. Rinse, recrystallize, and dry them before the final review.");
        if (polished.Outcome != AspirinTrialPolishOutcome.CleanCrystals &&
            polished.Outcome != AspirinTrialPolishOutcome.LowYield)
            return NewReview(AspirinTrialReviewStatus.WrongPolish, source, jar,
                polished, quality, polished.MistakeKey, polished.Observation);
        if (!polished.IsDry)
            return NewReview(AspirinTrialReviewStatus.WetSample, source, jar,
                polished, null, "room6:polish_wet",
                "This polished sample is still wet. Dry it before checking its melting range.");
        if (polished.RecoveredMassGrams < MinimumReviewMassGrams)
            return NewReview(AspirinTrialReviewStatus.InsufficientSample, source, jar,
                polished, null, "room6:insufficient_sample",
                $"Only {polished.RecoveredMassGrams:0.00} g of dry solid remains; this teaching-lab check needs at least {MinimumReviewMassGrams:0.00} g. This is a quantity shortfall, not proof of impurity.");
        if (quality == null || !ReferenceEquals(quality.SourceSample, polished))
            return NewReview(AspirinTrialReviewStatus.MissingQuality, source, jar,
                polished, null, "room6:quality",
                "Bring the current dry sample to Mentor for a melting-range comparison.");
        if (!quality.Supportive)
            return NewReview(AspirinTrialReviewStatus.WrongQuality, source, jar,
                polished, quality, "room6:quality", quality.Observation);
        string caution = !source.IsFlaskDry
            ? " The flask was visibly wet, which may have consumed some anhydride."
            : string.Empty;
        if (polished.Outcome == AspirinTrialPolishOutcome.LowYield)
            caution += " Some material was lost during washing or recrystallization, but enough clean sample remains for this comparison.";
        if (Math.Abs(source.StarterMassGrams - 1f) > 0.05f ||
            Math.Abs(source.PartnerVolumeMl - 2f) > 0.1f ||
            source.CatalystDropCount != 5)
            caution += " The measured charge or dose differed from the posted reference and was recorded for this batch.";
        return NewReview(AspirinTrialReviewStatus.Accepted, source, jar,
            polished, quality, string.Empty,
            "The chain supports a better purified, dry aspirin research specimen with a supportive basic quality observation. Further assessment is still required." + caution);
    }

    public void ResetRig()
    {
        Starter = AspirinTrialStarter.None;
        HeldStarterCandidate = AspirinTrialStarter.None;
        ClearStarterHandoffs();
        Partner = AspirinTrialPartner.None;
        Catalyst = AspirinTrialCatalyst.None;
        ChargedCatalyst = AspirinTrialCatalyst.None;
        BathPlaced = false;
        VesselPlaced = false;
        HeaterDocked = false;
        InvalidateInput();
    }

    public void ResetRoute()
    {
        Cooling = AspirinTrialCooling.Unset;
        Separation = AspirinTrialSeparation.Unset;
        Outlet = AspirinTrialOutlet.Unset;
        FilterPaper = AspirinTrialFilterPaper.Unset;
        VacuumConnected = false;
        InvalidateRoute();
    }

    private void InvalidateInput()
    {
        InputVersion++;
        warmCycle.Reset();
        InvalidateReaction();
    }
    private void ClearStarterHandoffs()
    {
        SelectionVersion++;
        CurrentStarterCarrier = null;
        HeldStarterCarrier = null;
        FedAnalyzerCarrier = null;
        HeldDiagnosedCarrier = null;
        LoadedSynthesisCarrier = null;
        CurrentDiagnosis = null;
        SiteChoice = AspirinTrialSiteChoice.Unset;
        ClearPreparation();
    }
    private void ClearPreparation()
    {
        PreparationVersion++;
        ReceivedPreparationCarrier = null;
        CurrentPreparedCharge = null;
        HeldPreparedCharge = null;
        LoadedSynthesisCharge = null;
        LoadedSynthesisCarrier = null;
        PreparationMassGrams = 0f;
        IsPreparationBalanceTared = false;
        IsPreparationFlaskDry = true;
        MeasuredPartnerVolumeMl = 0f;
        PouredPartnerVolumeMl = 0f;
        CatalystDropCount = 0;
        ChargedCatalyst = AspirinTrialCatalyst.None;
    }
    private void InvalidateReaction()
    {
        CurrentReaction = null;
        FedReaction = null;
        HeldReaction = null;
        IsWaterAdded = false;
        FilterPaper = AspirinTrialFilterPaper.Unset;
        VacuumConnected = false;
        InvalidateResult();
    }
    private void InvalidateRoute()
    {
        RouteVersion++;
        InvalidateResult();
    }
    private void InvalidateResult()
    {
        CurrentJar = null;
        HeldResult = null;
        FedPolishingJar = null;
        WorkupStage = AspirinTrialWorkupStage.Unloaded;
        IsWorkupCarried = false;
        IsWorkupParkedAtFeed = false;
        workupCoolingRemaining = 0f;
        EthanolPortions = 0;
        SelectedRinseWater = AspirinTrialRinse.Unset;
        HasFilledWashBottle = false;
        IsWorkupWaterAdded = false;
        WorkupVersion++;
        InvalidatePolishedSample();
    }
    private void InvalidatePolish()
    {
        PolishVersion++;
        WorkupStage = FedPolishingJar == null ? AspirinTrialWorkupStage.Unloaded
            : AspirinTrialWorkupStage.FirstPass;
        IsWorkupCarried = FedPolishingJar != null;
        IsWorkupParkedAtFeed = false;
        EthanolPortions = 0;
        SelectedRinseWater = AspirinTrialRinse.Unset;
        HasFilledWashBottle = false;
        IsWorkupWaterAdded = false;
        WorkupVersion++;
        InvalidatePolishedSample();
    }
    private void InvalidatePolishedSample()
    {
        CurrentPolishedSample = null;
        HeldPolishedSample = null;
        sampleAcceptedByMentor = null;
        CurrentQuality = null;
    }
    private void ParkHeldArtifact()
    {
        if (IsWorkupCarried) IsWorkupParkedAtFeed = true;
        IsWorkupCarried = false;
        HeldStarterCarrier = null;
        HeldDiagnosedCarrier = null;
        HeldPreparedCharge = null;
        HeldReaction = null;
        HeldResult = null;
        HeldPolishedSample = null;
    }
    private static AspirinTrialReview NewReview(AspirinTrialReviewStatus status,
        AspirinTrialReaction source, AspirinTrialJar jar,
        AspirinTrialPolishedSample polished, AspirinTrialQualityObservation quality,
        string key, string observation) =>
        new AspirinTrialReview(status, source, jar, polished, quality,
            key, observation);
}
