using System;

public enum AspirinFeedChoice { Unset, Cool, Filter, Direct }
public enum AspirinCoolChoice { Unset, Filter, Direct }
public enum AspirinFilterChoice { Unset, SolidToProduct, FiltrateToProduct, FiltrateToCool }
public enum FractionJarChoice { Unset, A, B, C }
public enum PurificationConveyorControlId
{
    Feed, CoolOutlet, FilterOutlet, Wash1, Wash2,
    FirstAqueous, SecondAqueous, FinalOrganic
}

public sealed class PurificationConveyorChoices
{
    public PurificationChainStage Stage { get; }
    public AspirinFeedChoice Feed { get; private set; }
    public AspirinCoolChoice CoolOutlet { get; private set; }
    public AspirinFilterChoice FilterOutlet { get; private set; }
    public FractionJarChoice FirstAqueous { get; private set; }
    public FractionJarChoice SecondAqueous { get; private set; }
    public FractionJarChoice FinalOrganic { get; private set; }

    public PurificationConveyorChoices(PurificationChainStage stage)
    {
        Stage = stage;
        Reset();
    }

    public void SetFeed(AspirinFeedChoice value)
    {
        RequireStage(PurificationChainStage.AspirinIsolation);
        Feed = value;
        if (value != AspirinFeedChoice.Filter &&
            FilterOutlet == AspirinFilterChoice.FiltrateToCool)
            FilterOutlet = AspirinFilterChoice.Unset;
    }

    public void SetCoolOutlet(AspirinCoolChoice value)
    {
        RequireStage(PurificationChainStage.AspirinIsolation);
        CoolOutlet = value;
    }

    public void SetFilterOutlet(AspirinFilterChoice value)
    {
        RequireStage(PurificationChainStage.AspirinIsolation);
        FilterOutlet = value;
    }

    public void SetFractionJar(PurificationPortId output, FractionJarChoice jar)
    {
        RequireStage(PurificationChainStage.Extraction);
        switch (output)
        {
            case PurificationPortId.Extraction1AqueousOut: FirstAqueous = jar; break;
            case PurificationPortId.Extraction2AqueousOut: SecondAqueous = jar; break;
            case PurificationPortId.Extraction2OrganicOut: FinalOrganic = jar; break;
            default: throw new ArgumentOutOfRangeException(nameof(output), "Choose an extraction fraction outlet.");
        }
    }

    public PurificationChainRoute BuildRoute(PurificationWash first, PurificationWash second,
        PurificationSourceMethod method)
    {
        var route = new PurificationChainRoute(Stage);
        if (Stage == PurificationChainStage.Extraction)
        {
            route.SetSourceMethod(method);
            route.SetWash(1, first);
            route.SetWash(2, second);
            if (method != PurificationSourceMethod.Extraction) return route;
            ConnectJar(route, PurificationPortId.Extraction1AqueousOut, FirstAqueous);
            ConnectJar(route, PurificationPortId.Extraction2AqueousOut, SecondAqueous);
            ConnectJar(route, PurificationPortId.Extraction2OrganicOut, FinalOrganic);
            return route;
        }

        switch (Feed)
        {
            case AspirinFeedChoice.Cool:
                Connect(route, PurificationPortId.SourceOut, PurificationPortId.CoolIn);
                AddCoolOutlet(route, false);
                break;
            case AspirinFeedChoice.Filter:
                Connect(route, PurificationPortId.SourceOut, PurificationPortId.FilterIn);
                AddFilterOutlet(route, true);
                break;
            case AspirinFeedChoice.Direct:
                Connect(route, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn);
                break;
        }
        return route;
    }

    public PurificationConveyorControlId? FirstMissing(PurificationChainRoute route)
    {
        if (route == null) throw new ArgumentNullException(nameof(route));
        if (route.Stage != Stage) throw new ArgumentException("The route belongs to another bay.", nameof(route));
        if (Stage == PurificationChainStage.Extraction)
        {
            if (route.SourceMethod != PurificationSourceMethod.Extraction) return null;
            if (route.FirstWash == PurificationWash.None) return PurificationConveyorControlId.Wash1;
            if (route.SecondWash == PurificationWash.None) return PurificationConveyorControlId.Wash2;
            if (FirstAqueous == FractionJarChoice.Unset) return PurificationConveyorControlId.FirstAqueous;
            if (SecondAqueous == FractionJarChoice.Unset) return PurificationConveyorControlId.SecondAqueous;
            if (FinalOrganic == FractionJarChoice.Unset) return PurificationConveyorControlId.FinalOrganic;
            return null;
        }
        if (Feed == AspirinFeedChoice.Unset) return PurificationConveyorControlId.Feed;
        if (Feed == AspirinFeedChoice.Cool && CoolOutlet == AspirinCoolChoice.Unset)
            return PurificationConveyorControlId.CoolOutlet;
        if ((Feed == AspirinFeedChoice.Filter || Feed == AspirinFeedChoice.Cool && CoolOutlet == AspirinCoolChoice.Filter) &&
            FilterOutlet == AspirinFilterChoice.Unset)
            return PurificationConveyorControlId.FilterOutlet;
        return null;
    }

    public void Reset()
    {
        Feed = AspirinFeedChoice.Unset;
        CoolOutlet = AspirinCoolChoice.Unset;
        FilterOutlet = AspirinFilterChoice.Unset;
        FirstAqueous = FractionJarChoice.Unset;
        SecondAqueous = FractionJarChoice.Unset;
        FinalOrganic = FractionJarChoice.Unset;
    }

    private void AddCoolOutlet(PurificationChainRoute route, bool afterFilter)
    {
        if (afterFilter)
        {
            Connect(route, PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn);
            return;
        }
        if (CoolOutlet == AspirinCoolChoice.Filter)
        {
            Connect(route, PurificationPortId.CoolOut, PurificationPortId.FilterIn);
            AddFilterOutlet(route, false);
        }
        else if (CoolOutlet == AspirinCoolChoice.Direct)
            Connect(route, PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn);
    }

    private void AddFilterOutlet(PurificationChainRoute route, bool beforeCooling)
    {
        switch (FilterOutlet)
        {
            case AspirinFilterChoice.SolidToProduct:
                Connect(route, PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn);
                break;
            case AspirinFilterChoice.FiltrateToProduct:
                Connect(route, PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn);
                break;
            case AspirinFilterChoice.FiltrateToCool:
                if (!beforeCooling) break;
                Connect(route, PurificationPortId.FilterLiquidOut, PurificationPortId.CoolIn);
                AddCoolOutlet(route, true);
                break;
        }
    }

    private static void ConnectJar(PurificationChainRoute route, PurificationPortId output, FractionJarChoice jar)
    {
        if (jar == FractionJarChoice.Unset) return;
        PurificationPortId destination = jar == FractionJarChoice.A ? PurificationPortId.BenzoateJarIn :
            jar == FractionJarChoice.B ? PurificationPortId.PhenoxideJarIn : PurificationPortId.MethylbenzeneJarIn;
        Connect(route, output, destination);
    }

    private static void Connect(PurificationChainRoute route, PurificationPortId output, PurificationPortId input)
    {
        if (!route.TryConnect(output, input, out string issue))
            throw new InvalidOperationException(issue);
    }

    private void RequireStage(PurificationChainStage expected)
    {
        if (Stage != expected) throw new InvalidOperationException("This control belongs to another bay.");
    }
}
