using TMPro;
using UnityEngine;

// Projects a small set of physical switch positions onto the evaluator's route.
// A projection always starts with a fresh route, so old links cannot linger.
public sealed class PurificationConveyorController2D : MonoBehaviour
{
    [SerializeField] private PurificationBenchController2D bench;
    [SerializeField] private PurificationWorldRoute2D display;

    private PurificationConveyorChoices choices;
    private PurificationWash firstWash;
    private PurificationWash secondWash;
    private PurificationSourceMethod method = PurificationSourceMethod.Extraction;

    public PurificationConveyorChoices Choices => choices;
    public PurificationWash FirstWash => firstWash;
    public PurificationWash SecondWash => secondWash;
    public PurificationSourceMethod Method => method;
    public PurificationBenchController2D Bench => bench;

    private void Awake()
    {
        if (bench != null && bench.Route != null)
            choices = new PurificationConveyorChoices(bench.Route.Stage);
    }

    public void Configure(PurificationBenchController2D owner, PurificationWorldRoute2D routeDisplay)
    {
        bench = owner;
        display = routeDisplay;
        choices = new PurificationConveyorChoices(bench.Route.Stage);
        firstWash = PurificationWash.None;
        secondWash = PurificationWash.None;
        method = PurificationSourceMethod.Extraction;
        display?.RefreshRoute();
    }

    public bool Cycle(PurificationConveyorControlId id)
    {
        if (!CanEdit()) return false;
        if (choices.Stage == PurificationChainStage.AspirinIsolation)
        {
            switch (id)
            {
                case PurificationConveyorControlId.Feed:
                    choices.SetFeed(choices.Feed == AspirinFeedChoice.Unset ? AspirinFeedChoice.Cool :
                        choices.Feed == AspirinFeedChoice.Cool ? AspirinFeedChoice.Filter :
                        choices.Feed == AspirinFeedChoice.Filter ? AspirinFeedChoice.Direct : AspirinFeedChoice.Cool);
                    break;
                case PurificationConveyorControlId.CoolOutlet:
                    choices.SetCoolOutlet(choices.CoolOutlet == AspirinCoolChoice.Unset ? AspirinCoolChoice.Filter :
                        choices.CoolOutlet == AspirinCoolChoice.Filter ? AspirinCoolChoice.Direct : AspirinCoolChoice.Filter);
                    break;
                case PurificationConveyorControlId.FilterOutlet:
                    choices.SetFilterOutlet(choices.FilterOutlet == AspirinFilterChoice.Unset ? AspirinFilterChoice.SolidToProduct :
                        choices.FilterOutlet == AspirinFilterChoice.SolidToProduct ? AspirinFilterChoice.FiltrateToProduct :
                        choices.FilterOutlet == AspirinFilterChoice.FiltrateToProduct &&
                        choices.Feed == AspirinFeedChoice.Filter ? AspirinFilterChoice.FiltrateToCool :
                        AspirinFilterChoice.SolidToProduct);
                    break;
                default: return false;
            }
        }
        else
        {
            switch (id)
            {
                case PurificationConveyorControlId.Wash1:
                    firstWash = NextWash(firstWash);
                    break;
                case PurificationConveyorControlId.Wash2:
                    secondWash = NextWash(secondWash);
                    break;
                case PurificationConveyorControlId.FirstAqueous:
                    choices.SetFractionJar(PurificationPortId.Extraction1AqueousOut,
                        NextJar(choices.FirstAqueous));
                    break;
                case PurificationConveyorControlId.SecondAqueous:
                    choices.SetFractionJar(PurificationPortId.Extraction2AqueousOut,
                        NextJar(choices.SecondAqueous));
                    break;
                case PurificationConveyorControlId.FinalOrganic:
                    choices.SetFractionJar(PurificationPortId.Extraction2OrganicOut,
                        NextJar(choices.FinalOrganic));
                    break;
                default: return false;
            }
        }
        return Project();
    }

    public bool CycleMethod()
    {
        if (!CanEdit() || choices.Stage != PurificationChainStage.Extraction ||
            !bench.OtherMethodsAvailable) return false;
        method = method == PurificationSourceMethod.Extraction ? PurificationSourceMethod.Filter :
            method == PurificationSourceMethod.Filter ? PurificationSourceMethod.Distillation :
            PurificationSourceMethod.Extraction;
        return Project();
    }

