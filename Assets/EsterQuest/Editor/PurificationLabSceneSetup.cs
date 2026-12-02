using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Rebuilds only generated Room 5 objects. The final chamber is checked read-only.
public static class PurificationLabSceneSetup
{
    private const string LabPath = "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity";
    private static readonly Vector2 IsolationDesk = new Vector2(18.45f, -4.9f);
    private static readonly Vector2 WorkupDesk = new Vector2(58.75f, -6.8f);
    private const float DeskStandGap = 2.5f;
    private const string HubPath = "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string FinalPath = "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private const float West = -14f, Divider = 22f, East = 62f, South = -18f, North = 12f;
    private const float WorkupLeft = 22f;
    private const float SecondBayShift = 4f;
    private static Sprite square;
    private static Material material;
    private static readonly Dictionary<UnityEngine.Object, SerializedObject> edits =
        new Dictionary<UnityEngine.Object, SerializedObject>();
    private static readonly HashSet<string> GeneratedChildren = new HashSet<string> {
        "Environment", "Room5_Level1", "Room5_Level2", "SeniorChemistD",
        "ArrivalTrigger", "EntryTrigger_room5_level2", "GateToLevel2",
        "ExitDoorToFinalChamber", "ExitToAspirinApplicationChamber",
        "Room5_FellowLabmate_Routes", "Room5_NavigationArea"
    };

