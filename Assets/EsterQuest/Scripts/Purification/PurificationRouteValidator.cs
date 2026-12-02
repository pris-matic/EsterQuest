public enum PurificationRouteIssue { None, MissingLink, IncompatiblePort, Cycle, WrongStage, UnsetWash }

public struct PurificationRouteValidation
{
    public readonly bool IsComplete;
    public readonly PurificationRouteIssue Issue;
    public readonly PurificationPortId MissingOutput;
    public PurificationRouteValidation(bool isComplete, PurificationRouteIssue issue, PurificationPortId missingOutput)
    {
        IsComplete = isComplete;
        Issue = issue;
        MissingOutput = missingOutput;
    }
}

public static class PurificationRouteValidator
{
    public static PurificationRouteValidation Validate(PurificationChainRoute route)
    {
        if (route == null) throw new System.ArgumentNullException(nameof(route));
        if (route.Stage == PurificationChainStage.Extraction)
        {
            if (route.SourceMethod != PurificationSourceMethod.Extraction)
                return Complete();
            foreach (var output in new [] {
                PurificationPortId.Extraction1AqueousOut,
                PurificationPortId.Extraction2AqueousOut,
                PurificationPortId.Extraction2OrganicOut })
                if (!HasOutput(route, output)) return Missing(output);
            if (route.FirstWash == PurificationWash.None)
                return new PurificationRouteValidation(false, PurificationRouteIssue.UnsetWash,
                    PurificationPortId.Extraction1In);
            if (route.SecondWash == PurificationWash.None)
                return new PurificationRouteValidation(false, PurificationRouteIssue.UnsetWash,
                    PurificationPortId.Extraction2In);
            return Complete();
        }
        if (!TryDestination(route, PurificationPortId.SourceOut, out var source))
            return Missing(PurificationPortId.SourceOut);
        var seen = new System.Collections.Generic.HashSet<PurificationPortId>();
        while (true)
        {
            if (!seen.Add(source))
                return new PurificationRouteValidation(false, PurificationRouteIssue.Cycle, source);
            if (source == PurificationPortId.DirectReceiverIn || source == PurificationPortId.AspirinProductIn)
                return Complete();
            if (source == PurificationPortId.CoolIn)
            {
                if (!TryDestination(route, PurificationPortId.CoolOut, out source))
                    return Missing(PurificationPortId.CoolOut);
                continue;
            }
            if (source == PurificationPortId.FilterIn)
            {
                if (TryDestination(route, PurificationPortId.FilterSolidOut, out source) ||
                    TryDestination(route, PurificationPortId.FilterLiquidOut, out source))
                    continue;
                return Missing(PurificationPortId.FilterSolidOut);
            }
            return new PurificationRouteValidation(false, PurificationRouteIssue.IncompatiblePort, source);
        }
    }

    private static bool HasOutput(PurificationChainRoute route, PurificationPortId output)
    {
        return TryDestination(route, output, out _);
    }

    private static bool TryDestination(PurificationChainRoute route, PurificationPortId output,
        out PurificationPortId input)
    {
        foreach (var link in route.Links)
            if (link.Output == output) { input = link.Input; return true; }
        input = default(PurificationPortId);
        return false;
    }

    private static PurificationRouteValidation Missing(PurificationPortId output)
    {
        return new PurificationRouteValidation(false, PurificationRouteIssue.MissingLink, output);
    }

    private static PurificationRouteValidation Complete()
    {
        return new PurificationRouteValidation(true, PurificationRouteIssue.None, default(PurificationPortId));
    }
}
