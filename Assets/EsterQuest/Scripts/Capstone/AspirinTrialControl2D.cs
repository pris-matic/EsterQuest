using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AspirinTrialControlKind
{
    Catalyst, Run, Feed, Cooling, Separation, Outlet, Send, View,
    ResetRig, ResetRoute, PolishFeed, Rinse, Solvent, Recollection,
    PolishRun, Dry, QualityCheck, SiteChoice, ResetDispatch,
    DispatchHeldStarter, LiftVessel
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class AspirinTrialControl2D : InteractableObject
{
    [SerializeField] private AspirinTrialController2D owner;
    [SerializeField] private AspirinTrialConveyor2D conveyor;
    [SerializeField] private AspirinTrialControlKind kind;
    [SerializeField] private TMP_Text stateLabel;
    [SerializeField] private SpriteRenderer art;
    [SerializeField] private AspirinTrialHandoffBelt2D incomingBelt;
    [SerializeField] private Color idleColor = new Color(0.2f, 0.68f, 0.83f);
    private bool focused;

    public AspirinTrialControlKind Kind => kind;
    public override string PromptText => kind == AspirinTrialControlKind.PolishFeed &&
        owner != null && ReferenceEquals(owner.State.FedPolishingJar,
            owner.State.CurrentJar)
            ? owner.State.IsWorkupCarried ? "Workup vessel in hand" :
                owner.State.IsWorkupParkedAtFeed ? "E: take parked workup vessel" :
                owner.State.WorkupStage == AspirinTrialWorkupStage.Filtered ||
                owner.State.WorkupStage == AspirinTrialWorkupStage.Dry
                    ? "Workup feed complete" :
                    "Vessel at cooling tray" :
        "E: " + Title(kind) + " (" + StateText() + ")";

    public void Configure(AspirinTrialController2D controller,
        AspirinTrialConveyor2D route, AspirinTrialControlKind control,
        TMP_Text label, SpriteRenderer visual)
    {
        owner = controller; conveyor = route; kind = control;
        stateLabel = label; art = visual;
        GetComponent<BoxCollider2D>().isTrigger = true;
        Refresh();
    }

    public void SetStationColor(Color color)
    {
        idleColor = color;
        Refresh();
    }

    public void ConfigureIncomingBelt(AspirinTrialHandoffBelt2D belt)
    {
        incomingBelt = belt;
        Refresh();
    }

    public override void Interact(InteractionUI ui)
    {
        if (owner == null || !owner.IsActiveRoom) return;
        AspirinTrialState s = owner.State;
        switch (kind)
        {
            case AspirinTrialControlKind.SiteChoice:
                owner.SetSiteChoice(s.SiteChoice == AspirinTrialSiteChoice.Unset
                    ? AspirinTrialSiteChoice.PhenolicOH :
                    s.SiteChoice == AspirinTrialSiteChoice.PhenolicOH
                        ? AspirinTrialSiteChoice.CarboxylGroup :
                    s.SiteChoice == AspirinTrialSiteChoice.CarboxylGroup
                        ? AspirinTrialSiteChoice.AromaticRing :
                    s.SiteChoice == AspirinTrialSiteChoice.AromaticRing
                        ? AspirinTrialSiteChoice.NoSuitablePhenolicOH :
                    AspirinTrialSiteChoice.PhenolicOH);
                break;
            case AspirinTrialControlKind.DispatchHeldStarter:
                owner.DispatchHeldStarter(); break;
            case AspirinTrialControlKind.ResetDispatch: owner.ResetDispatch(); break;
            case AspirinTrialControlKind.Catalyst:
                owner.SetCatalyst(s.Catalyst == AspirinTrialCatalyst.None
                    ? AspirinTrialCatalyst.SulfuricAcid :
                    s.Catalyst == AspirinTrialCatalyst.SulfuricAcid
                        ? AspirinTrialCatalyst.PhosphoricAcid :
                    s.Catalyst == AspirinTrialCatalyst.PhosphoricAcid
                        ? AspirinTrialCatalyst.Water : AspirinTrialCatalyst.SulfuricAcid);
                break;
            case AspirinTrialControlKind.Run: owner.Run(); break;
            case AspirinTrialControlKind.LiftVessel: owner.LiftVessel(); break;
            case AspirinTrialControlKind.Feed:
                if (incomingBelt == null) owner.Feed();
                else ReceiveReactionVial(ui);
                break;
            case AspirinTrialControlKind.Cooling:
                owner.SetCooling(s.Cooling == AspirinTrialCooling.Cool
                    ? AspirinTrialCooling.Bypass : AspirinTrialCooling.Cool);
                break;
            case AspirinTrialControlKind.Separation:
                owner.SetSeparation(s.Separation == AspirinTrialSeparation.Unset
                    ? AspirinTrialSeparation.FilterAfterCooling :
                    s.Separation == AspirinTrialSeparation.FilterAfterCooling
                        ? AspirinTrialSeparation.FilterBeforeCooling :
                    s.Separation == AspirinTrialSeparation.FilterBeforeCooling
                        ? AspirinTrialSeparation.Distillation :
                    AspirinTrialSeparation.FilterAfterCooling);
                break;
            case AspirinTrialControlKind.Outlet:
                owner.SetOutlet(s.Outlet == AspirinTrialOutlet.RetainedSolid
                    ? AspirinTrialOutlet.Filtrate : AspirinTrialOutlet.RetainedSolid);
                break;
            case AspirinTrialControlKind.Send: owner.Send(); break;
            case AspirinTrialControlKind.View: conveyor?.View(); break;
            case AspirinTrialControlKind.ResetRig: owner.ResetRig(); break;
            case AspirinTrialControlKind.ResetRoute: owner.ResetRoute(); break;
            case AspirinTrialControlKind.PolishFeed:
                if (incomingBelt == null ||
                    ReferenceEquals(s.FedPolishingJar, s.CurrentJar))
                    owner.FeedPolishingOrPickUp();
                else ReceiveFirstPassJar(ui);
                break;
            case AspirinTrialControlKind.Rinse:
                owner.SetRinse(s.Rinse == AspirinTrialRinse.Unset
                    ? AspirinTrialRinse.Cold :
                    s.Rinse == AspirinTrialRinse.Cold ? AspirinTrialRinse.Hot :
                    s.Rinse == AspirinTrialRinse.Hot ? AspirinTrialRinse.Skip :
                    AspirinTrialRinse.Cold);
                break;
            case AspirinTrialControlKind.Solvent:
                owner.SetSolvent(s.Solvent == AspirinTrialSolvent.Unset
                    ? AspirinTrialSolvent.ModestWarm :
                    s.Solvent == AspirinTrialSolvent.ModestWarm
                        ? AspirinTrialSolvent.ExcessWarm :
                    s.Solvent == AspirinTrialSolvent.ExcessWarm
                        ? AspirinTrialSolvent.Skip : AspirinTrialSolvent.ModestWarm);
                break;
            case AspirinTrialControlKind.Recollection:
                owner.SetRecollection(s.Recollection == AspirinTrialRecollection.CoolThenFilter
                    ? AspirinTrialRecollection.FilterWhileWarm :
                    AspirinTrialRecollection.CoolThenFilter);
                break;
            case AspirinTrialControlKind.PolishRun: owner.Polish(); break;
            case AspirinTrialControlKind.Dry: owner.Dry(); break;
        }
        Refresh();
    }

    private void ReceiveReactionVial(InteractionUI ui)
    {
        AspirinTrialReaction vial = owner.State.CurrentReaction;
        int version = owner.State.RunVersion;
        if (vial == null || !incomingBelt.HasArrived(version))
        {
            owner.Notice("Wait for the current reaction vial to arrive on the Station 4 belt.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        if (!owner.HoldReaction(vial) || !owner.Feed())
        {
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        incomingBelt.TryConsume(version);
    }

    private void ReceiveFirstPassJar(InteractionUI ui)
    {
        AspirinTrialJar jar = owner.State.CurrentJar;
        int version = owner.State.SendVersion;
        if (jar == null || !jar.HasRetainedCrystals ||
            !incomingBelt.HasArrived(version))
        {
            owner.Notice("Wait for the retained first-pass solid at the polishing intake.");
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        if (!owner.HoldResult(jar) || !owner.FeedPolishing())
        {
            ui?.ShowMessage(owner.LastNotice);
            return;
        }
        incomingBelt.TryConsume(version);
    }
    public override void SetInteractionFocus(bool hasFocus)
    {
        focused = hasFocus; Refresh();
    }
    private void Update() { if (owner != null) Refresh(); }
    private void Refresh()
    {
        if (idleColor.a <= 0f) idleColor = new Color(0.2f, 0.68f, 0.83f);
        if (art != null) art.color = focused
            ? new Color(1f, 0.91f, 0.36f) : idleColor;
        if (stateLabel != null)
        {
            string next = Title(kind).ToUpperInvariant() + "\n" + StateText();
            if (stateLabel.text != next) stateLabel.text = next;
        }
    }
    private string StateText()
    {
        if (owner == null) return string.Empty;
        AspirinTrialState s = owner.State;
        switch (kind)
        {
            case AspirinTrialControlKind.SiteChoice:
                return s.SiteChoice == AspirinTrialSiteChoice.Unset ? "CHOOSE" :
                    s.SiteChoice == AspirinTrialSiteChoice.PhenolicOH ? "PHENOLIC OH" :
                    s.SiteChoice == AspirinTrialSiteChoice.CarboxylGroup ? "COOH" :
                    s.SiteChoice == AspirinTrialSiteChoice.NoSuitablePhenolicOH
                        ? "NO PHENOLIC OH" : "RING";
            case AspirinTrialControlKind.DispatchHeldStarter:
                return s.HeldStarterCandidate == AspirinTrialStarter.None
                    ? "NEED SAMPLE" : "E DISPATCH";
            case AspirinTrialControlKind.Catalyst:
                return s.Catalyst == AspirinTrialCatalyst.None ? "CHOOSE" :
                    s.Catalyst == AspirinTrialCatalyst.SulfuricAcid ? "SULFURIC" :
                    s.Catalyst == AspirinTrialCatalyst.PhosphoricAcid ? "PHOSPHORIC" : "WATER";
            case AspirinTrialControlKind.Cooling:
                return s.Cooling == AspirinTrialCooling.Unset ? "CHOOSE" :
                    s.Cooling == AspirinTrialCooling.Cool ? "COOL" : "BYPASS";
            case AspirinTrialControlKind.Separation:
                return s.Separation == AspirinTrialSeparation.Unset ? "CHOOSE" :
                    s.Separation == AspirinTrialSeparation.FilterAfterCooling ? "FILTER AFTER" :
                    s.Separation == AspirinTrialSeparation.FilterBeforeCooling ? "FILTER FIRST" : "DISTILL";
            case AspirinTrialControlKind.Outlet:
                return s.Outlet == AspirinTrialOutlet.Unset ? "CHOOSE" :
                    s.Outlet == AspirinTrialOutlet.RetainedSolid ? "SOLID" : "FILTRATE";
            case AspirinTrialControlKind.Feed:
                return s.FedReaction == null ? "AWAIT VIAL" : "LOADED";
            case AspirinTrialControlKind.Run:
                return s.WarmStage == ModeledWarmStage.Idle ? "START BATH" :
                    s.WarmStage == ModeledWarmStage.Cooling ? "COOLING" : "ACTIVE";
            case AspirinTrialControlKind.LiftVessel:
                return s.WarmStage == ModeledWarmStage.Idle ? "WAIT FOR RUN" :
                    s.WarmStage == ModeledWarmStage.Ready ? "READY" :
                    s.WarmStage == ModeledWarmStage.Prolonged ? "LATE" :
                    s.WarmStage == ModeledWarmStage.Cooling ? "COOLING" : "EARLY";
            case AspirinTrialControlKind.PolishFeed:
                return s.FedPolishingJar == null ? "AWAIT JAR" :
                    s.IsWorkupCarried ? "IN HAND" :
                    s.IsWorkupParkedAtFeed ? "E TAKE VESSEL" :
                    s.WorkupStage == AspirinTrialWorkupStage.Cooling ||
                    s.WorkupStage == AspirinTrialWorkupStage.Cooled
                        ? "ON COOLING TRAY" : "COMPLETE";
            case AspirinTrialControlKind.Rinse:
                return s.Rinse == AspirinTrialRinse.Unset ? "CHOOSE" :
                    s.Rinse == AspirinTrialRinse.Cold ? "COLD" :
                    s.Rinse == AspirinTrialRinse.Hot ? "HOT" : "SKIP";
            case AspirinTrialControlKind.Solvent:
                return s.Solvent == AspirinTrialSolvent.Unset ? "CHOOSE" :
                    s.Solvent == AspirinTrialSolvent.ModestWarm ? "MODEST WARM" :
                    s.Solvent == AspirinTrialSolvent.ExcessWarm ? "EXCESS WARM" : "SKIP";
            case AspirinTrialControlKind.Recollection:
                return s.Recollection == AspirinTrialRecollection.Unset ? "CHOOSE" :
                    s.Recollection == AspirinTrialRecollection.CoolThenFilter
                        ? "COOL + FILTER" : "FILTER WARM";
            case AspirinTrialControlKind.Dry:
                return s.CurrentPolishedSample == null ? "AWAIT SOLID" :
                    s.CurrentPolishedSample.IsDry ? "DRY" : "WET";
            case AspirinTrialControlKind.QualityCheck:
                return s.CurrentQuality == null ? "UNCHECKED" :
                    s.CurrentQuality.Supportive ? "NEAR REF" :
                    s.CurrentQuality.Pattern == AspirinTrialQualityPattern.NarrowShifted
                        ? "SHIFTED" : "RECHECK";
            default: return string.Empty;
        }
    }
    private static string Title(AspirinTrialControlKind control)
    {
        switch (control)
        {
            case AspirinTrialControlKind.SiteChoice: return "group that changes";
            case AspirinTrialControlKind.ResetDispatch: return "reset starter";
            case AspirinTrialControlKind.DispatchHeldStarter: return "dispatch sample";
            case AspirinTrialControlKind.ResetRig: return "reset rig";
            case AspirinTrialControlKind.ResetRoute: return "reset route";
            case AspirinTrialControlKind.PolishFeed: return "feed jar";
            case AspirinTrialControlKind.PolishRun: return "run polish";
            case AspirinTrialControlKind.LiftVessel: return "lift vessel";
            case AspirinTrialControlKind.Recollection: return "collect solid";
            case AspirinTrialControlKind.QualityCheck: return "check range";
            default: return control.ToString().ToLowerInvariant();
        }
    }
}