    [MenuItem("Tools/EsterQuest/Room 5/Apply Apparatus and Conveyor Art")]
    public static void ApplyApparatusArt()
    {
        Scene lab = SceneManager.GetSceneByPath(LabPath);
        bool openedHere = !lab.isLoaded;
        if (openedHere) lab = EditorSceneManager.OpenScene(LabPath, OpenSceneMode.Additive);
        try
        {
            if (lab.isDirty)
                throw new InvalidOperationException("Save Room 5 before applying the apparatus art.");
            BakeApparatusArt(lab);
            EditorSceneManager.MarkSceneDirty(lab);
            if (!EditorSceneManager.SaveScene(lab))
                throw new InvalidOperationException("Could not save the Room 5 apparatus art.");
            Debug.Log("Room 5 apparatus and conveyor art saved in both bays.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(lab, true);
        }
    }

    private static void BakeApparatusArt(Scene lab)
    {
        Transform isolation = Find(lab, "Room5_Level1")?.transform;
        Transform workup = Find(lab, "Room5_Level2")?.transform;
        if (isolation == null || workup == null)
            throw new InvalidOperationException("Both Room 5 bays are required to apply the apparatus art.");
        PurificationLabSceneArtwork.Bake(isolation, workup);
    }

    [MenuItem("Tools/EsterQuest/Room 5/Apply Checking Table Art")]
    public static void ApplyCheckingTableArt()
    {
        Scene lab = SceneManager.GetSceneByPath(LabPath);
        bool openedHere = !lab.isLoaded;
        if (openedHere) lab = EditorSceneManager.OpenScene(LabPath, OpenSceneMode.Additive);
        try
        {
            if (lab.isDirty)
                throw new InvalidOperationException("Save Room 5 before applying the checking table art.");
            foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
            {
                Transform bay = Find(lab, bayName)?.transform;
                if (bay == null || !PurificationLabRuntimeUpgrade2D.EnsureInspectionTableArtwork(bay))
                    throw new InvalidOperationException("Could not apply the checking table art in " + bayName);
            }
            EditorSceneManager.MarkSceneDirty(lab);
            if (!EditorSceneManager.SaveScene(lab))
                throw new InvalidOperationException("Could not save Room 5's checking table art.");
            Debug.Log("Room 5 checking table art saved in both bays.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(lab, true);
        }
    }

    [MenuItem("Tools/EsterQuest/Room 5/Apply Control Art")]
    public static void ApplyControlArt()
    {
        Scene lab = SceneManager.GetSceneByPath(LabPath);
        bool openedHere = !lab.isLoaded;
        if (openedHere) lab = EditorSceneManager.OpenScene(LabPath, OpenSceneMode.Additive);
        try
        {
            if (lab.isDirty)
                throw new InvalidOperationException("Save Room 5 before applying its control art.");

            foreach (string bayName in new[] { "Room5_Level1", "Room5_Level2" })
            {
                Transform bay = Find(lab, bayName)?.transform;
                if (bay == null) throw new InvalidOperationException(bayName + " is missing.");
                PurificationLabRuntimeUpgrade2D.EnsureControlArtwork(bay);
                PurificationLabRuntimeUpgrade2D.EnsureButtonObstacles(bay);
            }
            EditorSceneManager.MarkSceneDirty(lab);
            if (!EditorSceneManager.SaveScene(lab))
                throw new InvalidOperationException("Could not save the Room 5 control art.");
            Debug.Log("Room 5 route levers and action buttons saved to the scene.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(lab, true);
        }
    }

    [MenuItem("Tools/EsterQuest/Room 5/Apply Ester Workup")]
    public static void ApplyFromCommandLine()
    {
        Scene previous = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            Scene hub = Open(HubPath, opened);
            Scene lab = Open(LabPath, opened);
            Scene final = Open(FinalPath, opened);
            ValidateFinalArrival(final);
            SpriteRenderer source = Find(hub, "SampleCrate_Alcohol")?.GetComponent<SpriteRenderer>();
            if (source == null || source.sprite == null)
                throw new InvalidOperationException("The hub placeholder sprite is missing.");
            square = source.sprite;
            material = source.sharedMaterial;
            Build(lab);
            RoomCameraZoneSceneSetup.ConfigureScene(lab);
            Physics2D.SyncTransforms();
            Validate(lab);
            NpcSpriteArtSetup.ApplyScene(lab);
            BakeApparatusArt(lab);
            EditorSceneManager.MarkSceneDirty(lab);
            EditorSceneManager.SaveScene(lab);
            Debug.Log("Room 5 saved with aspirin isolation, ester workup, and D checking tables.");
        }
        finally
        {
            for (int i = opened.Count - 1; i >= 0; i--)
                if (opened[i].IsValid() && opened[i].isLoaded)
                    EditorSceneManager.CloseScene(opened[i], true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        }
    }

    private static void ValidateFinalArrival(Scene final)
    {
        GameObject spawn = Find(final, "PlayerSpawn");
        LevelManager manager = null;
        LevelEntryTrigger arrival = null;
        foreach (GameObject root in final.GetRootGameObjects())
        {
            manager ??= root.GetComponent<LevelManager>();
            arrival ??= root.GetComponentInChildren<LevelEntryTrigger>(true);
        }
        if (spawn == null || !spawn.CompareTag("PlayerSpawn") || manager == null ||
            manager.GetLevelId() != "room6_level1" || arrival == null)
            throw new InvalidOperationException("The saved final chamber has no valid Room 5 arrival.");
    }

    private static void Build(Scene lab)
    {
        GameObject rootObject = Find(lab, "Room5-Purification_Lab");
        if (rootObject == null) throw new InvalidOperationException("Room 5 root is missing.");
        Transform root = rootObject.transform;
        Transform spawn = root.Find("PlayerSpawn");
        if (spawn == null || !spawn.CompareTag("PlayerSpawn"))
            throw new InvalidOperationException("Room 5 must retain its original PlayerSpawn.");
        GetOrAdd<PuzzleSelectionManager>(rootObject);
        var remove = new List<GameObject>();
        foreach (Transform child in root)
            if (GeneratedChildren.Contains(child.name)) remove.Add(child.gameObject);
        foreach (GameObject child in remove) UnityEngine.Object.DestroyImmediate(child);

        Environment(root);
        PurificationBenchController2D aspirin = Bay(root, "Room5_Level1",
            PurificationChainStage.AspirinIsolation, "room5_level1", 4f);
        PurificationBenchController2D extraction = Bay(root, "Room5_Level2",
            PurificationChainStage.Extraction, "room5_level2", 36f);
        ChemistD(root);
        Mentor(root.Find("Room5_Level2"));

        LevelManager manager = GetOrAdd<LevelManager>(rootObject);
        SetString(manager, "roomId", "room5");
        SetString(manager, "levelId", "room5_level1");
        SetString(manager, "initialObjective", aspirin.GetObjectiveOnEntry());
        SetObject(manager, "objectiveStateSource", aspirin);
        SetObject(manager, "playerSpawnPoint", spawn);
        SetObject(manager, "playerTransform", null);
        manager.ConfigureStartInitialization(true);

        Entry(root, "ArrivalTrigger", spawn.position, new Vector2(3f, 3f),
            "room5_level1", aspirin);
        Entry(root, "EntryTrigger_room5_level2", new Vector2(Divider + 2.2f, -10f),
            new Vector2(1.8f, 5f), "room5_level2", extraction);
        Gate(root, "GateToLevel2", new Vector2(Divider, -10f), "room5_level1");
        Gate(root, "ExitDoorToFinalChamber", new Vector2(East, -10f), "room5_level2");
        Transform exit = Child(root, "ExitToAspirinApplicationChamber");
        exit.position = new Vector3(East + 1.3f, -10f);
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(exit.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(1f, 3f);
        SceneTransitionTrigger transition = GetOrAdd<SceneTransitionTrigger>(exit.gameObject);
        SetString(transition, "targetSceneName", "AspirinApplicationChamber");
        SetString(transition, "requiredLevelId", "room5_level2");
        Label(exit, "ExitLabel", "EXIT", new Vector2(East - 1f, -9.5f),
            4f, new Vector2(2.2f, 1f));

        Routes(root);
        // Add floor space to the right of each bay without changing the layout
        // within the second bay. Conveyor waypoints are stored in world space.
        extraction.transform.position += Vector3.right * SecondBayShift;
        foreach (PurificationConveyorSegment2D segment in
                 extraction.GetComponentsInChildren<PurificationConveyorSegment2D>(true))
        {
            var shifted = new Vector2[segment.Waypoints.Count];
            for (int i = 0; i < shifted.Length; i++)
                shifted[i] = segment.Waypoints[i] + Vector2.right * SecondBayShift;
            segment.Configure(segment.Output, segment.Input, shifted);
        }
        Transform navigation = Child(root, "Room5_NavigationArea");
        navigation.position = new Vector3((West + East) / 2f, (North + South) / 2f);
        BoxCollider2D navigationBounds = GetOrAdd<BoxCollider2D>(navigation.gameObject);
        navigationBounds.isTrigger = true;
        navigationBounds.size = new Vector2(East - West - 2f, North - South - 2f);
        GetOrAdd<FellowLabmateNavigationArea2D>(navigation.gameObject)
            .Configure(navigationBounds, 0.5f, (1 << 0) | (1 << 3));
    }

    private static void Environment(Transform root)
    {
        Transform area = Child(root, "Environment");
        Color floor = new Color(0.91f, 0.95f, 0.94f);
        Color wall = new Color(0.25f, 0.35f, 0.43f);
        const float doorBottom = -11.5f;
        Box(area, "Floor", new Vector2((West + East) / 2f, (South + North) / 2f),
            new Vector2(East - West, North - South), floor, -20, false);
        Box(area, "WallNorth", new Vector2((West + East) / 2f, North),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(area, "WallSouth", new Vector2((West + East) / 2f, South),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(area, "WallWest", new Vector2(West, (South + North) / 2f),
            new Vector2(1f, North - South), wall, 2, true);
        Box(area, "WallEastUpper", new Vector2(East, 1.75f),
            new Vector2(1f, 20.5f), wall, 2, true);
        Box(area, "WallEastLower", new Vector2(East, (South + doorBottom) / 2f),
            new Vector2(1f, doorBottom - South), wall, 2, true);
        Box(area, "DividerUpper", new Vector2(Divider, 1.75f),
            new Vector2(1f, 20.5f), wall, 2, true);
        Box(area, "DividerLower", new Vector2(Divider, (South + doorBottom) / 2f),
            new Vector2(1f, doorBottom - South), wall, 2, true);
    }

    private static PurificationBenchController2D Bay(Transform root, string name,
        PurificationChainStage stage, string levelId, float centerX)
    {
        Transform bay = Child(root, name);
        PurificationBenchController2D bench = GetOrAdd<PurificationBenchController2D>(bay.gameObject);
        var presenter = GetOrAdd<PurificationConveyorPresenter2D>(
            Child(bay, "ConveyorPresenter").gameObject);
        bench.Configure(stage, levelId, presenter);
        float left = stage == PurificationChainStage.AspirinIsolation
            ? centerX - 10f : WorkupLeft;
        var world = GetOrAdd<PurificationWorldRoute2D>(bay.gameObject);
        TextMeshPro status = Label(bay, "SendStatus", string.Empty,
            new Vector2(stage == PurificationChainStage.AspirinIsolation
                ? left + 14f : left + 26.5f, -13.1f),
            3.3f, new Vector2(10f, 1.3f));
        world.Configure(bench, square, material, status);
        PurificationConveyorController2D choices = null;
        if (stage == PurificationChainStage.AspirinIsolation)
        {
            choices = GetOrAdd<PurificationConveyorController2D>(bay.gameObject);
            choices.Configure(bench, world);
        }
        TextMeshPro observation = Label(bay, "ObservationCaption", string.Empty,
            new Vector2(centerX, -0.1f), 3.1f, new Vector2(18f, 2f));
        presenter.Configure(bench, null, world, observation);

        Vector2 benchPoint = new Vector2(centerX + 1f, -3f);
        Transform art = Child(bay, "BenchArtSlot");
        art.position = benchPoint;
        float benchWidth = stage == PurificationChainStage.AspirinIsolation ? 23f : 31f;
        Box(art, "BenchVisual", benchPoint, new Vector2(benchWidth, 2.3f),
            new Color(0.7f, 0.79f, 0.76f), 2, false);
        Box(art, "FrontEdge", benchPoint + Vector2.down * 1.15f,
            new Vector2(benchWidth, 0.25f), new Color(0.28f, 0.39f, 0.45f), 3, false);

        Vector2 sourcePoint = new Vector2(left + 1f, -3.5f);
        Transform source = Station(bay, "SourceStation", sourcePoint, "CRUDE SAMPLE",
            new Color(0.29f, 0.43f, 0.51f));
        Box(bay, "SampleArtSlot", sourcePoint + Vector2.up * 0.15f,
            new Vector2(0.85f, 1.1f),
            stage == PurificationChainStage.AspirinIsolation
                ? new Color(0.36f, 0.7f, 0.82f) : new Color(0.63f, 0.4f, 0.68f), 6, false);
        Label(bay, "StageLabel", stage == PurificationChainStage.AspirinIsolation
                ? "5-1  ASPIRIN ISOLATION" : "5-2  ESTER WORKUP",
            new Vector2(centerX - 3f, 8.7f), 4.6f, new Vector2(14f, 1.2f));

        if (stage == PurificationChainStage.AspirinIsolation)
            AspirinStations(bay, bench, world, choices, left);
        else
            EsterWorkupStations(bay, bench, world, left);
        world.SetStatus(string.Empty);

        Vector2 sendPosition = stage == PurificationChainStage.AspirinIsolation
            ? new Vector2(left + 21f, -7f) : new Vector2(left + 28f, -11.5f);
        SendControl(bay, bench, choices, world, sendPosition);
        OverviewControl(bay, bench, sendPosition + Vector2.left * 3f);
        ResetControl(bay, bench, world, choices, stage == PurificationChainStage.AspirinIsolation
            ? new Vector2(left + 21f, -11.8f) : new Vector2(left + 20f, -14f));
        HintBoard(bay, bench, stage, centerX + 8f);
        if (stage == PurificationChainStage.Extraction)
            Child(bay, "Room5ProcessLayoutV2");
        PurificationLabRuntimeUpgrade2D.EnsureControlArtwork(bay);
        PurificationLabRuntimeUpgrade2D.EnsureButtonObstacles(bay);
        PurificationLabRuntimeUpgrade2D.EnsureTrackObstacles(bay);
        PurificationLabRuntimeUpgrade2D.EnsureProcessBoundaries(bay,
            stage == PurificationChainStage.Extraction);
        return bench;
    }

    private static void AspirinStations(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, PurificationConveyorController2D choices, float left)
    {
        Vector2 source = new Vector2(left + 1f, -3.5f);
        Vector2 cooling = new Vector2(left + 8f, -3f);
        Vector2 filtering = new Vector2(left + 15f, -3f);
        Vector2 receiverPoint = new Vector2(left + 9f, 4f);
        Vector2 productPoint = new Vector2(left + 19f, 4f);
        Selector(bay.Find("SourceStation"), choices, world,
            PurificationConveyorControlId.Feed, new Vector2(source.x + 2f, -10.2f));
        Transform bath = Station(bay, "CoolingStation", cooling, "COOLING BATH",
            new Color(0.18f, 0.54f, 0.7f));
        Box(bath, "Water", cooling, new Vector2(1.7f, 0.9f),
            new Color(0.51f, 0.84f, 0.91f), 6, false);
        Box(bath, "Beaker", cooling + Vector2.up * 0.3f,
            new Vector2(0.7f, 1.2f), new Color(0.87f, 0.93f, 0.89f), 7, false);
        Selector(bath, choices, world, PurificationConveyorControlId.CoolOutlet,
            new Vector2(cooling.x + 1.5f, -10.2f));

        Transform filter = Station(bay, "FilterStation", filtering, "FILTER FUNNEL",
            new Color(0.54f, 0.51f, 0.4f));
        Box(filter, "FunnelBowl", filtering + Vector2.up * 0.3f,
            new Vector2(2.1f, 0.8f), new Color(0.89f, 0.8f, 0.53f), 6, false);
        Box(filter, "FunnelStem", filtering + Vector2.down * 0.4f,
            new Vector2(0.5f, 0.85f), new Color(0.77f, 0.88f, 0.85f), 6, false);
        Selector(filter, choices, world, PurificationConveyorControlId.FilterOutlet,
            new Vector2(filtering.x, -10.2f));

        Transform receiver = Vessel(bay, "DirectReceiver", receiverPoint,
            "LIQUID RECEIVER", new Color(0.48f, 0.74f, 0.81f));
        BoxCollider2D receiverReach = GetOrAdd<BoxCollider2D>(receiver.gameObject);
        receiverReach.isTrigger = true;
        receiverReach.size = new Vector2(1.7f, 1.4f);
        world.RegisterReceiver(PurificationPortId.DirectReceiverIn,
            Label(receiver, "ContentsLabel", string.Empty,
                receiverPoint + Vector2.down * 1.5f, 3f, new Vector2(4.8f, 0.9f)));

        Transform product = Vessel(bay, "ProductCollectionSlot", productPoint,
            "SOLID COLLECTOR", new Color(0.83f, 0.72f, 0.4f));
        BoxCollider2D productReach = GetOrAdd<BoxCollider2D>(product.gameObject);
        productReach.isTrigger = true;
        productReach.size = new Vector2(1.7f, 1.4f);
        GetOrAdd<PurificationResultSample2D>(product.gameObject).Configure(bench,
            product.Find("VesselArtSlot").GetComponentInChildren<SpriteRenderer>(),
            product.Find("VesselLabel").GetComponent<TextMeshPro>());

        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.CoolIn,
            new Vector2(-3.5f, -3.5f), new Vector2(0.5f, -3.5f));
        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.FilterIn,
            new Vector2(-4.5f, -4.7f), new Vector2(-4.5f, -7.8f),
            new Vector2(10f, -7.8f), new Vector2(10f, -4.2f));
        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn,
            new Vector2(-6.5f, -3.4f), new Vector2(-8f, -3.4f),
            new Vector2(-8f, 6.3f), new Vector2(2.5f, 6.3f),
            new Vector2(2.5f, 5.35f));
        Segment(bay, world, PurificationPortId.CoolOut, PurificationPortId.FilterIn,
            new Vector2(3.5f, -3f), new Vector2(7.5f, -3f));
        Segment(bay, world, PurificationPortId.CoolOut, PurificationPortId.DirectReceiverIn,
            new Vector2(2f, -1.8f), new Vector2(2f, 2.5f),
            new Vector2(3f, 2.5f), new Vector2(3f, 3.15f));
        Segment(bay, world, PurificationPortId.FilterSolidOut, PurificationPortId.AspirinProductIn,
            new Vector2(10.5f, -3f), new Vector2(15.5f, -3f),
            new Vector2(15.5f, 4f), new Vector2(13.9f, 4f));
        Segment(bay, world, PurificationPortId.FilterLiquidOut, PurificationPortId.AspirinProductIn,
            new Vector2(9.7f, -1.8f), new Vector2(9.7f, 2.7f),
            new Vector2(12.1f, 2.7f), new Vector2(12.1f, 4f));
        Segment(bay, world, PurificationPortId.FilterLiquidOut, PurificationPortId.CoolIn,
            new Vector2(8f, -4.2f), new Vector2(8f, -5.8f),
            new Vector2(2.8f, -5.8f), new Vector2(2.8f, -4.2f));
        Segment(bay, world, PurificationPortId.FilterLiquidOut, PurificationPortId.DirectReceiverIn,
            new Vector2(8.2f, -1.8f), new Vector2(8.2f, 4.8f),
            new Vector2(3.9f, 4.8f));
    }

    private static void ExtractionStations(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, PurificationConveyorController2D choices, float left)
    {
        Vector2 sourcePoint = new Vector2(left + 1f, -3.5f);
        Vector2 firstPoint = new Vector2(left + 7f, -3f);
        Vector2 secondPoint = new Vector2(left + 14f, -3f);
        Transform first = SeparationFunnel(bay, "ExtractionPass1", firstPoint, "WASH 1 + SPLIT");
        Transform second = SeparationFunnel(bay, "ExtractionPass2", secondPoint, "WASH 2 + SPLIT");
        Selector(first, choices, world, PurificationConveyorControlId.Wash1,
            firstPoint + Vector2.down * 4f);
        Selector(second, choices, world, PurificationConveyorControlId.Wash2,
            secondPoint + Vector2.down * 4f);

        Vector2 jarA = new Vector2(left + 5f, 4.2f);
        Vector2 jarB = new Vector2(left + 12f, 4.2f);
        Vector2 jarC = new Vector2(left + 19f, 4.2f);
        Receiver(bay, bench, world, "BenzoateReceiverArtSlot", "A · BENZOATE",
            PurificationPortId.BenzoateJarIn, jarA,
            new Color(0.43f, 0.69f, 0.85f));
        Receiver(bay, bench, world, "PhenoxideReceiverArtSlot", "B · PHENOXIDE",
            PurificationPortId.PhenoxideJarIn, jarB,
            new Color(0.54f, 0.76f, 0.8f));
        Receiver(bay, bench, world, "OrganicReceiverArtSlot", "C · ORGANIC",
            PurificationPortId.MethylbenzeneJarIn, jarC,
            new Color(0.76f, 0.61f, 0.4f));

        Transform diverters = Child(bay, "FractionDiverters");
        Selector(diverters, choices, world, PurificationConveyorControlId.FirstAqueous,
            new Vector2(left + 5f, -10.2f));
        Selector(diverters, choices, world, PurificationConveyorControlId.SecondAqueous,
            new Vector2(left + 12f, -10.2f));
        Selector(diverters, choices, world, PurificationConveyorControlId.FinalOrganic,
            new Vector2(left + 19f, -10.2f));
        Label(bay, "FractionCue", "SET THREE RECEIVER DIVERTERS →",
            new Vector2(left + 11f, -12.4f), 3.3f, new Vector2(16f, 1f));

        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.Extraction1In,
            sourcePoint, firstPoint);
        Segment(bay, world, PurificationPortId.Extraction1OrganicOut, PurificationPortId.Extraction2In,
            firstPoint, secondPoint);
        PurificationPortId[] outputs = {
            PurificationPortId.Extraction1AqueousOut,
            PurificationPortId.Extraction2AqueousOut,
            PurificationPortId.Extraction2OrganicOut
        };
        Vector2[] origins = { firstPoint, secondPoint, secondPoint };
        PurificationPortId[] inputs = {
            PurificationPortId.BenzoateJarIn,
            PurificationPortId.PhenoxideJarIn,
            PurificationPortId.MethylbenzeneJarIn
        };
        Vector2[] destinations = { jarA, jarB, jarC };
        for (int output = 0; output < outputs.Length; output++)
            for (int jar = 0; jar < inputs.Length; jar++)
            {
                float lane = 0.8f + output * 0.42f;
                Segment(bay, world, outputs[output], inputs[jar], origins[output],
                    new Vector2(origins[output].x, lane),
                    new Vector2(destinations[jar].x, lane), destinations[jar]);
            }

        Transform methods = Child(bay, "OtherMethodsControl");
        methods.position = new Vector3(left + 1f, 5f);
        BoxCollider2D methodReach = GetOrAdd<BoxCollider2D>(methods.gameObject);
        methodReach.isTrigger = true;
        methodReach.size = new Vector2(2.5f, 1.8f);
        Box(methods, "MethodArtSlot", methods.position, methodReach.size,
            new Color(0.42f, 0.49f, 0.54f), 5, false);
        TextMeshPro methodLabel = Label(methods, "MethodLabel", "OTHER METHODS\nTRY EXTRACTION FIRST",
            methods.position + Vector3.down * 1.45f, 3.6f, new Vector2(5.5f, 1.4f));
        GetOrAdd<PurificationWorldMethod2D>(methods.gameObject).Configure(choices, methodLabel);
        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.FilterIn,
            sourcePoint, new Vector2(sourcePoint.x, 2f),
            new Vector2(left + 1f, 2f));
        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.DistillationIn,
            sourcePoint, new Vector2(sourcePoint.x, 5f));
        Segment(bay, world, PurificationPortId.FilterLiquidOut, PurificationPortId.DiagnosticIn,
            new Vector2(left + 1f, 2f), new Vector2(left + 3f, 2f));
    }

