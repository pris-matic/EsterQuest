using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RoomDividerSealPlayModeTests
{
    private const string ClosedDoorAtlas = "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets (3).png";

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
            Assert.That(door.GetComponent<SpriteRenderer>()?.enabled, Is.False,
                "The old square placeholder should not cover the wood door.");
            SpriteRenderer wood = door.Find("WoodDoorArt")?.GetComponent<SpriteRenderer>();
            Assert.That(wood, Is.Not.Null);
            Assert.That(wood.enabled, Is.True);
            Assert.That(wood.sprite.name,
                Is.EqualTo(room == "FunctionalGroupHall" ? "door_south_closed" : "door_west_closed"));
            Assert.That(AssetDatabase.GetAssetPath(wood.sprite), Is.EqualTo(ClosedDoorAtlas));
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
        yield return WaitFor(() => !SceneFlowManager.Instance.IsTransitioning);
        InkDialogueController.Instance?.EndDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        var barrier = FindInActiveScene<BoxCollider2D>("Room2Level1EntryDoor");
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);
        Assert.That(barrier != null, Is.True,
            "The Room 2 staging passage needs a solid doorway collider.");
        Transform door = barrier.transform;
        var visual = door.Find("WoodDoorArt")?.GetComponent<SpriteRenderer>();
        var openVisual = door.Find("OpenDoorArt")?.GetComponent<SpriteRenderer>();
        Assert.That(visual, Is.Not.Null);
        Assert.That(openVisual, Is.Not.Null);
        Assert.That(visual.sprite, Is.Not.Null);
        Assert.That(openVisual.sprite, Is.Not.Null);
        Assert.That(visual.sprite.name, Is.EqualTo("door_east_closed"));
        Assert.That(AssetDatabase.GetAssetPath(visual.sprite), Is.EqualTo(ClosedDoorAtlas));
        Assert.That(openVisual.sprite.name, Is.EqualTo("door_west_open"));
        Assert.That(openVisual.sprite.pivot.x, Is.EqualTo(0f).Within(0.01f));
        Assert.That(openVisual.sprite.pivot.y, Is.EqualTo(10f).Within(0.01f));
        Assert.That(openVisual.transform.position.x,
            Is.EqualTo(door.position.x + 0.225f).Within(0.02f));
        Assert.That(openVisual.transform.position.y,
            Is.EqualTo(barrier.transform.TransformPoint(
                barrier.offset + Vector2.up * barrier.size.y * 0.5f).y).Within(0.02f));
        Assert.That(door.position.x, Is.EqualTo(34.5f).Within(0.01f));
        Assert.That(door.position.y, Is.EqualTo(24.75f).Within(0.01f));
        var upperWall = FindInActiveScene<Transform>("Wall_Middle");
        var lowerWall = FindInActiveScene<Transform>("Wall_Middle5");
        Assert.That(upperWall != null && lowerWall != null, Is.True, "Check both door jamb walls.");
        Assert.That(door.position.x,
            Is.EqualTo(upperWall.position.x).Within(0.01f));
        Assert.That(door.position.x,
            Is.EqualTo(lowerWall.position.x).Within(0.01f));
        Assert.That(door.position.y + door.lossyScale.y / 2f,
            Is.EqualTo(upperWall.position.y - upperWall.lossyScale.y / 2f)
                .Within(0.01f));
        Assert.That(door.position.y - door.lossyScale.y / 2f,
            Is.EqualTo(lowerWall.position.y + lowerWall.lossyScale.y / 2f)
                .Within(0.01f));
        Assert.That(barrier.enabled && visual.enabled && !openVisual.enabled, Is.True,
            "The entry passage is closed before the Hub level is complete.");
        LevelProgressionManager.Instance.CompleteLevel("room1_level1");
        float openDeadline = Time.realtimeSinceStartup + 2f;
        while (barrier.enabled && Time.realtimeSinceStartup < openDeadline)
            yield return null;
        Assert.That(!barrier.enabled && !visual.enabled && openVisual.enabled, Is.True,
            "Completing the Hub level opens the staging passage.");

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
        PlaceChemistAtStand(chemist, "FirstBayStand");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.True);
        Assert.That(barrier.isTrigger, Is.False);
        Assert.That(visual.enabled, Is.True);
        Assert.That(openVisual.enabled, Is.False);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoEntrySealsWhenChemistLeadsAndPartyReachesSecondBay()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        LevelProgressionManager.Instance.CompleteLevel("room1_level1");
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        var entry = GameObject.Find("Room2Level1EntryDoor")
            .GetComponent<BoxCollider2D>();
        Assert.That(player && labmate && chemist && entry, Is.True);

        player.transform.position = new Vector3(36f, 24.75f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.transform.position = new Vector3(36f, 24.75f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(entry.enabled, Is.False);

        // A can reach 2-2 first. The player and labmate then cross the
        // entry passage and continue into that bay before its seal updates.
        LevelProgressionManager.Instance.CompleteLevel("room2_level1");
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level2");
        chemist.RefreshForProgression();
        PlaceChemistAtStand(chemist, "SecondBayStand");
        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>().TeleportTo(new Vector2(24.75f, 35f));
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(entry.enabled, Is.True,
            "The arrival passage must seal even after everyone has moved beyond 2-1.");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoPuzzleDoorsSealWhenTheRequiredActorsAreAlreadyAhead()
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
        var firstGate = GameObject.Find("GateToLevel2").GetComponent<LevelGate>();
        var secondGate = GameObject.Find("GateToLevel3").GetComponent<LevelGate>();
        Assert.That(player && labmate && chemist && firstGate && secondGate,
            Is.True);

        Transform exit = GameObject.Find("ExitDoorToEsterification").transform;
        var exitBarrier = exit.GetComponent<BoxCollider2D>();
        var exitClosed = exit.Find("WoodDoorArt").GetComponent<SpriteRenderer>();
        var exitOpen = exit.Find("OpenDoorArt").GetComponent<SpriteRenderer>();
        Assert.That(exitBarrier != null && exitBarrier.enabled && !exitBarrier.isTrigger, Is.True);
        Assert.That(exitClosed.enabled && !exitOpen.enabled, Is.True);

        LevelProgressionManager.Instance.CompleteLevel("room2_level1");
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level2");
        chemist.RefreshForProgression();
        PlaceChemistAtStand(chemist, "SecondBayStand");
        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.transform.position = new Vector3(26f, 35f, 0f);
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(firstGate.IsSealedBehind, Is.True,
            "The 2-1 door must close when A reached 2-2 first.");

        LevelProgressionManager.Instance.CompleteLevel("room2_level2");
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level3");
        player.transform.position = new Vector3(35f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>().TeleportTo(new Vector2(35.5f, 42.6f));
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(secondGate.IsSealedBehind, Is.True,
            "The 2-2 door must close after player and labmate reach 2-3.");
        Assert.That(exitBarrier.enabled && exitClosed.enabled && !exitOpen.enabled, Is.True,
            "Clearing the other bays cannot open the exit.");
        LevelProgressionManager.Instance.CompleteLevel("room2_level3");
        Assert.That(!exitBarrier.enabled && !exitClosed.enabled && exitOpen.enabled, Is.True,
            "The exit opens after the last bay clears.");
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
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level2");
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
        PlaceChemistAtStand(chemist, "SecondBayStand");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(barrier.enabled, Is.True,
            "The 2-1 divider closes after all three enter 2-2.");
        Assert.That(gate.IsSealedBehind, Is.True);
        Assert.That(LevelProgressionManager.Instance.State.currentLevelId,
            Is.EqualTo("room2_level2"),
            "The bottom divider must seal while the player is still in 2-2.");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoPuzzleDividerClosesAfterLabmateMovesBeyondSecondChamber()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => LevelProgressionManager.Instance != null);
        LevelProgressionManager.Instance.State.Reset();
        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");

        // Scene activation can precede the gate's runtime setup by a frame.
        LevelGate gate = null;
        RoomCameraZone2D secondZone = null;
        float deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline)
        {
            gate = FindInActiveScene<LevelGate>("GateToLevel2");
            secondZone = FindInActiveScene<RoomCameraZone2D>("CameraZone_room2_2");
            if (SceneFlowManager.Instance != null &&
                !SceneFlowManager.Instance.IsTransitioning &&
                gate != null && secondZone != null) break;
            yield return null;
        }
        InkDialogueController.Instance?.EndDialogue();

        var player = Object.FindAnyObjectByType<PlayerController>();
        var labmate = Object.FindAnyObjectByType<FellowLabmateDirector2D>();
        var chemist = Object.FindAnyObjectByType<Room2ChemistADirector2D>();
        Assert.That(gate, Is.Not.Null, "Room 2's first puzzle gate must be present after arrival.");
        Assert.That(player, Is.Not.Null);
        Assert.That(labmate, Is.Not.Null);
        Assert.That(chemist, Is.Not.Null);
        Assert.That(secondZone, Is.Not.Null);
        Assert.That(gate.GetComponent<ChamberGateSeal2D>(), Is.Not.Null);
        yield return WaitFor(() => LevelProgressionManager.Instance != null);
        LevelProgressionManager.Instance.CompleteLevel("room2_level1");

        chemist.transform.position = new Vector3(26f, 29f, 0f);
        player.transform.position = new Vector3(26f, 35f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(26f, 29f));
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(gate.IsSealedBehind, Is.False);

        // The player and labmate have crossed this divider and later moved
        // through the next one while A was still catching up. The labmate is
        // north of this gate but outside room2_2's camera activation zone.
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level2");
        LevelProgressionManager.Instance.CompleteLevel("room2_level2");
        LevelProgressionManager.Instance.SetCurrentLocation(
            "room2", "room2_level3");
        player.transform.position = new Vector3(35f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(35f, 44f));
        Physics2D.SyncTransforms();
        Assert.That(secondZone.Contains(labmate.transform.position), Is.False);
        Assert.That(labmate.transform.position.y,
            Is.GreaterThan(gate.transform.position.y + 1f));
        yield return null;
        Assert.That(gate.IsSealedBehind, Is.False,
            "The bottom divider must wait for Senior Chemist A.");

        chemist.RefreshForProgression();
        PlaceChemistAtStand(chemist, "SecondBayStand");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(gate.IsSealedBehind, Is.True,
            "The bottom divider must close after all three clear it, even after the labmate advances past room2_2.");
        Assert.That(labmate.transform.position.x, Is.GreaterThan(33.5f),
            "Sealing the bottom divider must not pull the labmate back from 2-3.");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RoomTwoPuzzleDividersWaitForTheLabmateToWalkThrough()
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

        LevelProgressionManager.Instance.CompleteLevel("room1_level1");
        LevelProgressionManager.Instance.CompleteLevel("room2_level1");
        player.transform.position = new Vector3(28f, 37f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(17f, 26f));
        chemist.RefreshForProgression();
        PlaceChemistAtStand(chemist, "SecondBayStand");
        LevelProgressionManager.Instance.SetCurrentLocation("room2", "room2_level2");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(firstGate.IsSealedBehind, Is.False);
        yield return WatchLabmateWalkToDivider(firstGate, labmate);
        Assert.That(firstGate.IsSealedBehind, Is.True,
            "The 2-1 to 2-2 divider must not wait forever for a stalled labmate.");
        var firstGateArt = firstGate.transform.Find("WoodDoorArt").GetComponent<SpriteRenderer>();
        Assert.That(firstGateArt.sprite.name, Is.EqualTo("door_south_closed"));
        Assert.That(AssetDatabase.GetAssetPath(firstGateArt.sprite), Is.EqualTo(ClosedDoorAtlas));
        Assert.That(labmate.transform.position.y, Is.GreaterThan(33f),
            "Move the labmate into 2-2 before closing the door.");

        var sealedArt = secondGate.transform.Find("WoodDoorArt").GetComponent<SpriteRenderer>();
        var openLeaf = secondGate.transform.Find("OpenDoorArt").GetComponent<SpriteRenderer>();
        Assert.That(sealedArt.sprite.name, Is.EqualTo("door_east_closed"));
        LevelProgressionManager.Instance.CompleteLevel("room2_level2");
        Assert.That(openLeaf.enabled && !sealedArt.enabled, Is.True);
        player.transform.position = new Vector3(37f, 44f, 0f);
        player.GetComponent<Rigidbody2D>().position = player.transform.position;
        labmate.GetComponent<FellowLabmateFollower2D>()
            .TeleportTo(new Vector2(17f, 40f));
        LevelProgressionManager.Instance.SetCurrentLocation("room2", "room2_level3");
        Physics2D.SyncTransforms();
        yield return null;
        Assert.That(secondGate.IsSealedBehind, Is.False);
        yield return WatchLabmateWalkToDivider(secondGate, labmate);
        Assert.That(secondGate.IsSealedBehind, Is.True,
            "The 2-2 to 2-3 divider must not wait forever for a stalled labmate.");
        Assert.That(sealedArt.enabled && !openLeaf.enabled, Is.True);
        Assert.That(sealedArt.sprite.name, Is.EqualTo("door_west_closed"));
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
        Transform checkingStand = GameObject.Find("Room4_Level2")
            ?.transform.Find("InspectionTable/ChemistStand");
        Assert.That(checkingStand, Is.Not.Null);
        yield return WaitFor(() => Vector2.Distance(chemist.transform.position,
            checkingStand.position) < 0.1f);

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

    private static T FindInActiveScene<T>(string name) where T : Component
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded) return null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root == null) continue;
            foreach (T component in root.GetComponentsInChildren<T>(true))
                if (component != null && component.name == name) return component;
        }
        return null;
    }

    private static IEnumerator WaitFor(System.Func<bool> predicate)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(predicate(), Is.True);
    }

    private static IEnumerator WatchLabmateWalkToDivider(
        LevelGate gate, FellowLabmateDirector2D labmate)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        Vector2 previous = labmate.transform.position;
        while (!gate.IsSealedBehind && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            Vector2 current = labmate.transform.position;
            Assert.That(Vector2.Distance(previous, current),
                Is.LessThanOrEqualTo(3.6f * Time.deltaTime + 0.18f),
                "The labmate must walk through the divider.");
            previous = current;
        }
    }

    private static void PlaceChemistAtStand(Room2ChemistADirector2D chemist,
        string standName)
    {
        Transform stand = FindInActiveScene<Transform>(standName);
        Assert.That(stand, Is.Not.Null);
        chemist.transform.position = stand.position;
    }
}
