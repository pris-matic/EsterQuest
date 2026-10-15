using System;
using System.Collections.Generic;

public enum PurificationOutcome
{
    AspirinIsolated, NoCrystalsAtFilter, UnseparatedSlurry, UnseparatedLiquid,
    FiltrateCollected, MixedProductCollected, ThreeFractionsRouted, StrongBaseFirst, WeakBaseTwice,
    WrongFractionLabels, FilterRetainsNothing, DistillationLeavesMixedResidue
}

public enum PurificationPhase
{
    DissolvedLiquid, CrystalSlurry, RetainedSolid, Filtrate, Aqueous, Organic,
    MixedResidue
}

[Flags]
public enum PurificationComponent
{
    None = 0, Aspirin = 1, SolubleImpurity = 2,
    BenzoicAcid = 4, Phenol = 8, Methylbenzene = 16,
    Benzoate = 32, Phenoxide = 64
}

public enum PurificationStation
{
    Cooling, Filtering, DirectReceiver, ExtractionPass1, ExtractionPass2,
    DiagnosticFilter, Distillation
}

public struct PurificationStream
{
    public readonly PurificationPortId Outlet;
    public readonly PurificationPortId Destination;
    public readonly PurificationPhase Phase;
    public readonly PurificationComponent Components;

    public PurificationStream(PurificationPortId outlet, PurificationPortId destination,
        PurificationPhase phase, PurificationComponent components)
    {
        Outlet = outlet;
        Destination = destination;
        Phase = phase;
        Components = components;
    }
}

public class PurificationStep
{
    public PurificationStation Station { get; private set; }
    public IReadOnlyList<PurificationStream> StreamsAfterStep { get; private set; }
    public string Caption { get; private set; }

    public PurificationStep(PurificationStation station, IReadOnlyList<PurificationStream> streamsAfterStep,
        string caption)
    {
        Station = station;
        StreamsAfterStep = new List<PurificationStream>(streamsAfterStep).AsReadOnly();
        Caption = caption;
    }
}

public class PurificationChainResult
{
    public bool Success { get; private set; }
    public PurificationOutcome Outcome { get; private set; }
    public IReadOnlyList<PurificationStream> Streams { get; private set; }
    public IReadOnlyList<PurificationStep> Steps { get; private set; }
    public string Feedback { get; private set; }

    public PurificationChainResult(bool success, PurificationOutcome outcome,
        IReadOnlyList<PurificationStream> streams, IReadOnlyList<PurificationStep> steps, string feedback)
    {
        Success = success;
        Outcome = outcome;
        Streams = new List<PurificationStream>(streams).AsReadOnly();
        Steps = new List<PurificationStep>(steps).AsReadOnly();
        Feedback = feedback;
    }
}
