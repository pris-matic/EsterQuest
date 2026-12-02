using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Room 6 owns its generated case furniture. Existing arrival objects keep
// their identity because Room 5's transition targets this saved scene.
public static class AspirinApplicationChamberSceneSetup
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private const float West = -16f;
    private const float East = 16f;
    private const float South = -12f;
    private const float North = 12f;
    private static Sprite square;
    private static Material material;

    private readonly struct CardSpec
    {
        public readonly AspirinEvidenceChoice Choice;
        public readonly string Label;
        public readonly string Observation;

        public CardSpec(AspirinEvidenceChoice choice, string label,
            string observation)
        {
            Choice = choice;
            Label = label;
            Observation = observation;
        }
    }

    [MenuItem("Tools/EsterQuest/Room 6/Apply Connected Aspirin Trial")]
    public static void ApplyFromCommandLine()
    {
        Apply(false);
    }

    [MenuItem("Tools/EsterQuest/Room 6/Rebuild Connected Aspirin Trial")]
    public static void RebuildFromCommandLine()
    {
        Apply(true);
    }

    private static void Apply(bool rebuild)
    {
        Scene previous = SceneManager.GetActiveScene();
        Scene room = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !room.IsValid() || !room.isLoaded;
        if (openedHere)
            room = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            ConfigureScene(room, rebuild);
            Transform trial = Find(room, "Room6_ConnectedTrial");
            if (trial != null && trial.parent.Find(Room6StationRoomsSetup.LayoutName) != null &&
                trial.Find(AspirinTrialBeltArtwork2D.RootName) == null)
                Room6ConveyorSceneArtwork.Bake(trial);
            Physics2D.SyncTransforms();
            Validate(room);
            NpcSpriteArtSetup.ApplyScene(room);
            EditorSceneManager.MarkSceneDirty(room);
            if (!EditorSceneManager.SaveScene(room))
                throw new InvalidOperationException("Room 6 scene could not be saved.");
            Debug.Log("Room 6 saved with the connected aspirin trial.");
        }
        finally
        {
            if (openedHere && room.IsValid() && room.isLoaded)
                EditorSceneManager.CloseScene(room, true);
            if (previous.IsValid() && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
        }
    }

    public static void ConfigureScene(Scene scene)
    {
        ConfigureScene(scene, false);
    }

    private static void ConfigureScene(Scene scene, bool rebuild)
    {
        if (!scene.IsValid() || !scene.isLoaded ||
            scene.name != "AspirinApplicationChamber")
            throw new ArgumentException("A loaded Room 6 scene is required.", nameof(scene));
        Transform root = Find(scene, "Room6-AspirinApplicationChamber");
        if (root == null) throw new InvalidOperationException("Room 6 root is missing.");
        Transform spawn = root.Find("PlayerSpawn");
        Transform arrival = root.Find("ArrivalTrigger");
        Transform route = root.Find("Route_room6_level1");
        if (spawn == null || !spawn.CompareTag("PlayerSpawn") ||
            arrival?.GetComponent<LevelEntryTrigger>() == null ||
            route?.GetComponent<FellowLabmateRoute2D>() == null ||
            root.GetComponent<LevelManager>() == null)
            throw new InvalidOperationException(
                "The Room 5 arrival, level manager, or labmate route is missing.");

        SpriteRenderer source = root.Find("Floor/Visual")
            ?.GetComponent<SpriteRenderer>();
        if (source == null || source.sprite == null)
            throw new InvalidOperationException("Room 6 floor placeholder sprite is missing.");
        square = source.sprite;
        material = source.sharedMaterial;

        AspirinTrialController2D connected = rebuild
            ? AspirinTrialRoomBuilder2D.Rebuild(root)
            : AspirinTrialRoomBuilder2D.Build(root);
        if (connected != null)
        {
            InteractiveTableSceneArt.ApplyAspirinTrial(connected.transform);
            RoomCameraZoneSceneSetup.ConfigureScene(scene);
            return;
        }

        ExpandEnvironment(root);
        Transform caseRoot = Child(root, "Room6_Capstone");
        AspirinCaseController2D controller =
            GetOrAdd<AspirinCaseController2D>(caseRoot.gameObject);
        BuildStation(caseRoot, "StructureStation",
            AspirinEvidenceStation.Structure, new Vector2(-8.6f, 4.7f),
            "STRUCTURE & SPECIMEN", new Color(0.34f, 0.62f, 0.76f),
            new[] {
                new CardSpec(AspirinEvidenceChoice.StructureIsolatedAspirin,
                    "ASPIRIN\nJAR",
                    "Archived isolated aspirin: the ring oxygen bears an ester linkage, while the carboxylic acid remains."),
                new CardSpec(AspirinEvidenceChoice.StructureCrudeAspirin,
                    "CRUDE\nJAR",
                    "Crude aspirin reaction mixture: product may be present, but the sample has not been isolated."),
                new CardSpec(AspirinEvidenceChoice.StructureSalicylicAcid,
                    "STARTER\nACID",
                    "Salicylic acid starting material: its ring oxygen still has a phenolic OH."),
                new CardSpec(AspirinEvidenceChoice.StructureMethylSalicylate,
                    "METHYL\nESTER",
                    "Methyl salicylate: its carboxylic acid site has become an ester, while the phenolic OH remains.")
            }, controller);
        BuildStation(caseRoot, "ReactionStation",
            AspirinEvidenceStation.Reaction, new Vector2(8.6f, 4.7f),
            "REACTION RECORD", new Color(0.76f, 0.62f, 0.34f),
            new[] {
                new CardSpec(AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm,
                    "ACETYL\nROUTE",
                    "Salicylic acid and ethanoic anhydride, with a suitable acid catalyst and controlled warming, form crude aspirin and ethanoic acid."),
                new CardSpec(AspirinEvidenceChoice.ReactionFischerWater,
                    "ACID\nROUTE",
                    "An acid and alcohol make an ester and water. This record describes the earlier Fischer route."),
                new CardSpec(AspirinEvidenceChoice.ReactionWrongDonor,
                    "WRONG\nDONOR",
                    "This record supplies no acetylating donor for salicylic acid's phenolic oxygen."),
                new CardSpec(AspirinEvidenceChoice.ReactionMissingConditions,
                    "NO\nSETUP",
                    "The record names the starting substances but leaves out the suitable catalyst and controlled warming.")
            }, controller);
        BuildStation(caseRoot, "IsolationStation",
            AspirinEvidenceStation.Isolation, new Vector2(-8.6f, -5.4f),
            "ISOLATION RECORD", new Color(0.40f, 0.69f, 0.59f),
            new[] {
                new CardSpec(AspirinEvidenceChoice.IsolationCoolFilterSolid,
                    "COOLED\nSOLID",
                    "Cooling lets aspirin crystallize. Filtering then retains the solid crystals; liquid filtrate follows another outlet."),
                new CardSpec(AspirinEvidenceChoice.IsolationFilterFirst,
                    "FILTER\nFIRST",
                    "Filter the warm mixture before allowing crystals to form."),
                new CardSpec(AspirinEvidenceChoice.IsolationFiltrate,
                    "KEEP\nLIQUID",
                    "After cooling and filtering, keep the liquid filtrate as the claimed aspirin crystal sample."),
                new CardSpec(AspirinEvidenceChoice.IsolationAppearanceMeansPure,
                    "LOOKS\nPURE",
                    "Visible crystals are taken as proof of analytical purity without any further check.")
            }, controller);
        BuildStation(caseRoot, "ApplicationStation",
            AspirinEvidenceStation.Application, new Vector2(8.6f, -5.4f),
            "APPLICATION CLAIM", new Color(0.65f, 0.54f, 0.76f),
            new[] {
                new CardSpec(AspirinEvidenceChoice.ApplicationResearchCandidate,
                    "STUDY\nSAMPLE",
                    "The structure and isolation evidence identify an aspirin research sample; further assessment is needed before any patient use."),
                new CardSpec(AspirinEvidenceChoice.ApplicationSameAsSalicylic,
                    "SAME\nSTART",
                    "Aspirin is claimed to have the same structure as salicylic acid after the reaction."),
                new CardSpec(AspirinEvidenceChoice.ApplicationScentProof,
                    "SCENT\nCLAIM",
                    "A scent is claimed to identify this sample and prove its purity."),
                new CardSpec(AspirinEvidenceChoice.ApplicationReadyForPatients,
                    "PATIENT\nREADY",
                    "The isolated crystals are claimed to be approved for patient use from appearance alone.")
            }, controller);

        TMP_Text[] slots = BuildReviewTable(caseRoot, controller);
        controller.Configure(slots);
        NpcInkInteractable mentor = BuildMentor(caseRoot);
        GetOrAdd<AspirinCaseNarrative2D>(caseRoot.gameObject)
            .Configure(controller, mentor);
        BuildHint(caseRoot);
        BuildEnding(caseRoot, caseRoot.GetComponent<AspirinCaseNarrative2D>());

        LevelManager manager = root.GetComponent<LevelManager>();
        SetString(manager, "roomId", "room6");
        SetString(manager, "levelId", "room6_level1");
        SetString(manager, "initialObjective", controller.GetObjectiveOnEntry());
        SetObject(manager, "objectiveStateSource", controller);
        SetObject(manager, "playerSpawnPoint", spawn);
        SetObject(manager, "playerTransform", null);
        manager.ConfigureStartInitialization(true);
        LevelEntryTrigger entry = arrival.GetComponent<LevelEntryTrigger>();
        SetString(entry, "roomId", "room6");
        SetString(entry, "levelId", "room6_level1");
        SetString(entry, "objectiveText", controller.GetObjectiveOnEntry());
        SetObject(entry, "objectiveStateSource", controller);
        SetBool(entry, "triggerOnlyOnce", true);
        SetBool(entry, "suppressUnchangedEntries", true);
        RoomCameraZoneSceneSetup.ConfigureScene(scene);
    }

    private static void ExpandEnvironment(Transform root)
    {
        ScaleVisual(root.Find("Floor"), Vector2.zero,
            new Vector2(East - West, North - South));
        Wall(root, "WallNorth", new Vector2(0f, North), new Vector2(33f, 1f));
        Wall(root, "WallSouth", new Vector2(0f, South), new Vector2(33f, 1f));
        Wall(root, "WallWest", new Vector2(West, 0f), new Vector2(1f, 25f));
        Wall(root, "WallEast", new Vector2(East, 0f), new Vector2(1f, 25f));

        Transform title = root.Find("ArrivalTitle");
        if (title != null)
        {
            title.position = new Vector3(0f, 10.5f);
            TextMeshPro label = title.GetComponent<TextMeshPro>();
            if (label != null)
            {
                label.text = "ASPIRIN APPLICATION CHAMBER";
                label.isOrthographic = true;
                label.fontSize = 0.95f;
                label.rectTransform.sizeDelta = new Vector2(17f, 1.2f);
            }
        }

        Transform spawn = root.Find("PlayerSpawn");
        spawn.position = new Vector3(-13f, -9f);
        Transform arrival = root.Find("ArrivalTrigger");
        arrival.position = spawn.position + new Vector3(-0.2f, -0.3f);
        arrival.GetComponent<BoxCollider2D>().size = new Vector2(2f, 3f);
        Transform route = root.Find("Route_room6_level1");
        Transform companion = route.Find("CompanionEntry");
        companion.position = new Vector3(-11f, -9f);
        Transform roam = route.Find("RoamingBounds");
        roam.position = Vector3.zero;
        BoxCollider2D roamBounds = roam.GetComponent<BoxCollider2D>();
        roamBounds.size = new Vector2(30f, 22f);
        roamBounds.isTrigger = true;
        Transform first = route.Find("Waypoint_1");
        Transform second = route.Find("Waypoint_2");
        first.position = new Vector3(-11f, -10f);
        second.position = new Vector3(11f, 8f);
        route.GetComponent<FellowLabmateRoute2D>().Configure(
            "room6", "room6_level1", companion, roamBounds, new[] { first, second });
        Transform navigation = root.Find("Room6_NavigationArea");
        navigation.position = Vector3.zero;
        BoxCollider2D navBounds = navigation.GetComponent<BoxCollider2D>();
        navBounds.size = new Vector2(30f, 22f);
        navBounds.isTrigger = true;
        navigation.GetComponent<FellowLabmateNavigationArea2D>()
            .Configure(navBounds, 0.5f, (1 << 0) | (1 << 3));
    }

    private static void Wall(Transform root, string name, Vector2 position,
        Vector2 size)
    {
        Transform wall = root.Find(name);
        if (wall == null) throw new InvalidOperationException(name + " is missing.");
        ScaleVisual(wall, position, size);
        wall.GetComponent<BoxCollider2D>().size = size;
    }

    private static void ScaleVisual(Transform item, Vector2 position, Vector2 size)
    {
        item.position = position;
        Transform visual = item.Find("Visual");
        if (visual == null) throw new InvalidOperationException(item.name + " art is missing.");
        visual.localScale = new Vector3(
            size.x / square.bounds.size.x, size.y / square.bounds.size.y, 1f);
    }

    private static void BuildStation(Transform caseRoot, string name,
        AspirinEvidenceStation station, Vector2 center, string title,
        Color color, CardSpec[] cards, AspirinCaseController2D controller)
    {
        if (cards.Length != 4)
            throw new ArgumentException("Each evidence station needs four cards.");
        Transform group = Child(caseRoot, name);
        group.position = center;
        Box(group, "Backing", center, new Vector2(7.3f, 7.4f),
            new Color(color.r, color.g, color.b, 0.14f), 1);
        Label(group, "StationTitle", title,
            center + Vector2.up * 3.15f, 3.8f, new Vector2(7.6f, 0.9f));
        Vector2[] offsets = {
            new Vector2(-1.9f, 1.2f), new Vector2(1.9f, 1.2f),
            new Vector2(-1.9f, -1.55f), new Vector2(1.9f, -1.55f)
        };
        for (int index = 0; index < cards.Length; index++)
        {
            CardSpec spec = cards[index];
            if (!AspirinCaseRules.IsChoiceForStation(station, spec.Choice))
                throw new InvalidOperationException("Card assigned to the wrong station: " +
                    spec.Choice);
            Vector2 position = center + offsets[index];
            Transform card = Child(group, spec.Choice.ToString());
            card.position = position;
            BoxCollider2D reach = GetOrAdd<BoxCollider2D>(card.gameObject);
            reach.size = new Vector2(3f, 1.85f);
            reach.isTrigger = true;
            // The solid placeholder belongs beside the interactable card.
            // Nesting it under the card would create a second E focus source.
            Transform obstacle = Child(group, spec.Choice + "_Obstacle");
            obstacle.position = position;
            BoxCollider2D solid = GetOrAdd<BoxCollider2D>(obstacle.gameObject);
            solid.isTrigger = false;
            solid.size = new Vector2(2.5f, 1.4f);
            Box(card, "CardArtSlot", position, new Vector2(3.15f, 1.8f),
                new Color(color.r, color.g, color.b, 0.9f), 4);
            SpriteRenderer focus = DirectSprite(card, "FocusIndicator", position,
                new Vector2(3.35f, 2f), new Color(0.95f, 0.89f, 0.35f, 0.28f), 5);
            SpriteRenderer selected = DirectSprite(card, "SelectedIndicator",
                position + Vector2.down * 0.76f, new Vector2(3f, 0.2f),
                new Color(0.24f, 0.9f, 0.55f), 7);
            Label(card, "CardLabel", spec.Label, position,
                2.96f, new Vector2(3f, 1.6f));
            GetOrAdd<AspirinEvidenceCard2D>(card.gameObject).Configure(
                controller, station, spec.Choice,
                spec.Label.Replace("\n", " "), spec.Observation, focus, selected);
        }
    }

    private static TMP_Text[] BuildReviewTable(Transform caseRoot,
        AspirinCaseController2D controller)
    {
        Transform table = Child(caseRoot, "ReviewTable");
        table.position = Vector3.zero;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(table.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(10f, 3f);
        Box(table, "TableArtSlot", Vector2.zero, new Vector2(9.6f, 2.5f),
            new Color(0.55f, 0.4f, 0.28f), 4);
        // A solid descendant of the interactable would enter/exit the
        // player's reach set independently of the table trigger. Keep the
        // physical obstacle as a sibling so E focus has one collider source.
        Transform obstacle = Child(caseRoot, "ReviewTableObstacle");
        obstacle.position = Vector3.zero;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(obstacle.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(9.6f, 2.5f);
        DirectSprite(table, "FocusArtSlot", Vector2.zero,
            new Vector2(10f, 3f), new Color(0.95f, 0.84f, 0.3f, 0.24f), 5);
        Label(table, "ReviewTitle", "MENTOR REVIEW",
            new Vector2(0f, 2.1f), 4f, new Vector2(5f, 0.8f));
        var slots = new TMP_Text[4];
        for (int index = 0; index < slots.Length; index++)
        {
            Vector2 position = new Vector2(-3.45f + index * 2.3f, 0f);
            Box(table, "SlotPanel_" + index, position,
                new Vector2(2.05f, 2.05f),
                new Color(0.94f, 0.88f, 0.7f), 5);
            TextMeshPro label = Label(table, "EvidenceSlot_" + index, "?",
                position, 2.36f, new Vector2(2.25f, 2.3f));
            label.color = new Color(0.08f, 0.14f, 0.18f);
            slots[index] = label;
        }
        GetOrAdd<AspirinCaseReviewTable2D>(table.gameObject)
            .Configure(controller);
        return slots;
    }

    private static NpcInkInteractable BuildMentor(Transform caseRoot)
    {
        Vector2 position = new Vector2(0f, -3.5f);
        Transform mentor = Child(caseRoot, "Mentor_Aspirin_Case");
        mentor.position = position;
        BoxCollider2D body = GetOrAdd<BoxCollider2D>(mentor.gameObject);
        body.isTrigger = false;
        body.size = Vector2.one;
        Box(mentor, "MentorArtSlot", position, Vector2.one,
            new Color(0.92f, 0.62f, 0.26f), 7);
        Label(mentor, "NameLabel", "MENTOR",
            position + Vector2.down * 1.15f, 3.6f, new Vector2(3.6f, 0.8f));
        Transform zone = Child(mentor, "Interaction_Zone");
        zone.position = position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(zone.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.3f, 2.3f);
        Transform indicator = Child(mentor, "Interaction_Indicator");
        indicator.position = position + Vector2.up * 1.15f;
        Box(indicator, "IndicatorArtSlot", indicator.position,
            new Vector2(0.6f, 0.6f), new Color(0.2f, 0.79f, 1f), 8);
        Label(indicator, "Letter", "E", indicator.position,
            3.5f, new Vector2(0.7f, 0.7f));
        indicator.gameObject.SetActive(false);
        NpcInkInteractable interaction =
            GetOrAdd<NpcInkInteractable>(mentor.gameObject);
        interaction.Configure("Mentor", "mentor_room6_intro",
            indicator.gameObject, true, "room6_level1",
            "mentor_room6_intro_once");
        return interaction;
    }

    private static void BuildHint(Transform caseRoot)
    {
        Vector2 position = new Vector2(0f, 7f);
        Transform hint = Child(caseRoot, "CaseHintBoard");
        hint.position = position;
        Box(hint, "BoardArtSlot", position, new Vector2(5.3f, 2.6f),
            new Color(0.71f, 0.62f, 0.43f), 4);
        Label(hint, "HintLabel",
            "CASE HINT\nWhat changed? How made? What kept? What may we claim?",
            position, 2.36f, new Vector2(5f, 2.4f));
    }

    private static void BuildEnding(Transform caseRoot,
        AspirinCaseNarrative2D narrative)
    {
        RectTransform canvasRect = RectChild(caseRoot, "EndingCanvas");
        Canvas canvas = GetOrAdd<Canvas>(canvasRect.gameObject);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = GetOrAdd<CanvasScaler>(canvasRect.gameObject);
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(640f, 360f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        GetOrAdd<GraphicRaycaster>(canvasRect.gameObject);

        RectTransform panel = RectChild(canvasRect, "EndingPanel");
        Stretch(panel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        Image shade = GetOrAdd<Image>(panel.gameObject);
        shade.color = new Color(0.05f, 0.11f, 0.17f, 0.92f);
        shade.raycastTarget = false;
        RectTransform textRect = RectChild(panel, "EndSummary");
        Stretch(textRect, new Vector2(0.12f, 0.16f),
            new Vector2(0.88f, 0.84f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI summary = GetOrAdd<TextMeshProUGUI>(textRect.gameObject);
        summary.text = "ASPIRIN CASE COMPLETE\n\n12 / 12 LEVELS CLEARED\n\n" +
            "You connected the sample's structure, reaction, isolation, and research purpose. " +
            "Further assessment is needed before any patient use.\n\n" +
            "E or Esc · return to the chamber";
        summary.fontSize = 25f;
        summary.textWrappingMode = TextWrappingModes.Normal;
        summary.alignment = TextAlignmentOptions.Center;
        summary.color = new Color(0.96f, 0.96f, 0.87f);
        summary.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
            summary.font = TMP_Settings.defaultFontAsset;
        GetOrAdd<AspirinCaseEndScreen2D>(canvasRect.gameObject)
            .Configure(narrative, panel.gameObject);
    }

    private static void Stretch(RectTransform item, Vector2 anchorMin,
        Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        item.anchorMin = anchorMin;
        item.anchorMax = anchorMax;
        item.offsetMin = offsetMin;
        item.offsetMax = offsetMax;
    }

    private static RectTransform RectChild(Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            RectTransform rect = existing as RectTransform;
            if (rect == null)
                throw new InvalidOperationException(name + " is not a RectTransform.");
            return rect;
        }
        var item = new GameObject(name, typeof(RectTransform));
        item.transform.SetParent(parent, false);
        return (RectTransform)item.transform;
    }

    private static void Validate(Scene scene)
    {
        Transform root = Find(scene, "Room6-AspirinApplicationChamber");
        Transform trial = root?.Find("Room6_ConnectedTrial");
        if (trial != null)
        {
            if (trial.GetComponent<AspirinTrialController2D>() == null ||
                trial.GetComponentsInChildren<AspirinTrialStarterRackItem2D>(true).Length != 4 ||
                trial.GetComponentsInChildren<AspirinTrialModel2D>(true).Length != 4 ||
                trial.GetComponentsInChildren<AspirinTrialDock2D>(true).Length != 1 ||
                trial.Find("StarterDispatchPad")?.GetComponent<AspirinTrialControl2D>() == null ||
                trial.Find("PreparationBalance") == null ||
                trial.Find("PreparationIntake")?.GetComponent<AspirinTrialPreparationBench2D>() == null ||
                trial.Find("PreparationAddStarter")?.GetComponent<AspirinTrialPreparationBench2D>() == null ||
                trial.Find("PreparationLoad")?.GetComponent<AspirinTrialPreparationBench2D>() == null ||
                trial.Find("ReactionFlaskIntake")?.GetComponent<AspirinTrialPreparationBench2D>() == null ||
                trial.GetComponentsInChildren<AspirinTrialHandoffBelt2D>(true).Length != 4 ||
                trial.Find("CrudeDiagnosticBelt") != null ||
                trial.Find("PolishedToMentorBelt") != null ||
                trial.GetComponentsInChildren<AspirinTrialDosingStand2D>(true).Length < 7 ||
                trial.Find("CatalystPhosphoricBottle")?.GetComponent<AspirinTrialDosingStand2D>() == null ||
                trial.Find("CatalystWaterBottle")?.GetComponent<AspirinTrialDosingStand2D>() == null ||
                trial.Find("CatalystChargeTray")?.GetComponent<AspirinTrialDosingStand2D>() == null ||
                trial.Find("Push_WarmBath")?.GetComponent<AspirinTrialPushApparatus2D>() == null ||
                trial.Find("Push_ReactionVessel")?.GetComponent<AspirinTrialPushApparatus2D>() == null ||
                trial.Find("Station4VialReceiver")?.GetComponent<BoxCollider2D>() == null ||
                trial.Find("Station4IceWaterSource")?.GetComponent<AspirinTrialIceWater2D>() == null ||
                trial.Find("Station4QuenchReceiver")?.GetComponent<AspirinTrialIceWater2D>() == null ||
                trial.Find("Station4PaperFeedLever")?.GetComponent<AspirinTrialFilterSetup2D>() == null ||
                trial.Find("Station4VacuumCoupler")?.GetComponent<AspirinTrialFilterSetup2D>() == null ||
                trial.Find("Station4MatchingPaperFeedRail")?.GetComponent<AspirinTrialRail2D>() == null ||
                trial.Find("Station4SmallPaperFeedRail")?.GetComponent<AspirinTrialRail2D>() == null ||
                trial.Find("Station4ReceivingFlask")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("Station4EarlyReceivingFlask")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("Station4FittedPaper")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("Station4EarlyFittedPaper")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("Station4VacuumHose")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("Station4EarlyVacuumHose")?.GetComponent<SpriteRenderer>() == null ||
                trial.Find("IceWaterAddition")?.gameObject.activeInHierarchy == true ||
                trial.Find("CrudeColdRinse") != null ||
                trial.Find("CrudeHotRinse") != null ||
                trial.Find("WorkupWarmEthanol")?.GetComponent<AspirinTrialWorkupStation2D>() == null ||
                trial.Find("WorkupCooling")?.GetComponent<AspirinTrialWorkupStation2D>() == null ||
                trial.Find("WorkupFilter")?.GetComponent<AspirinTrialWorkupStation2D>() == null ||
                trial.Find("WorkupColdRinseWater")?.GetComponent<AspirinTrialWorkupStation2D>() == null ||
                trial.Find("WorkupHotRinseWater")?.GetComponent<AspirinTrialWorkupStation2D>() == null ||
                trial.Find("WorkupSpecimenVisual")?.GetComponent<AspirinTrialWorkupVisual2D>() == null ||
                trial.Find("WorkupFinalColdWash") != null ||
                trial.Find("WorkupFinalHotWash") != null ||
                trial.Find("Station4ProcessGuard")?.GetComponent<BoxCollider2D>() == null ||
                trial.Find("Room6LowerRowSightline") != null ||
                root.GetComponent<Room6InteriorViewportLimit2D>() == null ||
                trial.Find("StructureAnalyzer") != null ||
                trial.Find("SiteChoice") != null ||
                trial.Find("WorkupColdRinse") != null ||
                trial.GetComponentsInChildren<AspirinTrialRail2D>(true).Length != 12 ||
                trial.GetComponentsInChildren<AspirinTrialReviewTable2D>(true).Length != 1 ||
                trial.GetComponentsInChildren<AspirinCaseEndScreen2D>(true).Length != 1)
                throw new InvalidOperationException("Connected Room 6 trial wiring is incomplete.");
            if (Vector2.Distance(trial.Find("PartnerDock").position,
                    trial.Find("VesselArtSlot").position) > 5f)
                throw new InvalidOperationException("Room 6 partner dock is not beside the vessel.");
            FellowLabmateRoute2D trialRoute = root.Find("Route_room6_level1")
                ?.GetComponent<FellowLabmateRoute2D>();
            string trialRouteError = "missing route";
            if (trialRoute == null || !trialRoute.Validate(out trialRouteError))
                throw new InvalidOperationException("Room 6 labmate route: " + trialRouteError);
            FellowLabmateNavigationArea2D trialNavigation =
                root.Find("Room6_NavigationArea")
                    ?.GetComponent<FellowLabmateNavigationArea2D>();
            string trialNavigationError = "missing navigation area";
            if (trialNavigation == null ||
                !trialNavigation.Validate(out trialNavigationError))
                throw new InvalidOperationException("Room 6 navigation: " + trialNavigationError);
            return;
        }
        Transform caseRoot = root?.Find("Room6_Capstone");
        if (root?.Find("PlayerSpawn") == null ||
            root.Find("ArrivalTrigger")?.GetComponent<LevelEntryTrigger>() == null ||
            root.Find("Route_room6_level1")?.GetComponent<FellowLabmateRoute2D>() == null ||
            caseRoot?.GetComponentsInChildren<AspirinEvidenceCard2D>(true).Length != 16 ||
            caseRoot.GetComponentsInChildren<AspirinCaseReviewTable2D>(true).Length != 1 ||
            caseRoot.GetComponentsInChildren<NpcInkInteractable>(true).Length != 1 ||
            caseRoot.GetComponentsInChildren<AspirinCaseEndScreen2D>(true).Length != 1)
            throw new InvalidOperationException("Room 6 case wiring is incomplete.");
        if (!root.Find("Route_room6_level1")
                .GetComponent<FellowLabmateRoute2D>().Validate(out string routeError))
            throw new InvalidOperationException(routeError);
        if (!root.Find("Room6_NavigationArea")
                .GetComponent<FellowLabmateNavigationArea2D>()
                .Validate(out string navigationError))
            throw new InvalidOperationException(navigationError);
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item;
        return null;
    }

    private static Transform Child(Transform parent, string name)
    {
        Transform found = parent.Find(name);
        if (found != null) return found;
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        return item.transform;
    }

    private static SpriteRenderer Box(Transform parent, string name,
        Vector2 position, Vector2 size, Color color, int order)
    {
        Transform slot = Child(parent, name);
        slot.position = position;
        Transform visual = Child(slot, "Visual");
        return SetSprite(visual, position, size, color, order);
    }

    private static SpriteRenderer DirectSprite(Transform parent, string name,
        Vector2 position, Vector2 size, Color color, int order)
    {
        Transform visual = Child(parent, name);
        return SetSprite(visual, position, size, color, order);
    }

    private static SpriteRenderer SetSprite(Transform visual, Vector2 position,
        Vector2 size, Color color, int order)
    {
        visual.position = position;
        visual.localScale = new Vector3(size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
        renderer.sprite = square;
        renderer.sharedMaterial = material;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static TextMeshPro Label(Transform parent, string name,
        string content, Vector2 position, float fontSize, Vector2 bounds)
    {
        Transform existing = parent.Find(name);
        Transform item;
        if (existing == null)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            item = labelObject.transform;
        }
        else item = existing;
        item.position = position;
        TextMeshPro label = GetOrAdd<TextMeshPro>(item.gameObject);
        label.text = content;
        label.isOrthographic = true;
        label.fontSize = fontSize * 0.22f;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.09f, 0.18f, 0.23f);
        label.rectTransform.sizeDelta = bounds;
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        MeshRenderer renderer = label.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 9;
        return label;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T existing = target.GetComponent<T>();
        return existing != null ? existing : target.AddComponent<T>();
    }

    private static void SetString(UnityEngine.Object target,
        string field, string value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.Update();
        SerializedProperty property = RequireProperty(serialized, field);
        property.stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(UnityEngine.Object target,
        string field, bool value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.Update();
        SerializedProperty property = RequireProperty(serialized, field);
        property.boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObject(UnityEngine.Object target,
        string field, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.Update();
        SerializedProperty property = RequireProperty(serialized, field);
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static SerializedProperty RequireProperty(SerializedObject serialized,
        string name)
    {
        SerializedProperty property = serialized.FindProperty(name);
        if (property == null)
            throw new InvalidOperationException(
                serialized.targetObject.name + " lacks field " + name);
        return property;
    }
}
