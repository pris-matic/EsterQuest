using System;
using System.Collections.Generic;

public enum PurificationChainStage { AspirinIsolation, Extraction }
public enum PurificationWash { None, Bicarbonate, Hydroxide }
public enum PurificationSourceMethod { Extraction, Filter, Distillation }
public enum PurificationPortId
{
    SourceOut, CoolIn, CoolOut, FilterIn, FilterSolidOut, FilterLiquidOut,
    DirectReceiverIn, AspirinProductIn, Extraction1In, Extraction1AqueousOut,
    Extraction1OrganicOut, Extraction2In, Extraction2AqueousOut,
    Extraction2OrganicOut, BenzoateJarIn, PhenoxideJarIn, MethylbenzeneJarIn,
    DistillationIn, DiagnosticIn,
    WorkupPreFilterIn, WorkupPreFilterOut, WorkupWashIn, WorkupOrganicOut,
    WorkupAqueousOut, WorkupDryerIn, WorkupDryerOut, WorkupDistillIn,
    WorkupDistillOut, WorkupProductIn, WorkupWasteIn,
    WorkupPreFilterBypassOut, WorkupDryerBypassOut, WorkupDistillBypassOut
}

public struct PurificationLink
{
    public readonly PurificationPortId Output;
    public readonly PurificationPortId Input;
    public PurificationLink(PurificationPortId output, PurificationPortId input)
    {
        Output = output;
        Input = input;
    }
}

public class PurificationChainRoute
{
    private readonly Dictionary<PurificationPortId, PurificationPortId> editedLinks =
        new Dictionary<PurificationPortId, PurificationPortId>();

    public PurificationChainStage Stage { get; private set; }
    public PurificationSourceMethod SourceMethod { get; private set; }
    public PurificationWash FirstWash { get; private set; }
    public PurificationWash SecondWash { get; private set; }
    public IReadOnlyList<PurificationLink> Links
    {
        get
        {
            var links = new List<PurificationLink>();
            if (Stage == PurificationChainStage.Extraction)
            {
                if (SourceMethod == PurificationSourceMethod.Filter)
                {
                    links.Add(new PurificationLink(PurificationPortId.SourceOut, PurificationPortId.FilterIn));
                    links.Add(new PurificationLink(PurificationPortId.FilterLiquidOut, PurificationPortId.DiagnosticIn));
                    return links.AsReadOnly();
                }
                if (SourceMethod == PurificationSourceMethod.Distillation)
                {
                    links.Add(new PurificationLink(PurificationPortId.SourceOut, PurificationPortId.DistillationIn));
                    return links.AsReadOnly();
                }
                links.Add(new PurificationLink(PurificationPortId.SourceOut, PurificationPortId.Extraction1In));
                links.Add(new PurificationLink(PurificationPortId.Extraction1OrganicOut, PurificationPortId.Extraction2In));
            }
            foreach (var pair in editedLinks)
                links.Add(new PurificationLink(pair.Key, pair.Value));
            return links.AsReadOnly();
        }
    }

    public PurificationChainRoute(PurificationChainStage stage)
    {
        Stage = stage;
        Reset();
    }

