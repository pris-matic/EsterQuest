using System;
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class PurificationWorldProgressionPlayModeTests
{
    [UnityTest]
    public IEnumerator WorldStationsRequireOneJarCheckedByDInEachBay()
    {
        yield return new EnterPlayMode();
        yield return RunPhysicalRoute();
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator RunPhysicalRoute()
    {
        if (UnityEngine.Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "IntroductionHub" &&
            LevelProgressionManager.Instance != null && SceneFlowManager.Instance != null,
            "hub load");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"),
            "mentor introduction");
        CloseDialogue();
        LevelProgressionManager.Instance.SetRoom4CrudeState(Room4CrudeState.Carried);
        SceneFlowManager.Instance.TransitionToRoom("PurificationLab");
        yield return WaitFor(() => SceneManager.GetActiveScene().name == "PurificationLab" &&
            !SceneFlowManager.Instance.IsTransitioning &&
            LevelProgressionManager.Instance.State.currentLevelId == "room5_level1" &&
            LevelProgressionManager.Instance.State.room4CrudeState == Room4CrudeState.Delivered,
            "Room 5 delivery");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue(
                "senior_chemist_d_room5_arrival_once"), "D first introduction");
        CloseDialogue();

        Transform first = GameObject.Find("Room5_Level1").transform;
        var promptUi = UnityEngine.Object.FindAnyObjectByType<InteractionUI>();
        Vector3 anchor = GameObject.FindGameObjectWithTag("Player").transform.position;
        promptUi.ShowFocusPrompt("Talk", anchor);
        var focus = GameObject.Find("Player Interaction Prompt").GetComponent<RectTransform>();
        Assert.That(focus.Find("E Keycap/Key").GetComponent<TMP_Text>().text, Is.EqualTo("E"));
        Assert.That(focus.Find("Action").GetComponent<TMP_Text>().text, Is.EqualTo("Talk"));
        float initialX = focus.anchoredPosition.x;
        promptUi.ShowFocusPrompt("Talk", anchor + Vector3.right);
        Assert.That(focus.anchoredPosition.x, Is.Not.EqualTo(initialX));
        promptUi.HidePrompt();
        Assert.That(focus.gameObject.activeSelf, Is.False);
        var firstBench = first.GetComponent<PurificationBenchController2D>();
        SpriteRenderer bathArt = Artwork(first, "CoolingStation", "cooling_bath");
        SpriteRenderer filterArt = Artwork(first, "FilterStation", "filter_without_crystal");
        Transform coolingTray = first.Find("CoolingStation/Cooling exit tray");
        Assert.That(coolingTray.gameObject.activeSelf, Is.False);
        Sprite idleBath = bathArt.sprite;
        var feedTrack = first.GetComponent<PurificationWorldRoute2D>().FindSegment(
            PurificationPortId.SourceOut, PurificationPortId.CoolIn);
        var beltArt = System.Array.Find(feedTrack.GetComponentsInChildren<SpriteRenderer>(),
            sprite => sprite.enabled && sprite.sprite.texture.name == "conveyor_side" &&
                      sprite.sprite.rect.width == 16f);
        Assert.That(beltArt, Is.Not.Null, "The idle feed route needs cropped conveyor art.");
        Sprite idleBelt = beltArt.sprite;

        SpriteRenderer liquidReceiver = Artwork(first, "DirectReceiver", "liquid_receiver");
        Sprite idleReceiver = liquidReceiver.sprite;
        ChooseAspirin(first, "SourceStation/FeedSelector", 3); // DIRECT, an unseparated sample
        Send(first);
        yield return WaitFor(() => liquidReceiver.sprite != idleReceiver, "liquid receiver filling");
        Transform sourceVessel = first.Find("SourceStation/Sample feed tray/Carrier glass");
        Assert.That(sourceVessel, Is.Not.Null, "The incoming vessel stays visible during filling.");
        float gap = Vector2.Distance(sourceVessel.position, liquidReceiver.transform.parent.position);
        Assert.That(gap, Is.GreaterThan(0.6f), "The incoming vessel must stop clear of the receiver flask.");
        yield return WaitForResult(firstBench);
        Assert.That(firstBench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.UnseparatedLiquid));
        first.Find("ResetTrial").GetComponent<PurificationResetControl2D>().Interact(null);

        ChooseAspirin(first, "SourceStation/FeedSelector", 1);
        ChooseAspirin(first, "CoolingStation/CoolOutletSelector", 1);
        ChooseAspirin(first, "FilterStation/FilterOutletSelector", 1);
        Send(first);
        yield return WaitFor(() => beltArt.sprite != idleBelt, "moving conveyor belt art");
        Transform carrier = first.Find("SourceStation/Sample feed tray");
        Transform bottle = carrier.Find("Carrier glass");
        Transform leftTray = carrier.Find("Carrier tray");
        float coolingX = bathArt.transform.position.x;
        yield return WaitFor(() => bathArt.sprite != idleBath, "cooling bath animation");
        Assert.That(leftTray.position.x, Is.EqualTo(coolingX - 0.90f).Within(0.01f));
        yield return WaitFor(() => coolingTray != null && coolingTray.gameObject.activeSelf,
            "receiving tray is ready on the outfeed belt");
        Assert.That(coolingTray.position.x, Is.EqualTo(coolingX + 0.91f).Within(0.01f));
        yield return WaitFor(() =>
        {
            Assert.That(leftTray.position.x, Is.EqualTo(coolingX - 0.90f).Within(0.01f));
            Assert.That(coolingTray.position.x, Is.EqualTo(coolingX + 0.91f).Within(0.01f));
            return coolingTray.parent == carrier;
        }, "the same bottle is deposited on the right tray");
        Assert.That(carrier.Find("Carrier glass") == bottle, Is.True,
            "The crane must hand off the original bottle GameObject.");
        Assert.That(bottle.position.x, Is.EqualTo(coolingX + 0.91f).Within(0.01f));
        SpriteRenderer isolationPour = first.Find("Direct pour stream").GetComponent<SpriteRenderer>();
        yield return WaitFor(() => isolationPour.enabled, "bottle pouring directly into the filter funnel");
        Assert.That(Quaternion.Angle(bottle.rotation, Quaternion.identity), Is.GreaterThan(90f));
        SpriteRenderer crystal = first.Find("Crystal pour fleck").GetComponent<SpriteRenderer>();
        yield return WaitFor(() => crystal.enabled, "crystals falling directly into the solid collector");
        yield return WaitForResult(firstBench);
        Assert.That(filterArt.sprite.name, Does.StartWith("filter_with_crystal"));
        Assert.That(firstBench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.AspirinIsolated));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.False);
        Present(first, "ProductCollectionSlot");
        Assert.That(firstBench.RunState, Is.EqualTo(PurificationBenchRunState.Completed));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.True,
            "The physical handoff to D completes a successful run.");
        FinishDialogue();
        yield return WaitFor(() => LevelProgressionManager.Instance.IsLevelCleared("room5_level1"),
            "D first result check");

        var player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
        PlacePlayer(player, GameObject.Find("EntryTrigger_room5_level2").transform.position);
        yield return new WaitForFixedUpdate();
        yield return WaitFor(() => LevelProgressionManager.Instance.State.currentLevelId ==
            "room5_level2", "second bay entry");
        yield return WaitFor(() => InkDialogueController.Instance.HasPlayedAutomaticDialogue(
            "mentor_purification_final_once"), "Mentor ester workup introduction");
        Assert.That(InkDialogueController.Instance.ActiveNpc?.name,
            Is.EqualTo("Mentor_Purification_Final"));
        Assert.That(InkDialogueController.Instance.HasPlayedAutomaticDialogue(
            "senior_chemist_d_room5_level2_once"), Is.False,
            "D should remain available for manual help and result checks without a second automatic introduction.");
        CloseDialogue();

        Transform second = GameObject.Find("Room5_Level2").transform;
        var secondBench = second.GetComponent<PurificationBenchController2D>();
        SpriteRenderer preFilterArt = Artwork(second, "WorkupPreFilter", "filter_amber");
        SpriteRenderer funnelArt = Artwork(second, "WorkupFunnel", "washfunnel");
        SpriteRenderer dryerArt = Artwork(second, "WorkupDryer", "drying_cartridge");
        SpriteRenderer distillationArt = Artwork(second, "WorkupDistillation", "distillation_amber");
        yield return WaitForChemistDToClearMentorAndArrive(second);
        Assert.That(second.Find("InspectResult"), Is.Null);
        Assert.That(second.Find("WorkupResultShelf"), Is.Not.Null);
        Assert.That(second.Find("ChemistDInspectionTable"), Is.Not.Null);
        ChooseWorkup(second, "PreFilterLever", 2); // USE, an unnecessary filter
        ChooseWorkup(second, "WashLever", 4); // strong hydroxide
        ChooseWorkup(second, "OutletLever", 1); // organic target layer
        ChooseWorkup(second, "DryingLever", 2); // USE
        ChooseWorkup(second, "DistillationLever", 2); // USE, unnecessary here
        Send(second);
        Transform funnel = second.Find("WorkupFunnel");
        Transform vialCarrier = null;
        SpriteRenderer workupPour = second.Find("Direct pour stream").GetComponent<SpriteRenderer>();
        yield return WaitFor(() => workupPour.enabled, "feed bottle pouring into the pre-filter");
        yield return WaitFor(() =>
        {
            vialCarrier = second.Find("WorkupPreFilter/WorkupPreFilterOut receiving tray");
            return vialCarrier != null &&
                Vector2.Distance(vialCarrier.position, funnel.position) < 0.04f;
        }, "the moving pre-filter bottle reaching the belt under the wash tap");
        SpriteRenderer washStream = funnel.Find("Wash tap stream").GetComponent<SpriteRenderer>();
        Assert.That(washStream.enabled, Is.False);
        yield return WaitFor(() => washStream.enabled, "the tap filling the moving bottle");
        Assert.That(Mathf.Abs(washStream.bounds.center.x - vialCarrier.position.x), Is.LessThan(0.04f));
        Transform dryer = second.Find("WorkupDryer");
        var dryerTread = dryer.Find("Dryer conveyor housing/Insert tread").GetComponent<SpriteRenderer>();
        Sprite dryerIdle = dryerTread.sprite;
        yield return WaitFor(() => vialCarrier != null && vialCarrier.gameObject.activeInHierarchy &&
            vialCarrier.position.x > funnel.position.x + 1.5f, "the same bottle leaving the wash tap");
        Assert.That(washStream.enabled, Is.False);
        yield return WaitFor(() => dryerTread.sprite != dryerIdle, "the dryer insert moving with the bottle");
        Transform waste = second.Find("AqueousWasteReceiver");
        yield return WaitFor(() => workupPour.enabled &&
            Mathf.Abs(workupPour.transform.position.x - waste.Find("Receiver flask").position.x) < 0.04f,
            "the waste bottle tilting into the clamped flask");
        Assert.That(secondBench.CurrentSample, Is.Null);
        Transform distiller = second.Find("WorkupDistillation");
        Transform glass = vialCarrier.Find("Carrier glass");
        yield return WaitFor(() => workupPour.enabled &&
            Mathf.Abs(workupPour.transform.position.x - dryer.position.x) < 0.04f,
            "the incoming bottle pouring into the dryer");
        Assert.That(Quaternion.Angle(glass.rotation, Quaternion.identity), Is.GreaterThan(90f));
        Transform dryerVial = null;
        yield return WaitFor(() =>
        {
            dryerVial = dryer.Find("WorkupDryerOut receiving tray/Carrier glass");
            return dryerVial != null;
        }, "the dryer filling its receiving vial");
        Assert.That(dryerVial, Is.Not.SameAs(glass));
        var distillerTread = distiller.Find("Distillation conveyor housing/Insert tread").GetComponent<SpriteRenderer>();
        Sprite distillerIdle = distillerTread.sprite;
        yield return WaitFor(() => distillerTread.sprite != distillerIdle,
            "the distillation insert moving with the bottle");
        yield return WaitFor(() => distiller.Find("Distillation decant artwork/Tipping distillation flask") != null &&
            workupPour.enabled, "the distillation flask pouring into a separate vial");
        Transform distillateVial = distiller.Find("WorkupDistillOut receiving tray/Carrier glass");
        Assert.That(distillateVial, Is.Not.Null);
        Assert.That(distillateVial, Is.Not.SameAs(dryerVial));
        Assert.That(dryerVial.parent.Find("Carrier fill").GetComponent<SpriteRenderer>().enabled, Is.False,
            "The feed bottle is visibly empty during distillation decant.");
        var pickup = second.Find("WorkupResultShelf");
        yield return WaitFor(() => pickup.Find("Transfer guide")?.gameObject.activeSelf == true,
            "result vial transfer across the guide");
        Assert.That(pickup.GetComponent<BoxCollider2D>().enabled, Is.False);
        yield return WaitForResult(secondBench);
        yield return null;
        Assert.That(pickup.Find("Vial"), Is.Not.Null, "The transferred vial must remain at the shelf.");
        Assert.That(pickup.Find("Vial/Carrier glass"), Is.SameAs(distillateVial),
            "The separate distillate vial should reach the table.");
        Assert.That(pickup.GetComponent<BoxCollider2D>().enabled, Is.True);
        Assert.That(funnelArt.sprite.name, Does.StartWith("washfunnel_two"));
        Assert.That(distillationArt.sprite.name, Does.StartWith("distillation_amber"));
        Assert.That(secondBench.LastResult.Outcome,
            Is.EqualTo(PurificationOutcome.EsterYieldAndWaste));
        Assert.That(secondBench.LastResult.IsChemicallyClean, Is.True);
        Assert.That(secondBench.LastResult.IsEfficient, Is.False);
        Transform[] returnTrays = System.Array.FindAll(second.GetComponentsInChildren<Transform>(),
            item => item.name == "Returned collection tray");
        Assert.That(returnTrays, Has.Length.EqualTo(2),
            "Both collection trays should remain visible after pulling back along the belt.");
        foreach (Transform tray in returnTrays)
            Assert.That(tray.Find("Carrier tray")?.gameObject.activeInHierarchy, Is.True);
        Present(second, "WorkupResultShelf");
        FinishDialogue();
        yield return WaitFor(() => secondBench.RunState == PurificationBenchRunState.Editing,
            "D wrong-route check");
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level2"), Is.False);

        ChooseWorkup(second, "PreFilterLever", 1); // BYPASS
        ChooseWorkup(second, "WashLever", 3); // bicarbonate
        ChooseWorkup(second, "DistillationLever", 1); // BYPASS
        Sprite idleDryer = dryerArt.sprite;
        Send(second);
        Assert.That(System.Array.TrueForAll(returnTrays, tray => tray == null || !tray.gameObject.activeSelf),
            Is.True, "The next run clears the previous run's returned trays.");
        yield return WaitFor(() => dryerArt.sprite != idleDryer, "drying cartridge animation");
        yield return WaitForResult(secondBench);
        Assert.That(preFilterArt.sprite.name, Is.EqualTo("filter_amber_mounted_0"));
        Assert.That(distillationArt.sprite.name, Is.EqualTo("distillation_amber_0"));
        Assert.That(funnelArt.sprite.name, Does.StartWith("washfunnel_one"));
        Assert.That(secondBench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.EsterPurified));
        Assert.That(GameObject.Find("ExitDoorToFinalChamber").GetComponent<LevelGate>()
            .IsUnlocked, Is.False);
        Present(second, "WorkupResultShelf");
        Assert.That(secondBench.RunState, Is.EqualTo(PurificationBenchRunState.Completed));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level2"), Is.True);
        FinishDialogue();
        yield return WaitFor(() => LevelProgressionManager.Instance.IsLevelCleared("room5_level2"),
            "D correct ester check");
        Assert.That(GameObject.Find("ExitDoorToFinalChamber").GetComponent<LevelGate>()
            .IsUnlocked, Is.True);
    }

    private static SpriteRenderer Artwork(Transform bay, string station, string sheet)
    {
        var renderer = bay.Find(station + "/StationArtwork")?.GetComponent<SpriteRenderer>();
        Assert.That(renderer, Is.Not.Null, station + " needs its artist animation.");
        Assert.That(renderer.sprite?.name, Does.StartWith(sheet));
        return renderer;
    }

    private static void ChooseAspirin(Transform bay, string path, int presses)
    {
        var control = bay.Find(path).GetComponent<PurificationWorldSelector2D>();
        for (int i = 0; i < presses; i++) control.Interact(null);
    }

    private static void ChooseWorkup(Transform bay, string path, int presses)
    {
        var control = bay.Find(path).GetComponent<PurificationEsterWorkupControl2D>();
        for (int i = 0; i < presses; i++) control.Interact(null);
    }

    private static void Send(Transform bay) =>
        bay.Find("SendSampleControl").GetComponent<PurificationWorldSend2D>().Interact(null);

    private static void Present(Transform bay, string shelf)
    {
        bay.Find(shelf).GetComponent<PurificationResultSample2D>().Interact(null);
        bay.Find("ChemistDInspectionTable").GetComponent<Room5InspectionTable2D>().Interact(null);
    }

    private static void PlacePlayer(PlayerController player, Vector2 point)
    {
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.linearVelocity = Vector2.zero; body.position = point; }
        player.transform.position = point;
        Physics2D.SyncTransforms();
    }

    private static IEnumerator WaitForResult(PurificationBenchController2D bench) =>
        WaitFor(() => bench.RunState == PurificationBenchRunState.AwaitingInspection,
            "visible conveyor playback");

    private static IEnumerator WaitForChemistDToClearMentorAndArrive(Transform second)
    {
        Transform chemist = GameObject.Find("SeniorChemistD").transform;
        Transform mentor = second.Find("Mentor_Purification_Final");
        Transform stand = second.Find("SeniorChemistDStand");
        GameObject nameLabel = chemist.Find("NameLabel").gameObject;
        float deadline = Time.realtimeSinceStartup + 25f;
        while (Vector2.Distance(chemist.position, stand.position) >= 0.03f ||
               !nameLabel.activeSelf)
        {
            Vector2 gap = chemist.position - mentor.position;
            Assert.That(Mathf.Abs(gap.x) > 1.1f || Mathf.Abs(gap.y) > 1.1f,
                Is.True, "D should walk around the Mentor, not through them.");
            if (Vector2.Distance(chemist.position, stand.position) >= 0.1f &&
                Vector2.Distance(chemist.position,
                    GameObject.Find("Room5_Level1").transform
                        .Find("SeniorChemistDStand").position) > 0.1f)
                Assert.That(nameLabel.activeSelf, Is.False,
                    "D's name label should clear the south wall during travel.");
            if (Time.realtimeSinceStartup > deadline)
                Assert.Fail("Timed out waiting for D arrival at second checking table.");
            yield return null;
        }
        Assert.That(nameLabel.activeSelf, Is.True,
            "D's name should return at the second checking table.");
    }

    private static IEnumerator WaitFor(Func<bool> ready, string checkpoint)
    {
        float deadline = Time.realtimeSinceStartup + 25f;
        while (!ready())
        {
            if (Time.realtimeSinceStartup > deadline)
                Assert.Fail("Timed out waiting for " + checkpoint + ".");
            yield return null;
        }
    }

    private static void CloseDialogue()
    {
        InkDialogueController.Instance?.EndDialogue();
        DialogueBoxUI.Instance?.HideDialogue();
    }

    private static void FinishDialogue()
    {
        InkDialogueController dialogue = InkDialogueController.Instance;
        Assert.That(dialogue, Is.Not.Null);
        for (int line = 0; line < 32 && dialogue.IsDialogueActive; line++)
            dialogue.AdvanceDialogue();
        Assert.That(dialogue.IsDialogueActive, Is.False,
            "Senior Chemist D's result check should end after its last line.");
    }
}