    public void ResetChoices()
    {
        if (choices == null) return;
        choices.Reset();
        firstWash = PurificationWash.None;
        secondWash = PurificationWash.None;
        method = PurificationSourceMethod.Extraction;
        if (CanEdit()) Project();
        display?.RefreshRoute();
    }

    public PurificationConveyorControlId? FirstMissing()
    {
        return choices == null || bench?.Route == null ? null : choices.FirstMissing(bench.Route);
    }

    public string CurrentLabel(PurificationConveyorControlId id)
    {
        if (choices == null) return "CHOOSE";
        switch (id)
        {
            case PurificationConveyorControlId.Feed: return ChoiceLabel(choices.Feed);
            case PurificationConveyorControlId.CoolOutlet: return ChoiceLabel(choices.CoolOutlet);
            case PurificationConveyorControlId.FilterOutlet: return ChoiceLabel(choices.FilterOutlet);
            case PurificationConveyorControlId.Wash1: return WashLabel(firstWash);
            case PurificationConveyorControlId.Wash2: return WashLabel(secondWash);
            case PurificationConveyorControlId.FirstAqueous: return JarLabel(choices.FirstAqueous);
            case PurificationConveyorControlId.SecondAqueous: return JarLabel(choices.SecondAqueous);
            case PurificationConveyorControlId.FinalOrganic: return JarLabel(choices.FinalOrganic);
            default: return "CHOOSE";
        }
    }

    public static string ControlName(PurificationConveyorControlId id)
    {
        switch (id)
        {
            case PurificationConveyorControlId.Feed: return "sample feed";
            case PurificationConveyorControlId.CoolOutlet: return "cooling outlet";
            case PurificationConveyorControlId.FilterOutlet: return "filter outlet";
            case PurificationConveyorControlId.Wash1: return "wash 1";
            case PurificationConveyorControlId.Wash2: return "wash 2";
            case PurificationConveyorControlId.FirstAqueous: return "first aqueous diverter";
            case PurificationConveyorControlId.SecondAqueous: return "second aqueous diverter";
            default: return "final organic diverter";
        }
    }

    private bool CanEdit()
    {
        return bench != null && bench.IsActiveBay && !bench.IsCompleted &&
            bench.RunState == PurificationBenchRunState.Editing && choices != null;
    }

    private bool Project()
    {
        PurificationChainRoute route = choices.BuildRoute(firstWash, secondWash, method);
        if (!bench.ReplaceEditingRoute(route)) return false;
        display?.RefreshRoute();
        GetComponentInChildren<PurificationConveyorPresenter2D>()?.RouteChanged();
        return true;
    }

    private static PurificationWash NextWash(PurificationWash value) =>
        value == PurificationWash.None || value == PurificationWash.Hydroxide ?
            PurificationWash.Bicarbonate : PurificationWash.Hydroxide;

    private static FractionJarChoice NextJar(FractionJarChoice value) =>
        value == FractionJarChoice.Unset ? FractionJarChoice.A :
        value == FractionJarChoice.A ? FractionJarChoice.B :
        value == FractionJarChoice.B ? FractionJarChoice.C : FractionJarChoice.A;

    private static string ChoiceLabel(AspirinFeedChoice value) =>
        value == AspirinFeedChoice.Unset ? "CHOOSE" : value == AspirinFeedChoice.Cool ? "COOL" :
        value == AspirinFeedChoice.Filter ? "FILTER" : "DIRECT";
    private static string ChoiceLabel(AspirinCoolChoice value) =>
        value == AspirinCoolChoice.Unset ? "CHOOSE" : value == AspirinCoolChoice.Filter ? "FILTER" : "RECEIVER";
    private static string ChoiceLabel(AspirinFilterChoice value) =>
        value == AspirinFilterChoice.Unset ? "CHOOSE" :
        value == AspirinFilterChoice.SolidToProduct ? "RETAINED SOLID" :
        value == AspirinFilterChoice.FiltrateToProduct ? "FILTRATE" : "FILTRATE TO COOL";
    private static string WashLabel(PurificationWash value) =>
        value == PurificationWash.None ? "CHOOSE" :
        value == PurificationWash.Bicarbonate ? "BICARBONATE" : "HYDROXIDE";
    private static string JarLabel(FractionJarChoice value) =>
        value == FractionJarChoice.Unset ? "CHOOSE" : "JAR " + value;
}