    public bool TryConnect(PurificationPortId output, PurificationPortId input, out string issue)
    {
        if (Stage == PurificationChainStage.Extraction)
        {
            if (output == PurificationPortId.SourceOut && input == PurificationPortId.Extraction1In ||
                output == PurificationPortId.Extraction1OrganicOut && input == PurificationPortId.Extraction2In)
            {
                issue = "This link is fixed to the apparatus.";
                return false;
            }
            if (IsAspirinOnly(output) || IsAspirinOnly(input))
            {
                issue = "WrongStage: this port belongs to the aspirin bay.";
                return false;
            }
            if (SourceMethod != PurificationSourceMethod.Extraction)
            {
                issue = "WrongStage: return to extraction before editing a fraction link.";
                return false;
            }
            bool outputAllowed = output == PurificationPortId.Extraction1AqueousOut ||
                                 output == PurificationPortId.Extraction2AqueousOut ||
                                 output == PurificationPortId.Extraction2OrganicOut;
            bool inputAllowed = input == PurificationPortId.BenzoateJarIn ||
                                input == PurificationPortId.PhenoxideJarIn ||
                                input == PurificationPortId.MethylbenzeneJarIn;
            if (!outputAllowed || !inputAllowed)
            {
                issue = "IncompatiblePort: connect a fraction outlet to a collection jar.";
                return false;
            }
        }
        else
        {
            if (IsExtractionOnly(output) || IsExtractionOnly(input))
            {
                issue = "WrongStage: this port belongs to the extraction bay.";
                return false;
            }
            bool allowed = output == PurificationPortId.SourceOut &&
                           (input == PurificationPortId.CoolIn || input == PurificationPortId.FilterIn ||
                            input == PurificationPortId.DirectReceiverIn) ||
                           output == PurificationPortId.CoolOut &&
                           (input == PurificationPortId.FilterIn || input == PurificationPortId.DirectReceiverIn) ||
                           output == PurificationPortId.FilterSolidOut && input == PurificationPortId.AspirinProductIn ||
                           output == PurificationPortId.FilterLiquidOut &&
                           (input == PurificationPortId.CoolIn || input == PurificationPortId.DirectReceiverIn ||
                            input == PurificationPortId.AspirinProductIn);
            if (!allowed)
            {
                issue = "IncompatiblePort: this outlet cannot feed that input.";
                return false;
            }
            if (output == PurificationPortId.FilterLiquidOut && input == PurificationPortId.CoolIn &&
                editedLinks.TryGetValue(PurificationPortId.CoolOut, out var coolTarget) &&
                coolTarget == PurificationPortId.FilterIn ||
                output == PurificationPortId.CoolOut && input == PurificationPortId.FilterIn &&
                editedLinks.TryGetValue(PurificationPortId.FilterLiquidOut, out var liquidTarget) &&
                liquidTarget == PurificationPortId.CoolIn)
            {
                issue = "Cycle: the sample would return to a station it already passed.";
                return false;
            }
        }
        editedLinks[output] = input;
        issue = null;
        return true;
    }

    public void SetWash(int passNumber, PurificationWash wash)
    {
        if (Stage != PurificationChainStage.Extraction)
            throw new InvalidOperationException("Washes are only available at the extraction bench.");
        if (passNumber == 1) FirstWash = wash;
        else if (passNumber == 2) SecondWash = wash;
        else throw new ArgumentOutOfRangeException(nameof(passNumber));
    }

    public void SetSourceMethod(PurificationSourceMethod method)
    {
        if (Stage != PurificationChainStage.Extraction)
            throw new InvalidOperationException("Source methods are only available at the extraction bench.");
        SourceMethod = method;
    }

    public void Reset()
    {
        editedLinks.Clear();
        SourceMethod = PurificationSourceMethod.Extraction;
        FirstWash = PurificationWash.None;
        SecondWash = PurificationWash.None;
    }

    private static bool IsAspirinOnly(PurificationPortId port)
    {
        return port == PurificationPortId.CoolIn || port == PurificationPortId.CoolOut ||
               port == PurificationPortId.FilterSolidOut || port == PurificationPortId.FilterLiquidOut ||
               port == PurificationPortId.DirectReceiverIn || port == PurificationPortId.AspirinProductIn;
    }

    private static bool IsExtractionOnly(PurificationPortId port)
    {
        return port == PurificationPortId.Extraction1In || port == PurificationPortId.Extraction1AqueousOut ||
               port == PurificationPortId.Extraction1OrganicOut || port == PurificationPortId.Extraction2In ||
               port == PurificationPortId.Extraction2AqueousOut || port == PurificationPortId.Extraction2OrganicOut ||
               port == PurificationPortId.BenzoateJarIn || port == PurificationPortId.PhenoxideJarIn ||
               port == PurificationPortId.MethylbenzeneJarIn || port == PurificationPortId.DistillationIn ||
               port == PurificationPortId.DiagnosticIn;
    }
}
