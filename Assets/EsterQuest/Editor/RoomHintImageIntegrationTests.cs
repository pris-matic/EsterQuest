using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RoomHintImageIntegrationTests
{
    private const string ArtDirectory = "Assets/EsterQuest/OwnAssets/RoomHints";
    private const string CatalogPath =
        "Assets/EsterQuest/Resources/RoomHintCatalog.asset";
    private const string BoardAtlasPath =
        "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets.png";
    private const string ResearchWingMapThought =
        "A map of the whole wing? I wonder where these arrows lead.";

    private static readonly string[] RequiredKeys = {
        "disc_lesson_note",
        "disc_lesson_table",
        "ResearchNote_CarboxylicAcid",
        "ResearchNote_FunctionGroups",
        "ResearchNote_ComplexStructures",
        "disc_room3_scent_hint_level1",
        "disc_room3_scent_hint_level2",
        "disc_room3_scent_hint_level3",
        "hint_room4_level1_wall",
        "hint_room4_level2_wall",
        "hint_room5_aspirin_chain",
        "hint_room5_aspirin_chain_repeat",
        "hint_room5_extraction_chain",
        "hint_room5_extraction_chain_repeat",
        "hint_room6_general",
        "hint_room6_station3",
        "hint_room6_station4",
        "hint_room6_station5"
    };

    [Test]
    public void EveryReviewedBoardHasA1200By800SpriteInTheRoomHintsFolder()
    {
        RoomHintCatalog catalog = AssetDatabase.LoadAssetAtPath<RoomHintCatalog>(
            CatalogPath);
        Assert.That(catalog, Is.Not.Null);
        Assert.That(Directory.GetFiles(ArtDirectory, "*.png").Length,
            Is.EqualTo(RequiredKeys.Length));
        foreach (string key in RequiredKeys)
        {
            Sprite sprite = catalog.Find(key);
            Assert.That(sprite, Is.Not.Null, key);
            Assert.That(sprite.texture.width, Is.EqualTo(1200), key);
            Assert.That(sprite.texture.height, Is.EqualTo(800), key);
            Assert.That(AssetDatabase.GetAssetPath(sprite),
                Does.StartWith(ArtDirectory + "/"), key);
        }
    }

    [TestCase("IntroductionHub", 1)]
    [TestCase("FunctionalGroupHall", 3)]
    [TestCase("EsterificationChambers", 3)]
    [TestCase("ReactionSetupWing", 2)]
    [TestCase("PurificationLab", 2)]
    [TestCase("AspirinApplicationChamber", 4)]
    public void EveryInteractiveHintUsesItsWallOrientationAndOwnPopup(string room, int expectedCount)
    {
        var corkboard = AssetDatabase.LoadAllAssetsAtPath(BoardAtlasPath)
            .OfType<Sprite>().Single(sprite => sprite.name == "backgroundAssets_3");
        var catalog = AssetDatabase.LoadAssetAtPath<RoomHintCatalog>(CatalogPath);
        var scene = EditorSceneManager.OpenScene($"Assets/EsterQuest/Scenes/Rooms/{room}.unity",
            OpenSceneMode.Additive);
        RoomHintImageUI viewer = null;
        try
        {
            var keys = new HashSet<string>();
            foreach (var item in scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<InteractableObject>()))
            {
                var serialized = new SerializedObject(item);
                string key = item switch
                {
                    RoomHintBoard2D board => board.HintKey,
                    PurificationHintBoard2D => serialized.FindProperty("entryId").stringValue,
                    _ => serialized.FindProperty("journalEntryId").stringValue
                };
                if (key == "disc_lesson_table" || !RequiredKeys.Contains(key)) continue;

                Assert.That(item is RoomHintBoard2D or PurificationHintBoard2D, Is.True,
                    $"{key} uses the regular note dialogue path.");
                if (item is RoomHintBoard2D hint)
                {
                    Assert.That(serialized.FindProperty("interactionMessage").stringValue,
                        Is.Empty, key);
                    hint.Interact(null);
                    viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
                    Assert.That(viewer?.CurrentImage, Is.SameAs(catalog.Find(key)), key);
                    Assert.That(viewer.transform.Find("PlayerThought"), Is.Null, key);
                    Assert.That(DialogueBoxUI.Instance?.IsOpen == true, Is.False, key);
                    viewer.Close();
                }
                Assert.That(keys.Add(key), Is.True, key);
                Assert.That(catalog.Find(key), Is.Not.Null, key);
                Assert.That(item.GetComponent<Collider2D>(), Is.Not.Null, item.name);
                var renderers = item.GetComponentsInChildren<SpriteRenderer>()
                    .Where(renderer => renderer.enabled).ToArray();
                bool side = room == "FunctionalGroupHall" &&
                    key is "ResearchNote_CarboxylicAcid" or "ResearchNote_FunctionGroups";
                SpriteRenderer boardFace = renderers.Single(renderer => renderer.name != "WallBracket");
                Bounds boardBounds = boardFace.bounds;
                if (side)
                {
                    bool east = key == "ResearchNote_CarboxylicAcid";
                    string wallName = east ? "WallRun_Inner_Wall_Middle5_WestRim" : "WallRun_OuterWestRim";
                    Transform wall = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<Transform>())
                        .Single(transform => transform.name == wallName);
                    Bounds wallBounds = wall.GetComponent<SpriteRenderer>().bounds;
                    Assert.That(boardBounds.min.x, Is.GreaterThanOrEqualTo(wallBounds.min.x), key);
                    Assert.That(boardBounds.max.x, Is.LessThanOrEqualTo(wallBounds.max.x), key);
                    Assert.That(boardBounds.min.y, Is.GreaterThanOrEqualTo(wallBounds.min.y), key);
                    Assert.That(boardBounds.max.y, Is.LessThanOrEqualTo(wallBounds.max.y), key);
                    Assert.That(renderers, Has.Length.EqualTo(1), key);
                    Assert.That(boardFace.sprite.name, Is.EqualTo("roomHintWallProfile"), key);
                    Assert.That(boardFace.flipX, Is.EqualTo(east), key);
                }
                else
                {
                    Assert.That(renderers, Has.Length.EqualTo(1), key);
                    Assert.That(boardFace.sprite, Is.SameAs(corkboard), key);
                    Assert.That(boardBounds.size.x, Is.EqualTo(2.4f).Within(0.01f), key);
                }
                Assert.That(Vector2.Dot(boardFace.transform.up, Vector2.up), Is.GreaterThan(0.99f), key);
                foreach (string legacyName in new[] { "BoardLabel", "Title" })
                {
                    Transform label = item.transform.Find(legacyName);
                    if (label != null) Assert.That(label.gameObject.activeSelf, Is.False, key);
                }
            }
            Assert.That(keys.Count, Is.EqualTo(expectedCount), room);
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [UnityTest]
    public IEnumerator HubWallHintOpensFromTheFloorAndClosesWithoutDialogue()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForHintTest(() => SceneManager.GetActiveScene().name == "IntroductionHub" &&
            InkDialogueController.Instance?.HasPlayedAutomaticDialogue("mentor_intro_once") == true &&
            DialogueBoxUI.Instance != null && JournalManager.Instance != null);
        InkDialogueController ink = InkDialogueController.Instance;
        if (ink.IsDialogueActive) ink.EndDialogue();
        if (DialogueBoxUI.Instance.IsOpen) DialogueBoxUI.Instance.HideDialogue();

        RoomHintBoard2D board = Object.FindObjectsByType<RoomHintBoard2D>(FindObjectsSortMode.None)
            .SingleOrDefault(item => item.gameObject.scene.name == "IntroductionHub");
        Assert.That(board, Is.Not.Null, "The old north-wall note should use the hint interaction.");
        Assert.That(board.transform.position.x, Is.EqualTo(19.3f).Within(0.05f));
        BoxCollider2D reach = board.GetComponent<BoxCollider2D>();
        Assert.That(reach.isTrigger, Is.True);
        Assert.That(reach.bounds.min.y, Is.LessThan(7.3f), "The player reads it from the floor.");
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        Vector3 approach = new Vector3(board.transform.position.x, reach.bounds.min.y + 0.25f);
        player.transform.position = approach;
        player.GetComponent<Rigidbody2D>().position = approach;
        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();
        yield return null;

        PlayerInteractor2D interactor = player.GetComponentInChildren<PlayerInteractor2D>();
        var focusField = typeof(PlayerInteractor2D).GetField("currentInteractable",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.That(focusField.GetValue(interactor), Is.SameAs(board), "The board takes focus from the aisle.");

        // Run the interaction selected by E without depending on Game-view keyboard focus.
        typeof(PlayerInteractor2D).GetMethod("TryInteract",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(interactor, null);
        Assert.That(RoomHintImageUI.IsShowing, Is.True);
        var viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
        Assert.That(viewer.CurrentImage, Is.SameAs(RoomHintCatalog.Load().Find("disc_lesson_note")));
        Assert.That(viewer.transform.Find("PlayerThought"), Is.Null);
        Assert.That(DialogueBoxUI.Instance.IsOpen, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.True);
        Assert.That(JournalManager.Instance.IsEntryUnlocked("disc_lesson_note"), Is.True);

        viewer.Close();
        Assert.That(RoomHintImageUI.IsShowing, Is.False);
        Assert.That(interactor.IsInteractionLocked, Is.False);
        Assert.That(DialogueBoxUI.Instance.IsOpen, Is.False);
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator ExitHintTestPlayMode()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator HubLessonTableFramesTheFirstThoughtAndReopensAsAnImage()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForHintTest(() => SceneManager.GetActiveScene().name == "IntroductionHub" &&
            InkDialogueController.Instance?.HasPlayedAutomaticDialogue("mentor_intro_once") == true &&
            DialogueBoxUI.Instance != null && JournalManager.Instance != null);
        InkDialogueController ink = InkDialogueController.Instance;
        if (ink.IsDialogueActive) ink.EndDialogue();
        DialogueBoxUI dialogue = DialogueBoxUI.Instance;
        if (dialogue.IsOpen) dialogue.HideDialogue();
        InteractableObject table = Object.FindObjectsByType<InteractableObject>()
            .Single(item => item.gameObject.scene.name == "IntroductionHub" &&
                new SerializedObject(item).FindProperty("journalEntryId")?.stringValue == "disc_lesson_table");
        PlayerController player = Object.FindAnyObjectByType<PlayerController>();
        table.Interact(null);

        Assert.That(dialogue.IsOpen, Is.True);
        Assert.That(RoomHintImageUI.IsShowing, Is.False);
        Assert.That(dialogue.GetComponentsInChildren<TMP_Text>()
            .Any(text => text.text == ResearchWingMapThought), Is.True);
        var artwork = dialogue.transform.Find("InspectionArtwork").GetComponent<UnityEngine.UI.Image>();
        Assert.That(artwork.sprite, Is.SameAs(RoomHintCatalog.Load().Find("disc_lesson_table")));
        Assert.That(artwork.rectTransform.rect.width, Is.GreaterThan(artwork.rectTransform.rect.height));
        Assert.That(player.enabled, Is.False);
        Assert.That(JournalManager.Instance.IsEntryUnlocked("disc_lesson_table"), Is.True);
        dialogue.HideDialogue();
        Assert.That(player.enabled, Is.True);

        table.Interact(null);
        Assert.That(RoomHintImageUI.IsShowing, Is.True);
        Assert.That(dialogue.IsOpen, Is.False);
        Object.FindAnyObjectByType<RoomHintImageUI>().Close();
        yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForHintTest(System.Func<bool> observed)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        while (!observed() && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.That(observed(), Is.True);
    }

    [Test]
    public void IntroductionHubTablesHaveIllustratedArtAndKeepSolidHitboxes()
    {
        const string path = "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            Transform interactables = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.name == "InteractableObjects");
            Transform chemical = interactables.Find("ChemicalTable");
            Transform lesson = interactables.Find("LessonTable");
            foreach (Transform table in new[] { chemical, lesson })
            {
                Assert.That(table, Is.Not.Null);
                BoxCollider2D footprint = table.GetComponent<BoxCollider2D>();
                Assert.That(footprint, Is.Not.Null, table.name);
                Assert.That(footprint.isTrigger, Is.False, table.name);
                Assert.That(table.GetComponent<FurnitureOccluder2D>(), Is.Not.Null, table.name);
                float expectedDepth = table == chemical ? 1.0044f : 2.0736f;
                Assert.That(footprint.size.y, Is.EqualTo(expectedDepth).Within(0.002f), table.name);
                float expectedOffset = table == chemical ? -0.1878f : -0.1632f;
                Assert.That(footprint.offset.y, Is.EqualTo(expectedOffset).Within(0.002f), table.name);
                Assert.That(table.GetComponent<SpriteRenderer>().enabled,
                    Is.False, table.name + " still shows the orange placeholder");
                Assert.That(table.GetComponentsInChildren<SpriteRenderer>(true).Length,
                    Is.GreaterThan(1), table.name);
            }

            string[] chemicalSprites = chemical.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(item => item.transform != chemical)
                .Select(item => item.sprite.name).ToArray();
            Assert.That(chemicalSprites, Does.Contain("room1ChemicalTable"));
            Assert.That(chemicalSprites, Does.Contain("tinyAssets_11"));
            Assert.That(chemicalSprites, Does.Contain("tinyAssets_12"));
            Assert.That(chemicalSprites, Does.Contain("tinyAssets_13"));
            Assert.That(chemicalSprites, Does.Contain("tinyAssets_3"));
            var inspection = new SerializedObject(chemical.GetComponent<InteractableObject>());
            Assert.That(inspection.FindProperty("interactionMessage").stringValue, Does.Contain("ethanol"));
            Assert.That(inspection.FindProperty("journalEntryId").stringValue, Is.Empty,
                "Inspecting bottle labels should not unlock a journal discovery.");
            var journalData = AssetDatabase.LoadAssetAtPath<JournalEntryData>(
                "Assets/EsterQuest/Data/JournalEntryData.asset");
            Assert.That(journalData.GetEntry("disc_chemical_table"), Is.Null);

            Sprite map = AssetDatabase.LoadAssetAtPath<RoomHintCatalog>(CatalogPath)
                .Find("disc_lesson_table");
            Assert.That(map, Is.Not.Null);
            Assert.That(map.texture.width, Is.EqualTo(1200));
            Assert.That(map.texture.height, Is.EqualTo(800));
            Assert.That(lesson.GetComponent<InteractableObject>().PromptText,
                Is.EqualTo("Press E to view hint drawing"));
            Assert.That(new SerializedObject(lesson.GetComponent<InteractableObject>())
                .FindProperty("firstReadThought").stringValue, Is.EqualTo(ResearchWingMapThought));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void ResearchWingMapCanBeReopenedFromItsUnlockedJournalDiscovery()
    {
        GameObject managerObject = new GameObject("TestJournalManager");
        GameObject journalObject = new GameObject("TestJournalUI");
        GameObject panel = new GameObject("TestJournalPanel");
        GameObject tableObject = new GameObject("TestMapTable");
        RoomHintImageUI viewer = null;
        JournalManager previousManager = JournalManager.Instance;
        var setManager = typeof(JournalManager).GetProperty(nameof(JournalManager.Instance)).GetSetMethod(true);
        try
        {
            JournalManager manager = managerObject.AddComponent<JournalManager>();
            setManager.Invoke(null, new object[] { manager });
            SetPrivateField(manager, "journalEntryData",
                AssetDatabase.LoadAssetAtPath<JournalEntryData>(
                    "Assets/EsterQuest/Data/JournalEntryData.asset"));

            JournalUI journal = journalObject.AddComponent<JournalUI>();
            SetPrivateField(journal, "journalPanel", panel);
            SetPrivateField(journal, "sectionTitleText", MakeJournalText(journalObject, "Title"));
            SetPrivateField(journal, "entryListText", MakeJournalText(journalObject, "List"));
            TMP_Text details = MakeJournalText(journalObject, "Details");
            SetPrivateField(journal, "entryDetailText", details);

            panel.SetActive(false);
            journal.OpenJournal();
            journal.ShowSection(JournalSection.Discoveries);
            Assert.That(details.text, Does.Not.Contain("VIEW MAP"));
            Assert.That(journal.TryOpenResearchWingMap(), Is.False);
            journal.CloseJournal();

            InteractableObject table = tableObject.AddComponent<InteractableObject>();
            SetPrivateField(table, "journalEntryId", "disc_lesson_table");
            SetPrivateField(table, "firstReadThought", ResearchWingMapThought);
            table.Interact(null);
            viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
            Assert.That(viewer, Is.Not.Null);
            Assert.That(viewer.CurrentImage, Is.EqualTo(RoomHintCatalog.Load().Find("disc_lesson_table")));
            Assert.That(viewer.transform.Find("PlayerThought"), Is.Null,
                "Without the dialogue HUD, the image viewer displays the map by itself.");
            Assert.That(manager.IsEntryUnlocked("disc_lesson_table"), Is.True);
            viewer.Close();
            table.Interact(null);
            Assert.That(viewer.transform.Find("PlayerThought"), Is.Null,
                "Reading the map again should open it directly.");
            viewer.Close();

            journal.OpenJournal();
            journal.ShowSection(JournalSection.Discoveries);
            Assert.That(details.text, Does.Contain("VIEW MAP"));
            Assert.That(details.text, Does.Contain("<link=\"disc_lesson_table\">"));
            Assert.That(details.GetComponent<JournalMapLinkHandler>(), Is.Not.Null);
            Assert.That(journal.TryOpenResearchWingMap(), Is.True);
            viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
            Assert.That(viewer, Is.Not.Null);
            Assert.That(viewer.CurrentImage,
                Is.EqualTo(RoomHintCatalog.Load().Find("disc_lesson_table")));
            Assert.That(viewer.transform.Find("PlayerThought"), Is.Null,
                "The journal map is a reference view.");
            viewer.Close();
            Assert.That(panel.activeSelf, Is.True,
                "Closing the map should return to the open journal.");
            Assert.That(RoomHintImageUI.WasClosedThisFrame, Is.True,
                "Journal input should ignore the key that just closed the map.");
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
            Object.DestroyImmediate(tableObject);
            Object.DestroyImmediate(panel);
            Object.DestroyImmediate(journalObject);
            Object.DestroyImmediate(managerObject);
            setManager.Invoke(null, new object[] { previousManager });
        }
    }

    private static TMP_Text MakeJournalText(GameObject parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent.transform, false);
        return child.AddComponent<TextMeshProUGUI>();
    }

    private static void SetPrivateField(object target, string name, object value)
    {
        var field = target.GetType().GetField(name,
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, name);
        field.SetValue(target, value);
    }

    [Test]
    public void ExistingTextBoardsResolveToPicturesByTheirDiscoveryIds()
    {
        RoomHintCatalog catalog = AssetDatabase.LoadAssetAtPath<RoomHintCatalog>(
            CatalogPath);
        foreach (string key in RequiredKeys.Take(10))
            Assert.That(catalog.Find(key), Is.Not.Null, key);

        foreach (string room in new[] { "IntroductionHub", "FunctionalGroupHall",
                     "EsterificationChambers", "ReactionSetupWing" })
        {
            string yaml = File.ReadAllText(
                $"Assets/EsterQuest/Scenes/Rooms/{room}.unity");
            Assert.That(RequiredKeys.Take(10).Any(key =>
                yaml.Contains("journalEntryId: " + key)), Is.True, room);
        }
    }

    [TestCase("ResearchNote_GroupComparison", "ResearchNote_FunctionGroups",
        "end or a middle carbon")]
    [TestCase("ResearchNote_SalicylicAcid", "ResearchNote_ComplexStructures",
        "chain alcohol as the OH reference")]
    public void RoomTwoCluesAppearWithTheirDiagramsOnEveryRead(
        string boardName, string key, string expectedClue)
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity", OpenSceneMode.Additive);
        RoomHintImageUI viewer = null;
        try
        {
            InteractableObject board = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<InteractableObject>())
                .Single(item => item.name == boardName);
            Sprite drawing = RoomHintCatalog.Load().Find(key);
            Assert.That(drawing, Is.Not.Null);
            for (int reading = 0; reading < 2; reading++)
            {
                board.Interact(null);
                viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
                Assert.That(viewer?.CurrentImage, Is.SameAs(drawing));
                TMP_Text clue = viewer.GetComponentsInChildren<TMP_Text>()
                    .FirstOrDefault(label => label.text.Contains(expectedClue));
                Assert.That(clue, Is.Not.Null, $"{boardName} read {reading + 1}");
                Assert.That(clue.font.name, Is.EqualTo("GNF"));
                viewer.Close();
            }

            Assert.That(RoomHintImageUI.TryShow("ResearchNote_CarboxylicAcid"), Is.True);
            Assert.That(viewer.GetComponentsInChildren<TMP_Text>()
                .Any(label => label.text.Contains(expectedClue)), Is.False);
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void GnfIsTheDefaultAndEveryBuiltRoomUsesIt()
    {
        RoomHintCatalog catalog = AssetDatabase.LoadAssetAtPath<RoomHintCatalog>(
            CatalogPath);
        Assert.That(catalog.GameFont, Is.Not.Null);
        Assert.That(catalog.GameFont.name, Is.EqualTo("GNF"));
        Assert.That(TMP_Settings.defaultFontAsset?.name, Is.EqualTo("GNF"));
        const string gnfGuid = "241c6acceca8b844baad6cbcf60cefc7";
        foreach (string room in new[] { "IntroductionHub", "FunctionalGroupHall",
                     "EsterificationChambers", "ReactionSetupWing",
                     "PurificationLab", "AspirinApplicationChamber" })
        {
            string yaml = File.ReadAllText(
                $"Assets/EsterQuest/Scenes/Rooms/{room}.unity");
            foreach (string line in yaml.Split('\n').Where(line =>
                         line.Contains("m_fontAsset: {fileID: 11400000")))
                Assert.That(line, Does.Contain(gnfGuid), room);
        }
    }

    [Test]
    public void InteractingWithAWorldBoardOpensTheDrawingAndClosesItCleanly()
    {
        GameObject boardObject = new GameObject("TestHintBoard");
        RoomHintImageUI viewer = null;
        try
        {
            RoomHintBoard2D board = boardObject.AddComponent<RoomHintBoard2D>();
            board.Configure("hint_room6_station3");
            board.Interact(null);

            viewer = Object.FindAnyObjectByType<RoomHintImageUI>();
            Assert.That(viewer, Is.Not.Null);
            Assert.That(viewer.IsOpen, Is.True);
            Assert.That(viewer.CurrentImage,
                Is.EqualTo(RoomHintCatalog.Load().Find("hint_room6_station3")));
            Canvas canvas = viewer.GetComponent<Canvas>();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(viewer.GetComponent<UnityEngine.UI.GraphicRaycaster>(),
                Is.Not.Null, "The open drawing must block journal clicks behind it.");
            Assert.That(viewer.transform.Find("Backdrop")
                .GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.True);
            Assert.That(viewer.GetComponent<UnityEngine.UI.CanvasScaler>()
                .referenceResolution, Is.EqualTo(new Vector2(1920f, 1080f)));
            TMP_Text closeHint = viewer.transform.Find("CloseHint")
                .GetComponent<TMP_Text>();
            Assert.That(closeHint.font.name, Is.EqualTo("GNF"));
            viewer.Close();
            Assert.That(viewer.IsOpen, Is.False);
        }
        finally
        {
            if (viewer != null) Object.DestroyImmediate(viewer.gameObject);
            Object.DestroyImmediate(boardObject);
        }
    }

    [Test]
    public void RoomSixCreatesOnlyTheGeneralAndThreeChallengingStationBoards()
    {
        const string path =
            "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedScene = !scene.IsValid() || !scene.isLoaded;
        if (!openedScene)
            Assert.Ignore("Close the open Room 6 scene before this scene test.");
        if (openedScene)
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            Transform room = scene.GetRootGameObjects()
                .First(item => item.name == "Room6-AspirinApplicationChamber")
                .transform;
            Transform trial = room.Find("Room6_ConnectedTrial");
            Assert.That(trial, Is.Not.Null);
            AspirinTrialRoomBuilder2D.RefreshExistingWayfinding(room, trial);
            foreach (string name in new[] { "FlowHintBoard",
                         "Station3HintBoard", "Station4HintBoard",
                         "Station5HintBoard" })
            {
                Transform board = trial.Find(name);
                Assert.That(board, Is.Not.Null, name);
                Assert.That(board.GetComponent<RoomHintBoard2D>(),
                    Is.Not.Null, name);
                Assert.That(board.GetComponent<BoxCollider2D>().isTrigger,
                    Is.True, name);
                Assert.That(board.Find("BoardArtSlot").GetComponent<SpriteRenderer>().sprite,
                    Is.SameAs(RoomHintCatalog.Load().WallBoard), name);
            }
            Assert.That(trial.Find("Station1HintBoard"), Is.Null);
            Assert.That(trial.Find("Station2HintBoard"), Is.Null);
        }
        finally
        {
            if (openedScene) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