    private static void EsterWorkupStations(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, float left)
    {
        Vector2 source = new Vector2(left + 1f, -3.5f);
        Vector2 filterPoint = new Vector2(left + 7f, -3f);
        Vector2 funnelPoint = new Vector2(left + 13f, -3f);
        Vector2 dryerPoint = new Vector2(left + 19f, -3f);
        Vector2 distillPoint = new Vector2(left + 25f, -3f);
        Vector2 wastePoint = new Vector2(left + 8f, 4.5f);
        Vector2 resultPoint = new Vector2(left + 29f, 4.5f);

        Transform filter = Station(bay, "WorkupPreFilter", filterPoint, "PRE-FILTER",
            new Color(0.68f, 0.64f, 0.45f));
        Transform funnel = SeparationFunnel(bay, "WorkupFunnel", funnelPoint,
            "SEPARATING FUNNEL");
        Label(funnel, "FunnelLabel", "SEPARATING FUNNEL", funnelPoint + Vector2.up * 1.75f,
            3.6f, new Vector2(5.3f, 1f));
        Transform dryer = Station(bay, "WorkupDryer", dryerPoint, "DRYING CARTRIDGE",
            new Color(0.42f, 0.71f, 0.67f));
        Transform distill = Station(bay, "WorkupDistillation", distillPoint, "DISTILLATION",
            new Color(0.55f, 0.65f, 0.79f));
        Box(dryer, "DryingMediumArtSlot", dryerPoint,
            new Vector2(1.25f, 0.8f), new Color(0.9f, 0.89f, 0.69f), 6, false);
        Box(distill, "CondenserArtSlot", distillPoint + Vector2.up * 0.25f,
            new Vector2(1.3f, 0.7f), new Color(0.74f, 0.87f, 0.9f), 6, false);

        WorkupSelector(bay, bench, world, PurificationEsterControlId.PreFilter,
            new Vector2(filterPoint.x, -8.6f));
        WorkupSelector(bay, bench, world, PurificationEsterControlId.Wash,
            new Vector2(funnelPoint.x - 1f, -8.6f));
        WorkupSelector(bay, bench, world, PurificationEsterControlId.Outlet,
            new Vector2(funnelPoint.x, -12.3f));
        WorkupSelector(bay, bench, world, PurificationEsterControlId.Drying,
            new Vector2(dryerPoint.x + 2f, -8.6f));
        WorkupSelector(bay, bench, world, PurificationEsterControlId.Distillation,
            new Vector2(distillPoint.x + 4f, -8f));

        Vessel(bay, "AqueousWasteReceiver", wastePoint, "AQUEOUS FRACTION",
            new Color(0.49f, 0.77f, 0.83f));
        Transform result = Vessel(bay, "WorkupResultShelf", resultPoint, "RESULT SHELF",
            new Color(0.81f, 0.66f, 0.4f));
        BoxCollider2D resultReach = GetOrAdd<BoxCollider2D>(result.gameObject);
        resultReach.isTrigger = true;
        resultReach.size = new Vector2(1.8f, 1.7f);
        GetOrAdd<PurificationResultSample2D>(result.gameObject).Configure(bench,
            result.Find("VesselArtSlot").GetComponentInChildren<SpriteRenderer>(),
            result.Find("VesselLabel").GetComponent<TextMeshPro>());

        Segment(bay, world, PurificationPortId.SourceOut, PurificationPortId.WorkupPreFilterIn,
            new Vector2(24.5f, -3.5f), new Vector2(27.5f, -3.5f));
        Segment(bay, world, PurificationPortId.WorkupPreFilterOut, PurificationPortId.WorkupWashIn,
            new Vector2(30.5f, -3f), new Vector2(33.5f, -3f));
        Segment(bay, world, PurificationPortId.WorkupPreFilterBypassOut, PurificationPortId.WorkupWashIn,
            new Vector2(29f, -4.2f), new Vector2(29f, -5.8f),
            new Vector2(35f, -5.8f), new Vector2(35f, -4.2f));
        Segment(bay, world, PurificationPortId.WorkupOrganicOut, PurificationPortId.WorkupDryerIn,
            new Vector2(36.5f, -3f), new Vector2(39.5f, -3f));
        Segment(bay, world, PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupDryerIn,
            new Vector2(36f, -1.8f), new Vector2(36f, 0.6f),
            new Vector2(40.4f, 0.6f), new Vector2(40.4f, -1.8f));
        Segment(bay, world, PurificationPortId.WorkupOrganicOut, PurificationPortId.WorkupWasteIn,
            new Vector2(33.5f, -1.8f), new Vector2(31.6f, -1.8f),
            new Vector2(31.6f, 4.5f), new Vector2(30.9f, 4.5f));
        Segment(bay, world, PurificationPortId.WorkupAqueousOut, PurificationPortId.WorkupWasteIn,
            new Vector2(34.7f, -1.8f), new Vector2(34.7f, 6.5f),
            new Vector2(30f, 6.5f), new Vector2(30f, 5.35f));
        Segment(bay, world, PurificationPortId.WorkupDryerOut, PurificationPortId.WorkupDistillIn,
            new Vector2(42.5f, -3f), new Vector2(45.5f, -3f));
        Segment(bay, world, PurificationPortId.WorkupDryerBypassOut, PurificationPortId.WorkupDistillIn,
            new Vector2(41f, -4.2f), new Vector2(41f, -5.8f),
            new Vector2(47f, -5.8f), new Vector2(47f, -4.2f));
        Segment(bay, world, PurificationPortId.WorkupDistillOut, PurificationPortId.WorkupProductIn,
            new Vector2(47.4f, -1.8f), new Vector2(47.4f, 2.4f),
            new Vector2(50.2f, 2.4f), new Vector2(50.2f, 3.65f));
        Segment(bay, world, PurificationPortId.WorkupDistillBypassOut, PurificationPortId.WorkupProductIn,
            new Vector2(48.5f, -3f), new Vector2(52.8f, -3f),
            new Vector2(52.8f, 4.5f), new Vector2(51.9f, 4.5f));
        world.RefreshRoute();
    }

