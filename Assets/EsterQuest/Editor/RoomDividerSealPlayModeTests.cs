using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RoomDividerSealPlayModeTests
{
    [TestCase("FunctionalGroupHall", 0f, -1.5f)]
    [TestCase("EsterificationChambers", -3f, 0f)]
    [TestCase("ReactionSetupWing", -3f, 0f)]
    public void DestinationEntranceHasAClosedDoorBehindTheSpawn(
        string room, float offsetX, float offsetY)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/" + room + ".unity", OpenSceneMode.Additive);
        try
        {
            Transform spawn = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                    if (child.CompareTag("PlayerSpawn")) spawn = child;
            Assert.That(spawn, Is.Not.Null);
            Transform door = spawn.Find("EntranceDoorClosed");
            Assert.That(door, Is.Not.Null, room + " must show the entrance closing behind arrival.");
            Assert.That(door.localPosition.x, Is.EqualTo(offsetX).Within(0.01f));
            Assert.That(door.localPosition.y, Is.EqualTo(offsetY).Within(0.01f));
            Assert.That(door.GetComponent<SpriteRenderer>()?.enabled, Is.True);
            BoxCollider2D barrier = door.GetComponent<BoxCollider2D>();
            Assert.That(barrier, Is.Not.Null);
            Assert.That(barrier.enabled && !barrier.isTrigger, Is.True);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [UnityTest]
    public IEnumerator RoomTwoFirstPassageWaitsForPlayerLabmateAndChemistA()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        var door = GameObject.Find("Room2Level1EntryDoor");
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);
        Assert.That(door, Is.Not.Null,
            "The open gap between the Room 2 staging area and first puzzle needs a door.");
        var barrier = door.GetComponent<BoxCollider2D>();
        var visual = door.GetComponent<SpriteRenderer>();
        Assert.That(barrier, Is.Not.Null);
        Assert.That(visual, Is.Not.Null);
        Assert.That(door.transform.position.x, Is.EqualTo(34.5f).Within(0.01f));
        Assert.That(door.transform.position.y, Is.EqualTo(24.75f).Within(0.01f));
        var upperWall = GameObject.Find("Wall_Middle").transform;
        var lowerWall = GameObject.Find("Wall_Middle5").transform;
        Assert.That(door.transform.position.x,
            Is.EqualTo(upperWall.position.x).Within(0.01f));
        Assert.That(door.transform.position.x,
            Is.EqualTo(lowerWall.position.x).Within(0.01f));
        Assert.That(door.transform.position.y + door.transform.lossyScale.y / 2f,
            Is.EqualTo(upperWall.position.y - upperWall.lossyScale.y / 2f)
                .Within(0.01f));
        Assert.That(door.transform.position.y - door.transform.lossyScale.y / 2f,
            Is.EqualTo(lowerWall.position.y + lowerWall.lossyScale.y / 2f)
                .Within(0.01f));
        Assert.That(barrier.enabled, Is.False, "The entrance must start open.");
        Assert.That(visual.enabled, Is.False);

        labmate.transform.position = new Vector3(36f, 24.75f, 0f);
        player.transform.position = new Vector3(36f, 24.75f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False);

        player.transform.position = new Vector3(33f, 24.75f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The door must wait until the labmate clears the passage.");

        labmate.transform.position = new Vector3(33f, 24.75f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The entry passage must remain open while Chemist A is in 2-0.");

        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level1");
        chemist.RefreshForProgression();
        Assert.That(chemist.CatchUpToFirstBay(), Is.True);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.True);
        Assert.That(barrier.isTrigger, Is.False);
        Assert.That(visual.enabled, Is.True);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoUpperDividerWaitsForLabmateInDestinationChamber()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var barrier = GameObject.Find("GateToLevel3").GetComponent<BoxCollider2D>();
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        player.transform.position = new Vector3(24f, 40f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.transform.position = new Vector3(43f, 20f, 0f);
        Physics2D.SyncTransforms();
        yield return null;

        LevelProgressionManager.Instance.CompleteLevel("room2_level2");
        Assert.That(barrier.enabled, Is.False);
        player.transform.position = new Vector3(35f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The labmate is east of the gate but still downstairs in 2-1.");

        labmate.transform.position = new Vector3(35f, 44f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.True);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoPuzzleDividerClosesEvenIfSourceWasNotObserved()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();
        yield return null;

        var gate = GameObject.Find("GateToLevel2").GetComponent<LevelGate>();
        var barrier = gate.GetComponent<BoxCollider2D>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);

        Assert.That(gate.GetComponent<ChamberGateSeal2D>(), Is.Not.Null);

        LevelProgressionManager.Instance.CompleteLevel("room2_level1");
        Assert.That(barrier.enabled, Is.False);

        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.transform.position = new Vector3(26f, 29f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The 2-1 divider stays open until the labmate clears it.");

        labmate.transform.position = new Vector3(26f, 35f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The 2-1 divider must wait while Chemist A is downstairs.");

        chemist.RefreshForProgression();
        Assert.That(chemist.CatchUpToSecondBay(), Is.True);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.True,
            "The 2-1 divider closes after all three enter 2-2.");
        Assert.That(gate.IsSealedBehind, Is.True);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoPuzzleDividerStillClosesAfterPlayerMovesFartherAhead()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();

        var gate = GameObject.Find("GateToLevel2").GetComponent<LevelGate>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        LevelProgressionManager.Instance.CompleteLevel("room2_level1");

        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(26f, 29f));
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(gate.IsSealedBehind, Is.False);

        // The player has crossed the divider, then moved farther forward
        // before the NPCs reached the second bay.
        player.transform.position = new Vector3(35f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(26f, 35f));
        chemist.RefreshForProgression();
        Assert.That(chemist.CatchUpToSecondBay(), Is.True);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(gate.IsSealedBehind, Is.True,
            "The prior divider must close after everyone crosses even if the player has advanced again.");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoBothPuzzleDividersCatchUpAStalledLabmateBeforeSealing()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();
        yield return null;

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        var firstGate = GameObject.Find("GateToLevel2").GetComponent<LevelGate>();
        var secondGate = GameObject.Find("GateToLevel3").GetComponent<LevelGate>();
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);

        LevelProgressionManager.Instance.CompleteLevel("room2_level1");
        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(26f, 29f));
        chemist.RefreshForProgression();
        Assert.That(chemist.CatchUpToSecondBay(), Is.True);
        LevelProgressionManager.Instance.SetCurrentLocation("room2", "room2_level2");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(firstGate.IsSealedBehind, Is.False);
        yield return HoldLabmateBehindUntilSealed(firstGate, labmate,
            new Vector2(26f, 29f), 3.5f);
        Assert.That(firstGate.IsSealedBehind, Is.True,
            "The 2-1 to 2-2 divider must not wait forever for a stalled labmate.");
        Assert.That(labmate.transform.position.y, Is.GreaterThan(33f),
            "Move the labmate into 2-2 before closing the door.");

        LevelProgressionManager.Instance.CompleteLevel("room2_level2");
        player.transform.position = new Vector3(35f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(24f, 40f));
        LevelProgressionManager.Instance.SetCurrentLocation("room2", "room2_level3");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(secondGate.IsSealedBehind, Is.False);
        yield return HoldLabmateBehindUntilSealed(secondGate, labmate,
            new Vector2(24f, 40f), 3.5f);
        Assert.That(secondGate.IsSealedBehind, Is.True,
            "The 2-2 to 2-3 divider must not wait forever for a stalled labmate.");
        Assert.That(labmate.transform.position.x, Is.GreaterThan(33.5f),
            "Move the labmate into 2-3 before closing the door.");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomFourDividerClosesAfterPlayerAndLabmateCross()
    {
        yield return new EnterPlayMode();
        yield return VerifyRoomFourDividerInPlayMode();
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomFourDividerWaitsForChemistColliderClearance()
    {
        yield return new EnterPlayMode();
        yield return VerifyRoomFourColliderClearanceInPlayMode();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyRoomFourColliderClearanceInPlayMode()
    {
        LevelGate gate = null;
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        yield return WaitFor(() => SceneFlowManager.Instance != null &&
            !SceneFlowManager.Instance.IsTransitioning);
        InkDialogueController.Instance?.EndDialogue();

        yield return WaitFor(() =>
        {
            GameObject gateObject = GameObject.Find("GateToLevel2");
            gate = gateObject != null ? gateObject.GetComponent<LevelGate>() : null;
            return gate != null;
        });
        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room4ChemistCPlacement2D>();
        Assert.That(gate, Is.Not.Null);
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);

        LevelProgressionManager.Instance.CompleteLevel("room4_level1");
        Time.timeScale = 0f;
        chemist.transform.position = new Vector3(19.03f, 0f, 0f);
        player.transform.position = new Vector3(21f, 0f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.transform.position = new Vector3(21f, -2f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        bool sealedTooEarly = gate.IsSealedBehind;
        Time.timeScale = 1f;
        Assert.That(sealedTooEarly, Is.False,
            "The divider must stay open until C's padded collider clears it.");

        Time.timeScale = 0f;
        chemist.transform.position = new Vector3(19.3f, 0f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        bool sealedAfterClearance = gate.IsSealedBehind;
        Time.timeScale = 1f;
        Assert.That(sealedAfterClearance, Is.True);
    }

    private static IEnumerator VerifyRoomFourDividerInPlayMode()
    {
        LevelGate gate = null;
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        yield return WaitFor(() => SceneFlowManager.Instance != null &&
            !SceneFlowManager.Instance.IsTransitioning);
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() =>
        {
            GameObject gateObject = GameObject.Find("GateToLevel2");
            gate = gateObject != null ? gateObject.GetComponent<LevelGate>() : null;
            return gate != null;
        });
        Assert.That(gate, Is.Not.Null);
        var barrier = gate.GetComponent<BoxCollider2D>();
        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);

        LevelProgressionManager.Instance.CompleteLevel("room4_level1");
        Assert.That(barrier.enabled, Is.False, "A completed divider first opens toward 4-2.");
        labmate.transform.position = new Vector3(0f, 0f, 0f);
        player.transform.position = new Vector3(20f, 0f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.False,
            "The door must stay open while the labmate is still behind it.");

        labmate.transform.position = new Vector3(21f, 0f, 0f);
        Physics2D.SyncTransforms();
        yield return WaitFor(() => gate.IsSealedBehind);
        var chemist = Object.FindAnyObjectByType<Room4ChemistCPlacement2D>();
        Assert.That(chemist, Is.Not.Null);
        Assert.That(chemist.transform.position.x, Is.GreaterThan(19.5f),
            "Senior Chemist C must reach 4-2 before the divider closes.");
        Assert.That(barrier.enabled, Is.True,
            "The used divider must prevent return to the previous chamber.");

        SceneFlowManager.Instance.TransitionToRoom("IntroductionHub");
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => SceneFlowManager.Instance != null &&
            !SceneFlowManager.Instance.IsTransitioning);
        InkDialogueController.Instance?.EndDialogue();
        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        yield return WaitFor(() => SceneFlowManager.Instance != null &&
            !SceneFlowManager.Instance.IsTransitioning);
        yield return null;
        Assert.That(GameObject.Find("GateToLevel2")
            .GetComponent<BoxCollider2D>().enabled, Is.False,
            "A revisit starts at 4-1 and reopens the already-cleared forward route.");
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != name &&
               Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
    }

    private static IEnumerator WaitFor(System.Func<bool> predicate)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(predicate(), Is.True);
    }

    private static IEnumerator HoldLabmateBehindUntilSealed(
        LevelGate gate, FellowLabmateDirector2D labmate,
        Vector2 sourcePosition, float seconds)
    {
        float deadline = Time.time + seconds;
        var follower = labmate.GetComponent<FellowLabmateFollower2D>();
        while (!gate.IsSealedBehind && Time.time < deadline)
        {
            follower.TeleportTo(sourcePosition);
            Physics2D.SyncTransforms();
            yield return null;
        }
    }
}
