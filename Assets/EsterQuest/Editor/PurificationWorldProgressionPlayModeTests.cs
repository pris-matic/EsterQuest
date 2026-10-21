using System;
using System.Collections;
using NUnit.Framework;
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
        var firstBench = first.GetComponent<PurificationBenchController2D>();
        ChooseAspirin(first, "SourceStation/FeedSelector", 1);
        ChooseAspirin(first, "CoolingStation/CoolOutletSelector", 1);
        ChooseAspirin(first, "FilterStation/FilterOutletSelector", 1);
        Send(first);
        yield return WaitForResult(firstBench);
        Assert.That(firstBench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.AspirinIsolated));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.False);
        Present(first, "ProductCollectionSlot");
        Assert.That(firstBench.RunState, Is.EqualTo(PurificationBenchRunState.Presenting));
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.False,
            "Starting D's conversation must not grant progress.");
        DialogueBoxUI.Instance.HideDialogue();
        Assert.That(firstBench.RunState, Is.EqualTo(PurificationBenchRunState.AwaitingPresentation),
            "Closing D's check early must leave the same jar available to present again.");
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level1"), Is.False,
            "Closing D's check early must not clear the room.");
        Present(first, "ProductCollectionSlot");
        Assert.That(firstBench.RunState, Is.EqualTo(PurificationBenchRunState.Presenting));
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
        yield return WaitForResult(secondBench);
        Assert.That(secondBench.LastResult.Outcome,
            Is.EqualTo(PurificationOutcome.EsterYieldAndWaste));
        Assert.That(secondBench.LastResult.IsChemicallyClean, Is.True);
        Assert.That(secondBench.LastResult.IsEfficient, Is.False);
        Present(second, "WorkupResultShelf");
        FinishDialogue();
        yield return WaitFor(() => secondBench.RunState == PurificationBenchRunState.Editing,
            "D wrong-route check");
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level2"), Is.False);

        ChooseWorkup(second, "PreFilterLever", 1); // BYPASS
        ChooseWorkup(second, "WashLever", 3); // bicarbonate
        ChooseWorkup(second, "DistillationLever", 1); // BYPASS
        Send(second);
        yield return WaitForResult(secondBench);
        Assert.That(secondBench.LastResult.Outcome, Is.EqualTo(PurificationOutcome.EsterPurified));
        Assert.That(GameObject.Find("ExitDoorToFinalChamber").GetComponent<LevelGate>()
            .IsUnlocked, Is.False);
        Present(second, "WorkupResultShelf");
        Assert.That(LevelProgressionManager.Instance.IsLevelCleared("room5_level2"), Is.False);
        FinishDialogue();
        yield return WaitFor(() => LevelProgressionManager.Instance.IsLevelCleared("room5_level2"),
            "D correct ester check");
        Assert.That(GameObject.Find("ExitDoorToFinalChamber").GetComponent<LevelGate>()
            .IsUnlocked, Is.True);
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