    private static void WorkupSelector(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, PurificationEsterControlId id, Vector2 position)
    {
        Transform control = Child(bay, id + "Lever");
        control.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(control.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(2.2f, 1.5f);
        Box(control, "LeverArtSlot", position, new Vector2(1.05f, 1.2f),
            new Color(0.35f, 0.62f, 0.76f), 7, false);
        Label(control, "LeverName", PurificationEsterWorkupControl2D.ControlName(id).ToUpperInvariant(),
            position + Vector2.up * 1.2f, 3f, new Vector2(4.8f, 0.9f));
        TextMeshPro setting = Label(control, "ChoiceLabel", "CHOOSE",
            position + Vector2.down * 1.15f, 3.3f, new Vector2(4.8f, 0.8f));
        GetOrAdd<PurificationEsterWorkupControl2D>(control.gameObject).Configure(
            bench, world, id, setting);
    }

    private static Transform Station(Transform bay, string name, Vector2 position,
        string title, Color color)
    {
        Transform station = Child(bay, name);
        station.position = position;
        Box(station, "EquipmentArtSlot", position, new Vector2(3f, 2.4f), color, 5, true);
        Label(station, "EquipmentLabel", title, position + Vector2.up * 1.75f,
            4f, new Vector2(5.2f, 1f));
        return station;
    }

    private static Transform SeparationFunnel(Transform bay, string name,
        Vector2 position, string title)
    {
        Transform station = Station(bay, name, position, title,
            new Color(0.29f, 0.42f, 0.48f));
        station.Find("EquipmentLabel").gameObject.SetActive(false);
        Box(station, "UpperLayer", position + Vector2.up * 0.32f,
            new Vector2(1.6f, 0.6f), new Color(0.77f, 0.62f, 0.39f), 6, false);
        Box(station, "LowerLayer", position + Vector2.down * 0.36f,
            new Vector2(1.6f, 0.6f), new Color(0.43f, 0.75f, 0.87f), 6, false);
        Box(station, "Tap", position + Vector2.down * 1.1f,
            new Vector2(0.45f, 0.5f), new Color(0.88f, 0.91f, 0.84f), 7, false);
        return station;
    }

    private static Transform Vessel(Transform bay, string name, Vector2 position,
        string title, Color color)
    {
        Transform vessel = Child(bay, name);
        vessel.position = position;
        Box(vessel, "VesselArtSlot", position, new Vector2(1.8f, 1.7f), color, 5, false);
        Box(vessel, "VesselNeck", position + Vector2.up * 0.95f,
            new Vector2(1.1f, 0.3f), new Color(0.87f, 0.94f, 0.89f), 6, false);
        Label(vessel, "VesselLabel", title, position + Vector2.up * 1.65f,
            3.8f, new Vector2(5.5f, 0.9f));
        return vessel;
    }

    private static void Receiver(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world,
        string name, string title, PurificationPortId input, Vector2 position, Color color)
    {
        Transform vessel = Vessel(bay, name, position, title, color);
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(vessel.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(1.7f, 1.4f);
        GetOrAdd<PurificationFractionInspect2D>(vessel.gameObject).Configure(bench,
            input, "jar " + title[0]);
        world.RegisterReceiver(input,
            Label(vessel, "ContentsLabel", string.Empty,
                position + Vector2.down * 1.6f, 3f, new Vector2(5f, 1f)));
    }

    private static void Selector(Transform station, PurificationConveyorController2D choices,
        PurificationWorldRoute2D world, PurificationConveyorControlId id, Vector2 position)
    {
        string name = id == PurificationConveyorControlId.Feed ? "FeedSelector" :
            id == PurificationConveyorControlId.CoolOutlet ? "CoolOutletSelector" :
            id == PurificationConveyorControlId.FilterOutlet ? "FilterOutletSelector" :
            id == PurificationConveyorControlId.Wash1 ? "Wash1Control" :
            id == PurificationConveyorControlId.Wash2 ? "Wash2Control" : id.ToString();
        Transform control = Child(station, name);
        control.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(control.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(2.2f, 1.1f);
        Box(control, "SwitchArtSlot", position, reach.size,
            new Color(0.22f, 0.58f, 0.65f), 8, false);
        TextMeshPro label = Label(control, "ChoiceLabel", string.Empty,
            position + Vector2.down * 1.15f, 3.4f, new Vector2(5.2f, 1.4f));
        PurificationWorldSelector2D selector =
            GetOrAdd<PurificationWorldSelector2D>(control.gameObject);
        selector.Configure(choices, id, label);
        world.RegisterSelector(selector);
    }

    private static void Segment(Transform bay, PurificationWorldRoute2D world,
        PurificationPortId output, PurificationPortId input, params Vector2[] points)
    {
        Transform routes = Child(bay, "ConveyorSegments");
        Transform item = Child(routes, output + "_to_" + input);
        PurificationConveyorSegment2D segment =
            GetOrAdd<PurificationConveyorSegment2D>(item.gameObject);
        segment.SetStyle(square, material);
        segment.Configure(output, input, points);
        world.RegisterSegment(segment);
    }

    private static void Port(Transform station, PurificationWorldRoute2D world,
        PurificationPortId id, bool output, string title, Vector2 position, bool contents = false)
    {
        Transform port = Child(station, id.ToString());
        port.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(port.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(1.15f, 0.95f);
        SpriteRenderer visual = Box(port, "PortArtSlot", position, reach.size,
            output ? new Color(0.09f, 0.53f, 0.7f) : new Color(0.28f, 0.46f, 0.68f),
            8, false);
        Label(port, "PortLabel", title, position + Vector2.down * 0.78f,
            4f, new Vector2(3f, 0.8f));
        TextMeshPro contentsLabel = contents
            ? Label(port, "ContentsLabel", string.Empty,
                position + Vector2.down * 1.55f, 3.2f, new Vector2(5.5f, 0.9f))
            : null;
        GetOrAdd<PurificationWorldPort2D>(port.gameObject)
            .Configure(world, id, output, title, visual, contentsLabel);
    }

    private static void Wash(Transform station, PurificationBenchController2D bench,
        int pass, Vector2 position)
    {
        Transform control = Child(station, "Wash" + pass + "Control");
        control.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(control.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(2.5f, 1f);
        Box(control, "DialArtSlot", position, reach.size,
            new Color(0.74f, 0.55f, 0.29f), 8, false);
        TextMeshPro label = Label(control, "WashLabel", "WASH " + pass + "\nCHOOSE",
            position + Vector2.down * 0.95f, 3.6f, new Vector2(4.5f, 1.3f));
        GetOrAdd<PurificationWorldWash2D>(control.gameObject).Configure(bench, pass, label);
    }

    private static void Pipe(Transform bay, string name, Vector2 position, Vector2 size)
    {
        Box(bay, name, position, size, new Color(0.14f, 0.58f, 0.64f), 6, false);
    }

    private static void SendControl(Transform bay, PurificationBenchController2D bench,
        PurificationConveyorController2D choices, PurificationWorldRoute2D world, Vector2 position)
    {
        Transform send = Child(bay, "SendSampleControl");
        send.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(send.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(2.6f, 1.5f);
        Box(send, "SendButton", position, reach.size,
            new Color(0.25f, 0.6f, 0.33f), 7, false);
        Label(send, "SendLabel", "SEND", position,
            4.5f, new Vector2(2.5f, 1f));
        GetOrAdd<PurificationWorldSend2D>(send.gameObject).Configure(bench, choices, world);
    }

    private static void OverviewControl(Transform bay, PurificationBenchController2D bench,
        Vector2 position)
    {
        Transform overview = Child(bay, "OverviewControl");
        overview.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(overview.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(2f, 1.5f);
        Box(overview, "ViewButton", position, reach.size,
            new Color(0.25f, 0.5f, 0.68f), 7, false);
        Label(overview, "ViewLabel", "LOOK", position,
            4.5f, new Vector2(2.5f, 1f));
        GetOrAdd<PurificationWorldOverview2D>(overview.gameObject).Configure(bench);
    }

    private static void ResetControl(Transform bay, PurificationBenchController2D bench,
        PurificationWorldRoute2D world, PurificationConveyorController2D choices,
        Vector2 position)
    {
        Transform reset = Child(bay, "ResetTrial");
        reset.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(reset.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(1.7f, 1.4f);
        Box(reset, "ResetButton", reset.position, reach.size,
            new Color(0.68f, 0.36f, 0.29f), 5, false);
        Label(reset, "ResetLabel", "RESET", reset.position + Vector3.down * 1.2f,
            3.6f, new Vector2(3f, 0.8f));
        GetOrAdd<PurificationResetControl2D>(reset.gameObject).Configure(bench, world, choices);
    }

    private static void HintBoard(Transform bay, PurificationBenchController2D bench,
        PurificationChainStage stage, float x)
    {
        Transform board = Child(bay, "ConceptHintBoard");
        board.position = new Vector3(x, North - 0.8f);
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(board.gameObject);
        solid.size = new Vector2(2.2f, 1.4f);
        SpriteRenderer face = Box(board, "BoardFace", board.position, solid.size,
            new Color(0.28f, 0.55f, 0.63f), 5, false);
        face.transform.position += Vector3.up * 0.8f;
        TextMeshPro title = Label(board, "BoardLabel", "HINT", board.position, 3.8f, new Vector2(2.2f, 0.9f));
        RoomHintBoard2D.ApplySharedArt(face, title.transform);
        GetOrAdd<PurificationHintBoard2D>(board.gameObject).Configure(bench, stage,
            stage == PurificationChainStage.AspirinIsolation
                ? "hint_room5_aspirin_chain" : "hint_room5_extraction_chain");
    }

    private static void ChemistD(Transform root)
    {
        Transform first = Child(root.Find("Room5_Level1"), "SeniorChemistDStand");
        first.position = IsolationDesk + Vector2.down * DeskStandGap;
        Transform second = Child(root.Find("Room5_Level2"), "SeniorChemistDStand");
        second.position = WorkupDesk + Vector2.down * DeskStandGap;
        Transform npc = Child(root, "SeniorChemistD");
        npc.position = first.position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(npc.gameObject);
        solid.size = Vector2.one;
        solid.isTrigger = false;
        Box(npc, "ChemistDArtSlot", npc.position, Vector2.one,
            new Color(0.55f, 0.38f, 0.73f), 7, false);
        Label(npc, "NameLabel", "SENIOR CHEMIST D",
            npc.position + Vector3.down * 1.2f, 3.8f, new Vector2(6f, 0.9f));
        Transform reach = Child(npc, "Interaction_Zone");
        reach.position = npc.position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(reach.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.5f, 2.5f);
        Transform indicator = Child(npc, "Interaction_Indicator");
        indicator.position = npc.position + Vector3.up * 1.2f;
        Box(indicator, "IndicatorArtSlot", indicator.position,
            new Vector2(0.5f, 0.5f), new Color(0.2f, 0.8f, 1f), 8, false);
        Label(indicator, "Letter", "E", indicator.position, 3.8f, new Vector2(0.7f, 0.7f));
        indicator.gameObject.SetActive(false);
        NpcInkInteractable interaction = GetOrAdd<NpcInkInteractable>(npc.gameObject);
        interaction.Configure("Senior Chemist D", "senior_chemist_d_room5_arrival",
            indicator.gameObject, true, "room5_level1", "senior_chemist_d_room5_arrival_once");
        Room5ChemistDDirector2D director = GetOrAdd<Room5ChemistDDirector2D>(npc.gameObject);
        director.Configure(interaction, first, second);
        InspectionTable(root.Find("Room5_Level1"), first.GetComponentInParent<PurificationBenchController2D>(),
            director, IsolationDesk, new Vector2(3.2f, 1f), new Vector2(3.4f, 1.4f));
        InspectionTable(root.Find("Room5_Level2"), second.GetComponentInParent<PurificationBenchController2D>(),
            director, WorkupDesk, new Vector2(3.2f, 1f), new Vector2(3.4f, 1.4f));
        GetOrAdd<NpcSpriteAnimator2D>(npc.gameObject).ConfigureIdleFacing(NpcSpriteAnimator2D.Direction.Up);
    }

    internal static void ApplyCheckingTablePlacement(Transform room)
    {
        Transform firstBay = room.Find("Room5_Level1");
        Transform secondBay = room.Find("Room5_Level2");
        firstBay.Find("ChemistDInspectionTable").position = IsolationDesk;
        secondBay.Find("ChemistDInspectionTable").position = WorkupDesk;
        firstBay.Find("SeniorChemistDStand").position = IsolationDesk + Vector2.down * DeskStandGap;
        secondBay.Find("SeniorChemistDStand").position = WorkupDesk + Vector2.down * DeskStandGap;
        Transform chemist = room.Find("SeniorChemistD");
        chemist.position = firstBay.Find("SeniorChemistDStand").position;
        if (chemist.TryGetComponent(out NpcSpriteAnimator2D animator))
            animator.ConfigureIdleFacing(NpcSpriteAnimator2D.Direction.Up);
    }

    private static void Mentor(Transform finalBay)
    {
        Transform npc = Child(finalBay, "Mentor_Purification_Final");
        npc.position = new Vector3(25f, -11f);
        BoxCollider2D body = GetOrAdd<BoxCollider2D>(npc.gameObject);
        body.isTrigger = false;
        body.size = Vector2.one;
        Box(npc, "MentorArtSlot", npc.position, Vector2.one,
            new Color(0.93f, 0.62f, 0.22f), 7, false);
        Label(npc, "NameLabel", "MENTOR", npc.position + Vector3.down * 1.2f,
            3.8f, new Vector2(4f, 0.9f));
        Transform reach = Child(npc, "Interaction_Zone");
        reach.position = npc.position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(reach.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.5f, 2.5f);
        Transform indicator = Child(npc, "Interaction_Indicator");
        indicator.position = npc.position + Vector3.up * 1.2f;
        Box(indicator, "IndicatorArtSlot", indicator.position,
            new Vector2(0.5f, 0.5f), new Color(0.2f, 0.8f, 1f), 8, false);
        Label(indicator, "Letter", "E", indicator.position,
            3.8f, new Vector2(0.7f, 0.7f));
        indicator.gameObject.SetActive(false);
        GetOrAdd<NpcInkInteractable>(npc.gameObject).Configure(
            "Mentor", "mentor_purification_final", indicator.gameObject,
            true, "room5_level2", "mentor_purification_final_once");
    }

    private static void InspectionTable(Transform bay, PurificationBenchController2D bench,
        Room5ChemistDDirector2D director, Vector2 position, Vector2 artSize,
        Vector2 reachSize)
    {
        Transform table = Child(bay, "ChemistDInspectionTable");
        table.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(table.gameObject);
        reach.isTrigger = true;
        reach.size = reachSize;
        Box(table, "TableArtSlot", position, artSize,
            new Color(0.58f, 0.44f, 0.33f), 6, false);
        TextMeshPro label = Label(table, "TableLabel", "D: CHECK JAR", position,
            3.5f, new Vector2(4.5f, 0.8f));
        label.color = new Color(0.96f, 0.95f, 0.87f);
        GetOrAdd<Room5InspectionTable2D>(table.gameObject).Configure(bench, director);
        PurificationLabRuntimeUpgrade2D.EnsureInspectionTableArtwork(bay);
    }

    private static void Routes(Transform root)
    {
        Transform routes = Child(root, "Room5_FellowLabmate_Routes");
        Route(routes, "room5_level1", West + 2f, Divider - 2f);
        Route(routes, "room5_level2", Divider + 2f, East - 2f);
    }

    private static void Route(Transform parent, string levelId, float left, float right)
    {
        Transform route = Child(parent, "Route_" + levelId);
        Transform entry = Child(route, "CompanionEntry");
        entry.position = new Vector3(levelId == "room5_level1" ? -7f : left + 1f,
            levelId == "room5_level1" ? -13f : -12f);
        Transform area = Child(route, "RoamingBounds");
        area.position = new Vector3((left + right) / 2f, -3f);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(area.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(right - left, 27f);
        Transform a = Child(route, "Waypoint_1");
        Transform b = Child(route, "Waypoint_2");
        a.position = new Vector3(levelId == "room5_level1" ? -6f : left + 2f, -10f);
        b.position = new Vector3(levelId == "room5_level1" ? 14f : 50f + SecondBayShift, 8f);
        GetOrAdd<FellowLabmateRoute2D>(route.gameObject)
            .Configure("room5", levelId, entry, bounds, new[] { a, b });
    }

    private static void Gate(Transform root, string name, Vector2 position, string requiredLevel)
    {
        Transform gate = Child(root, name);
        gate.position = position;
        BoxCollider2D collision = GetOrAdd<BoxCollider2D>(gate.gameObject);
        collision.size = new Vector2(1f, 3f);
        SpriteRenderer visual = Box(gate, "DoorVisual", position, collision.size,
            new Color(0.67f, 0.3f, 0.2f), 4, false);
        LevelGate levelGate = GetOrAdd<LevelGate>(gate.gameObject);
        SetString(levelGate, "requiredLevelId", requiredLevel);
        SetObject(levelGate, "doorSprite", visual);
        SetObject(levelGate, "doorCollider", collision);
        SetBool(levelGate, "hideWhenUnlocked", true);
    }

    private static void Entry(Transform parent, string name, Vector2 position, Vector2 size,
        string levelId, PurificationBenchController2D source)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(item.gameObject);
        trigger.isTrigger = true;
        trigger.size = size;
        LevelEntryTrigger entry = GetOrAdd<LevelEntryTrigger>(item.gameObject);
        SetString(entry, "roomId", "room5");
        SetString(entry, "levelId", levelId);
        SetString(entry, "objectiveText", source.GetObjectiveOnEntry());
        SetObject(entry, "objectiveStateSource", source);
        SetBool(entry, "triggerOnlyOnce", false);
        SetBool(entry, "suppressUnchangedEntries", true);
    }

    private static void Validate(Scene lab)
    {
        if (Find(lab, "PlayerSpawn") == null || Count<PurificationBenchController2D>(lab) != 2 ||
            Count<PurificationConveyorController2D>(lab) != 1 ||
            Count<PurificationConveyorPresenter2D>(lab) != 2 ||
            Count<PurificationWorldSelector2D>(lab) != 3 ||
            Count<PurificationEsterWorkupControl2D>(lab) != 5 ||
            Count<PurificationResultSample2D>(lab) != 2 ||
            Count<Room5InspectionTable2D>(lab) != 2 ||
            Count<NpcInkInteractable>(lab) != 2 ||
            Count<PurificationWorldPort2D>(lab) != 0 ||
            Count<LevelGate>(lab) != 2 || Count<RoomCameraZone2D>(lab) != 2 ||
            Find(lab, "ExitToAspirinApplicationChamber") == null ||
            Find(lab, "WorkupResultShelf") == null ||
            Find(lab, "Mentor_Purification_Final") == null ||
            Find(lab, "InspectResult") != null)
            throw new InvalidOperationException("Room 5 separation chain scene is incomplete.");
    }

    private static int Count<T>(Scene scene) where T : Component
    {
        int count = 0;
        foreach (GameObject root in scene.GetRootGameObjects())
            count += root.GetComponentsInChildren<T>(true).Length;
        return count;
    }

    private static Scene Open(string path, List<Scene> opened)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded) return scene;
        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        opened.Add(scene);
        return scene;
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item.gameObject;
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

    private static SpriteRenderer Box(Transform parent, string name, Vector2 position,
        Vector2 size, Color color, int order, bool solid)
    {
        Transform item = Child(parent, name);
        item.position = position;
        if (solid) GetOrAdd<BoxCollider2D>(item.gameObject).size = size;
        Transform visual = Child(item, "Visual");
        visual.localPosition = Vector3.zero;
        visual.localScale = new Vector3(size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(visual.gameObject);
        renderer.sprite = square;
        renderer.sharedMaterial = material;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static TextMeshPro Label(Transform parent, string name, string content,
        Vector2 position, float fontSize, Vector2 bounds)
    {
        Transform item = parent.Find(name);
        if (item == null)
        {
            var labelObject = new GameObject(name, typeof(RectTransform));
            labelObject.transform.SetParent(parent, false);
            item = labelObject.transform;
        }
        item.position = position;
        TextMeshPro label = GetOrAdd<TextMeshPro>(item.gameObject);
        label.text = content;
        label.fontSize = fontSize;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.11f, 0.21f, 0.27f);
        label.rectTransform.sizeDelta = bounds;
        if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
        MeshRenderer renderer = label.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 9;
        return label;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T current = target.GetComponent<T>();
        return current != null ? current : target.AddComponent<T>();
    }
    private static void SetString(UnityEngine.Object target, string field, string value)
    { Set(target, field).stringValue = value; Commit(target); }
    private static void SetBool(UnityEngine.Object target, string field, bool value)
    { Set(target, field).boolValue = value; Commit(target); }
    private static void SetObject(UnityEngine.Object target, string field, UnityEngine.Object value)
    { Set(target, field).objectReferenceValue = value; Commit(target); }
    private static SerializedProperty Set(UnityEngine.Object target, string field)
    {
        if (!edits.TryGetValue(target, out SerializedObject serialized))
        {
            serialized = new SerializedObject(target);
            edits[target] = serialized;
        }
        serialized.Update();
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new InvalidOperationException("Missing field " + field);
        return property;
    }
    private static void Commit(UnityEngine.Object target)
    {
        SerializedObject serialized = edits[target];
        serialized.ApplyModifiedPropertiesWithoutUndo();
        edits.Remove(target);
    }
}
