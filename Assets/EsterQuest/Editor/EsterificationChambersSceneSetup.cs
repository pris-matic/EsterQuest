using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EsterificationChambersSceneSetup
{
    private const float WorldLabelSizeScale = 2f;
    private const string RoomPath =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private const string HubPath =
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string RootName = "Room3-Esterification_Chambers";
    private const float EntranceWidth = Room3LayoutGeometry.EntranceWidth;
    private const float FirstChamberWidth = Room3LayoutGeometry.ChamberWidth;
    private const float ChamberWidth = Room3LayoutGeometry.ChamberWidth;
    private const float NorthEdge = Room3LayoutGeometry.NorthEdge;
    private const float SouthEdge = Room3LayoutGeometry.SouthEdge;
    private const float FloorDepth = NorthEdge - SouthEdge;
    private const float FloorCenterY = (NorthEdge + SouthEdge) / 2f;
    private const float TotalWidth = EntranceWidth + FirstChamberWidth +
        2f * ChamberWidth;
    private static readonly Vector2 GateSize = new Vector2(1f, 2f);

    private static Sprite square;
    private static Material squareMaterial;
    private static (Sprite Neutral, Sprite Acid, Sprite Alcohol) structureHexagons;

    [MenuItem("Tools/EsterQuest/Room 3/Apply Esterification Chambers Setup")]
    public static void ApplyFromCommandLine()
    {
        Scene previous = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            Scene room = Open(RoomPath, opened);
            if (room.isDirty)
            {
                throw new InvalidOperationException(
                    "Save Room 3 before applying its setup.");
            }

            Scene hub = Open(HubPath, opened);
            GameObject squareSource = Find(hub, "SampleCrate_Alcohol");
            SpriteRenderer reference = squareSource != null
                ? squareSource.GetComponent<SpriteRenderer>()
                : null;
            if (reference == null || reference.sprite == null ||
                reference.sharedMaterial == null)
            {
                throw new InvalidOperationException(
                    "The hub's sharp placeholder square is missing.");
            }

            square = reference.sprite;
            squareMaterial = reference.sharedMaterial;
            structureHexagons = LoadStructureHexagons();
            ReactionPuzzleDefinition[] puzzles = LoadDefinitions();
            Transform root = PrepareRoot(room);
            BuildEnvironment(root);
            BuildProgression(root, puzzles);
            Room3StationArtSetup.Apply(room);
            BuildRoutes(root);
            BuildNavigation(root);
            RoomCameraZoneSceneSetup.ConfigureScene(room);
            Physics2D.SyncTransforms();
            Validate(room);
            NpcSpriteArtSetup.ApplyScene(room);
            EditorSceneManager.MarkSceneDirty(room);
            EditorSceneManager.SaveScene(room);
            Debug.Log("Room 3 setup complete: entrance, three reaction " +
                "models, gates, mentor, routes, and navigation area.");
        }
        finally
        {
            for (int index = opened.Count - 1; index >= 0; index--)
            {
                if (opened[index].IsValid() && opened[index].isLoaded)
                {
                    EditorSceneManager.CloseScene(opened[index], true);
                }
            }

            if (previous.IsValid() && previous.isLoaded)
            {
                SceneManager.SetActiveScene(previous);
            }
        }
    }

    private static (Sprite Neutral, Sprite Acid, Sprite Alcohol) LoadStructureHexagons()
    {
        const string path = "Assets/EsterQuest/OwnAssets/Puzzles/hexagons.png";
        Sprite[] tiles = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        Sprite FindTile(string name) => tiles.Single(tile => tile.name == name);
        return (FindTile("hexagons_0"), FindTile("hexagons_1"), FindTile("hexagons_2"));
    }

    private static ReactionPuzzleDefinition[] LoadDefinitions()
    {
        var result = new ReactionPuzzleDefinition[3];
        for (int level = 1; level <= 3; level++)
        {
            string path = "Assets/EsterQuest/Data/Esterification/" +
                $"Room3Level{level}.asset";
            ReactionPuzzleDefinition definition =
                AssetDatabase.LoadAssetAtPath<ReactionPuzzleDefinition>(path);
            if (definition == null)
            {
                throw new InvalidOperationException(
                    $"Room 3 requires asset '{path}'.");
            }

            if (!definition.TryValidate(out string error))
            {
                throw new InvalidOperationException(
                    $"Room 3 requires valid asset '{path}': {error}");
            }

            result[level - 1] = definition;
        }

        return result;
    }

    private static Transform PrepareRoot(Scene room)
    {
        GameObject root = Find(room, RootName);
        if (root == null || root.transform.parent != null)
        {
            throw new InvalidOperationException(
                $"Room 3 requires its exact '{RootName}' root.");
        }

        // Replace only the hierarchy generated by this setup, so a second
        // application cannot leave stale dividers or duplicate actors.
        foreach (string legacy in new[] {
            "Level-Layout", "CentralHub", "Environment", "Entrance",
            "Chamber1", "Chamber2", "FinalChamber",
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge", "GateToLevel2", "GateToLevel3",
            "ExitToReactionSetupWing", "ExitDoorToReactionSetupWing",
            "Stage3_FellowLabmate_Routes",
            "Stage3_FellowLabmate_NavigationArea", "Room3_ChemistB",
            "Room3_ChemistTravelPaths" })
        {
            Transform child = root.transform.Find(legacy);
            if (child != null)
            {
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        root.transform.position = Vector3.zero;
        root.transform.rotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        GetOrAdd<PuzzleSelectionManager>(root);
        return root.transform;
    }

    private static void BuildEnvironment(Transform root)
    {
        Transform environment = Child(root, "Environment");
        Box(environment, "Floor", new Vector2(TotalWidth / 2f, FloorCenterY),
            new Vector2(TotalWidth, FloorDepth),
            new Color(0.95f, 0.96f, 0.94f), -20, false);
        Color wall = new Color(0.25f, 0.35f, 0.43f);
        Box(environment, "Wall_West", new Vector2(0f, FloorCenterY),
            new Vector2(1f, FloorDepth + 1f), wall, 2, true);
        float upperWallCenter = (NorthEdge + 1f) / 2f;
        float upperWallDepth = NorthEdge - 1f;
        Box(environment, "Wall_East_North",
            new Vector2(TotalWidth, upperWallCenter),
            new Vector2(1f, upperWallDepth), wall, 2, true);
        float lowerWallCenter = (SouthEdge - 1f) / 2f;
        float lowerWallDepth = -1f - SouthEdge;
        Box(environment, "Wall_East_South", new Vector2(TotalWidth, lowerWallCenter),
            new Vector2(1f, lowerWallDepth), wall, 2, true);
        Box(environment, "Wall_North", new Vector2(TotalWidth / 2f, NorthEdge),
            new Vector2(TotalWidth + 1f, 1f), wall, 2, true);
        Box(environment, "Wall_South", new Vector2(TotalWidth / 2f, SouthEdge),
            new Vector2(TotalWidth + 1f, 1f), wall, 2, true);

        foreach (float x in new[] {
            EntranceWidth + FirstChamberWidth,
            EntranceWidth + FirstChamberWidth + ChamberWidth })
        {
            Box(environment, $"Divider_{x}_North",
                new Vector2(x, upperWallCenter),
                new Vector2(1f, upperWallDepth),
                wall, 2, true);
            Box(environment, $"Divider_{x}_South",
                new Vector2(x, lowerWallCenter), new Vector2(1f, lowerWallDepth),
                wall, 2, true);
        }
    }

    private static void BuildProgression(
        Transform root, ReactionPuzzleDefinition[] puzzles)
    {
        Transform entrance = Child(root, "Entrance");
        Transform spawn = Child(entrance, "PlayerSpawn");
        spawn.position = new Vector3(3f, 0f, 0f);
        spawn.gameObject.tag = "PlayerSpawn";
        Transform entranceDoor = Child(spawn, "EntranceDoorClosed");
        entranceDoor.localPosition = new Vector3(-3f, 0f, 0f);
        entranceDoor.localScale = new Vector3(1f, 2f, 1f);
        SpriteRenderer doorVisual = GetOrAdd<SpriteRenderer>(entranceDoor.gameObject);
        doorVisual.sprite = square;
        doorVisual.sharedMaterial = squareMaterial;
        doorVisual.color = new Color(0.65f, 0.3f, 0.12f);
        doorVisual.sortingOrder = 8;
        BoxCollider2D doorBody = GetOrAdd<BoxCollider2D>(entranceDoor.gameObject);
        doorBody.isTrigger = false;
        doorBody.size = Vector2.one;
        LevelManager entranceManager = GetOrAdd<LevelManager>(
            entrance.gameObject);
        Room3EntranceObjectiveState entranceObjective =
            GetOrAdd<Room3EntranceObjectiveState>(entrance.gameObject);
        entranceObjective.Configure(
            DisplayObjective(1), puzzles);
        ConfigureLevelManager(
            entranceManager, "room3_level0",
            DisplayObjective(1),
            true, spawn);
        SetObject(entranceManager, "objectiveStateSource",
            entranceObjective);

        Transform first = BuildPushChamber(root,
            "Level3-1_ReactantProductSort", 1, puzzles[0], EntranceWidth);
        float secondLeft = EntranceWidth + FirstChamberWidth;
        float thirdLeft = secondLeft + ChamberWidth;
        Transform second = BuildPushChamber(root,
            "Level3-2_EsterModel", 2, puzzles[1], secondLeft);
        BuildPushChamber(root,
            "Level3-3_SalicylateBridge", 3, puzzles[2], thirdLeft);
        CreateGate(first, "GateToLevel2", new Vector2(secondLeft, 0f),
            "room3_level1");
        CreateGate(second, "GateToLevel3", new Vector2(thirdLeft, 0f),
            "room3_level2");
        BuildChemistB(root);

        CreateGate(root, "ExitDoorToReactionSetupWing",
            new Vector2(TotalWidth, 0f), "room3_level3");

        Transform exit = Child(root, "ExitToReactionSetupWing");
        exit.position = new Vector3(TotalWidth + 1.2f, 0f, 0f);
        BoxCollider2D exitCollider = GetOrAdd<BoxCollider2D>(
            exit.gameObject);
        exitCollider.isTrigger = true;
        exitCollider.size = GateSize;
        SceneTransitionTrigger transition =
            GetOrAdd<SceneTransitionTrigger>(exit.gameObject);
        SetString(transition, "targetSceneName", "ReactionSetupWing");
        SetString(transition, "requiredLevelId", "room3_level3");
        Label(exit, "ExitLabel", "TO REACTION SETUP WING",
            new Vector2(TotalWidth - 4f, 3.5f), 1.3f,
            new Vector2(8f, 2f));
    }

    private static Transform BuildPushChamber(
        Transform root, string name, int level,
        ReactionPuzzleDefinition definition, float left)
    {
        float width = ChamberWidth;
        float workCenter = left + 19f;
        Transform chamber = Child(root, name);
        ConfigureChamber(chamber, definition,
            new Vector2(left + 1.5f, 0f), width);
        StructureHintBoard(chamber,
            new Vector2(left + 38f, NorthEdge), $"disc_room3_scent_hint_level{level}");
        ReactionPuzzleController controller = GetOrAdd<ReactionPuzzleController>(
            Child(chamber, "ReactionModel").gameObject);

        Transform movement = Child(chamber, "PushMovementBounds");
        movement.position = new Vector3(left + width / 2f, -2f, 0f);
        BoxCollider2D movementBounds = GetOrAdd<BoxCollider2D>(movement.gameObject);
        movementBounds.isTrigger = true;
        movementBounds.size = new Vector2(width - 2f, 12f);

        if (definition.slots == null || definition.slots.Length != 2)
            throw new InvalidOperationException(
                $"{definition.name} needs acid and alcohol input slots.");
        var pushed = new List<ReactionPushToken>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal);
        for (int roleIndex = 0; roleIndex < definition.slots.Length; roleIndex++)
        {
            string[] accepted = definition.slots[roleIndex].acceptedComponentIds;
            for (int index = 0; index < accepted.Length; index++)
            {
                string componentId = accepted[index];
                if (!seenIds.Add(componentId))
                    throw new InvalidOperationException(
                        $"{definition.name} uses {componentId} in both input roles.");
                ReactionComponentDefinition component =
                    definition.FindComponent(componentId);
                if (component == null)
                    throw new InvalidOperationException(
                        $"{definition.name} lacks pushed input {componentId}.");
                float rowX = roleIndex == 0
                    ? left + (accepted.Length == 1 ? 8f : 4.5f + index * 5f)
                    : left + (accepted.Length == 2 ? 31.5f + index * 5f
                        : 29f + index * 5f);
                Vector2 position = new Vector2(rowX, 2f);
                pushed.Add(PushToken(chamber, movementBounds, component,
                    position));
            }
        }

        Transform zoneObject = Child(chamber, "ReactionInputZone");
        zoneObject.position = new Vector3(left + 21f, -3f, 0f);
        BoxCollider2D zoneCollider = GetOrAdd<BoxCollider2D>(zoneObject.gameObject);
        zoneCollider.isTrigger = true;
        zoneCollider.size = new Vector2(4f, 2.5f);
        Visual(zoneObject, "ZoneVisual", zoneCollider.size,
            new Color(0.35f, 0.83f, 0.88f, 0.22f), 0);
        TextMeshPro zoneLabel = Label(zoneObject, "StatusLabel",
            "Push one acid and one alcohol to the marked docks",
            new Vector2(workCenter, 0f), 1.05f,
            new Vector2(22f, 1f));
        ReactionCombinationZone zone = GetOrAdd<ReactionCombinationZone>(
            zoneObject.gameObject);
        zone.Configure(definition, zoneLabel);
        zone.SetStructureAssemblyMode(true);
        InputDock(zoneObject, zone, definition.slots[0].slotId,
            "AcidDock", "ACID",
            new Vector2(left + 6f, -3f));
        InputDock(zoneObject, zone, definition.slots[1].slotId,
            "AlcoholDock", "ALCOHOL",
            new Vector2(left + 34f, -3f));

        ReactionTransformationPresenter presenter =
            BuildPresenter(chamber, definition, left + 35f, -15.4f);
        controller.Configure(definition, Array.Empty<ReactionSlot>(), zone,
            presenter, Array.Empty<ReactionComponentToken>(),
            pushed.ToArray());
        ReactionStructureBench2D bench = BuildStructureBench(chamber,
            controller, zone, definition, workCenter, level);
        controller.AttachStructureBench(bench);
        ActionStation(chamber, controller, ReactionStationAction.RunModel,
            new Vector2(left + 33f, -10.7f));
        ActionStation(chamber, controller, ReactionStationAction.Reset,
            new Vector2(left + 38f, -10.7f));
        if (level == 3)
            BuildMentor(chamber, new Vector2(TotalWidth - 4f, -3.4f));
        WireEntryObjective(chamber, definition, controller);
        BuildCheckTable(chamber, controller,
            new Vector2(left + 39f, -6f));
        return chamber;
    }

    private static ReactionStructureBench2D BuildStructureBench(
        Transform chamber, ReactionPuzzleController controller,
        ReactionCombinationZone zone, ReactionPuzzleDefinition definition,
        float center, int level)
    {
        Transform root = Child(chamber, "StructureAssemblyBench");
        ReactionStructureBench2D bench = GetOrAdd<ReactionStructureBench2D>(
            root.gameObject);
        Label(root, "BenchTitle", level == 1
                ? "BUILD ESTER"
                : "BUILD ESTER + WATER",
            new Vector2(center, -2f), 1f,
            new Vector2(18f, 1f));
        TextMeshPro acidWhole = Label(root, "WholeAcid",
            "WHOLE ACID\nAWAITING CART",
            new Vector2(center - 13f, -5.2f), 1f,
            new Vector2(7f, 1.8f));
        TextMeshPro alcoholWhole = Label(root, "WholeAlcohol",
            "WHOLE ALCOHOL\nAWAITING CART",
            new Vector2(center + 15f, -5.2f), 1f,
            new Vector2(7f, 1.8f));
        TextMeshPro status = Label(root, "AssemblyStatus",
            "Dock either reactant to reveal its own parts.",
            new Vector2(center, -4.6f), 1f,
            new Vector2(18f, 1.2f));
        TextMeshPro runStatus = Label(root, "RunStatus",
            "Dock either reactant to reveal its own parts.",
            new Vector2(center + 14f, -19.2f), 1f,
            new Vector2(11f, 1.8f));
        TextMeshPro carriedPiece = Label(root, "CarriedPiece",
            string.Empty, new Vector2(center, -3.3f), 1f,
            new Vector2(10f, 1.2f));
        Label(root, "AcidTrayHeading", "ACID PARTS · E TO SELECT",
            new Vector2(center - 13f, -6.9f), 1f,
            new Vector2(13f, 0.9f));
        Label(root, "AlcoholTrayHeading", "ALCOHOL PARTS · E TO SELECT",
            new Vector2(center + 12f, -6.9f), 1f,
            new Vector2(13f, 0.9f));
        var pieceControls = new ReactionStructureWorldControl2D[(int)ReactionStructurePieceRole.AlcoholSide + 1];
        for (int index = 0; index < pieceControls.Length; index++)
        {
            var role = (ReactionStructurePieceRole)index;
            bool acidRole = role <= ReactionStructurePieceRole.PhenolicOH;
            int sideIndex = acidRole ? (int)role : (int)role - 4;
            Vector2 at = acidRole
                ? role == ReactionStructurePieceRole.PhenolicOH
                    ? new Vector2(center - 13f, -10.7f)
                    : new Vector2(center - 15f + sideIndex * 3f, -8.6f)
                : new Vector2(center + 9f + sideIndex * 3f, -8.6f);
            pieceControls[(int)role] = StructureControl(root, bench,
                "LooseGroup_" + role, ReactionStructureControlKind.Piece,
                (int)role, at, "?", acidRole
                    ? new Color(0.90f, 0.65f, 0.48f)
                    : new Color(0.54f, 0.77f, 0.91f),
                new Vector2(2.35f, 1.65f));
        }
        Label(root, "EsterHeading", level == 1
                ? "ESTER LINK"
                : level == 2 ? "MATCH TARGET" : "NO TARGET",
            new Vector2(center, -5.8f), 1f,
            new Vector2(11f, 1f));
        Transform diagramRoot = Child(root, "MoleculeDiagram");
        diagramRoot.position = new Vector3(center, Room3StationArtSetup.AssemblyY, 0f);
        ReactionStructureDiagram2D diagram =
            GetOrAdd<ReactionStructureDiagram2D>(diagramRoot.gameObject);
        diagram.Configure(squareMaterial, null, structureHexagons.Neutral,
            structureHexagons.Acid, structureHexagons.Alcohol);
        var sockets = new List<ReactionStructureWorldControl2D>();
        var layout = new ReactionStructureDiagramLayout(null);
        for (int index = 0; index <= (int)ReactionStructureSocket.WaterH; index++)
        {
            var socket = (ReactionStructureSocket)index;
            if (socket == ReactionStructureSocket.ProductPhenolicOH && level != 3)
                continue;
            Vector2 position = diagramRoot.TransformPoint(layout.CenterAt(socket));
            sockets.Add(StructureControl(root, bench,
                "Socket_" + socket, ReactionStructureControlKind.Socket,
                (int)socket, position,
                "+", socket == ReactionStructureSocket.WaterOH ||
                    socket == ReactionStructureSocket.WaterH
                    ? new Color(0.35f, 0.73f, 0.76f, 0.45f)
                    : new Color(0.42f, 0.71f, 0.49f, 0.45f),
                new Vector2(0.65f, 0.65f)));
        }
        Label(root, "WaterHeading", level == 1
                ? "WATER FORMS FROM ACID OH + ALCOHOL H"
                : "WATER · ACCOUNT FOR THE REMOVED OH AND H",
            new Vector2(center, -14.55f), 1f,
            new Vector2(17f, 1f));
        bench.Configure(zone, definition, controller, status, runStatus,
            carriedPiece, level, acidWhole,
            alcoholWhole, pieceControls, sockets.ToArray(), diagram);
        return bench;
    }

    private static ReactionStructureWorldControl2D StructureControl(
        Transform parent, ReactionStructureBench2D bench, string name,
        ReactionStructureControlKind kind, int index,
        Vector2 position, string caption, Color color, Vector2 size)
    {
        Transform root = Child(parent, name);
        root.position = position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(root.gameObject);
        trigger.isTrigger = true;
        trigger.size = size + new Vector2(0.3f, 0.3f);
        SpriteRenderer tile = Visual(root, "Tile", size, color, 5);
        TextMeshPro label = Label(root, "Caption", caption, position,
            kind == ReactionStructureControlKind.Socket ? 0.35f : 1f,
            size - new Vector2(0.2f, 0.1f));
        ReactionStructureWorldControl2D control =
            GetOrAdd<ReactionStructureWorldControl2D>(root.gameObject);
        control.Configure(bench, kind, index, label, tile, color);
        return control;
    }

    private static ReactionTransformationPresenter BuildPresenter(
        Transform chamber, ReactionPuzzleDefinition definition,
        float center, float shelfY)
    {
        Transform output = Child(chamber, "OutputShelf");
        Box(output, "Shelf", new Vector2(center, shelfY),
            new Vector2(10f, 0.5f), new Color(0.48f, 0.60f, 0.68f), 3,
            true);
        Label(output, "ShelfLabel", "ESTER + WATER OUTPUT",
            new Vector2(center, shelfY + 1.7f), 1.1f,
            new Vector2(10f, 1f));
        Transform presenterObject = Child(output, "Transformation");
        ReactionTransformationPresenter presenter = GetOrAdd<
            ReactionTransformationPresenter>(presenterObject.gameObject);
        TextMeshPro note = Label(presenterObject, "RepresentationNote",
            string.Empty, new Vector2(center - 2f, shelfY - 2.2f), 1f,
            new Vector2(14f, 1.8f));
        TextMeshPro acidFragment = Label(presenterObject,
            "AcidFragmentLabel", string.Empty,
            new Vector2(center - 7f, shelfY + 2.9f), 1f,
            new Vector2(5f, 0.8f));
        TextMeshPro alcoholFragment = Label(presenterObject,
            "AlcoholFragmentLabel", string.Empty,
            new Vector2(center - 2f, shelfY + 2.9f), 1f,
            new Vector2(5f, 0.8f));
        TextMeshPro retainedGroup = Label(presenterObject,
            "RetainedGroupLabel", string.Empty,
            new Vector2(center + 3f, shelfY + 2.9f), 1f,
            new Vector2(5f, 0.8f));
        ReactionTransformationDefinition target = definition.TargetRecipe;
        if (target == null || target.productComponentIds.Length != 2)
            throw new InvalidOperationException(
                $"{definition.name} needs one target ester and water.");
        var visuals = new GameObject[2];
        for (int index = 0; index < visuals.Length; index++)
        {
            ReactionComponentDefinition product =
                definition.FindComponent(target.productComponentIds[index]);
            Transform model = Child(presenterObject,
                index == 0 ? "EsterSampleTemplate" : "WaterOutput");
            model.position = new Vector3(center - 2.5f + index * 5f,
                shelfY + 0.8f, 0f);
            Visual(model, "Box", new Vector2(1.5f, 1.5f),
                new Color(0.3f, 0.72f, 0.38f), 6);
            SolidBody(model, new Vector2(1.5f, 1.5f));
            Label(model, "NameLabel",
                product.displayName + "\n" + product.formula,
                new Vector2(model.position.x, shelfY - 1.3f), 1.15f,
                new Vector2(5f, 1.2f));
            visuals[index] = model.gameObject;
        }
        Transform leftovers = Child(presenterObject, "LeftoverReactantCues");
        Color fadedReactant = new Color(0.43f, 0.49f, 0.52f, 0.48f);
        Box(leftovers, "AcidSilhouette",
            new Vector2(center - 5f, shelfY + 0.5f),
            new Vector2(1.1f, 1.1f),
            fadedReactant, 4, false);
        Box(leftovers, "AlcoholSilhouette",
            new Vector2(center - 2f, shelfY + 0.5f),
            new Vector2(1.1f, 1.1f),
            fadedReactant, 4, false);
        Label(leftovers, "CueLabel", "SOME REACTANTS MAY REMAIN",
            new Vector2(center - 3.5f, shelfY - 2.5f), 1f,
            new Vector2(12f, 0.9f));
        leftovers.gameObject.SetActive(false);
        presenter.Configure(note, visuals, leftovers.gameObject,
            acidFragment, alcoholFragment, retainedGroup);
        return presenter;
    }

    private static void BuildCheckTable(Transform chamber,
        ReactionPuzzleController controller, Vector2 position)
    {
        Transform table = Child(chamber, "SeniorChemistB_CheckTable");
        table.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(table.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(3f, 3f);
        Box(table, "SolidTable", table.position,
            new Vector2(2.5f, 0.8f), new Color(0.50f, 0.36f, 0.23f),
            5, true);
        Label(table, "TableLabel", "ESTER CHECK",
            new Vector2(table.position.x, table.position.y - 1.3f), 1.2f,
            new Vector2(5f, 1f));
        Transform snap = Child(table, "SampleSnapPoint");
        snap.position = table.position + new Vector3(0f, 0.4f, 0f);
        Transform stand = Child(table, "ChemistStandPosition");
        stand.position = table.position + new Vector3(0f, 2f, 0f);
        GetOrAdd<EsterCheckTable>(table.gameObject);
    }

    private static void BuildChemistB(Transform root)
    {
        string[] levels = {
            "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
            "Level3-3_SalicylateBridge"
        };
        var positions = new Transform[levels.Length];
        var tables = new EsterCheckTable[levels.Length];
        var puzzles = new ReactionPuzzleController[levels.Length];
        for (int index = 0; index < levels.Length; index++)
        {
            Transform level = root.Find(levels[index]);
            Transform table = level.Find("SeniorChemistB_CheckTable");
            positions[index] = table.Find("ChemistStandPosition");
            tables[index] = table.GetComponent<EsterCheckTable>();
            puzzles[index] = level.Find("ReactionModel")
                .GetComponent<ReactionPuzzleController>();
        }

        Transform pathRoot = Child(root, "Room3_ChemistTravelPaths");
        Transform entranceStand = Child(pathRoot, "EntranceStandPosition");
        entranceStand.position = new Vector3(4.5f, 1.5f, 0f);
        Transform actor = Child(root, "Room3_ChemistB");
        actor.position = entranceStand.position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(actor.gameObject);
        solid.isTrigger = false;
        solid.size = Vector2.one;
        Visual(actor, "Body_Box", Vector2.one,
            new Color(0.30f, 0.68f, 0.32f), 7);
        Label(actor, "NPC_Label", "Senior Chemist B",
            actor.position + new Vector3(0f, -1.5f), 1.2f,
            new Vector2(5f, 1.5f));
        Transform interaction = Child(actor, "Interaction_Zone");
        // Keep B's talk prompt clear of the checking table's sample prompt.
        interaction.position = actor.position + new Vector3(0f, 1.2f, 0f);
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(
            interaction.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.3f, 2.3f);
        Transform indicator = Child(actor, "Interaction_Indicator");
        indicator.position = actor.position + new Vector3(0f, 1.3f);
        Visual(indicator, "Box", new Vector2(0.5f, 0.5f),
            new Color(0.2f, 0.8f, 1f), 8);
        Label(indicator, "Letter", "E", indicator.position,
            1.5f, new Vector2(0.6f, 0.6f));
        indicator.gameObject.SetActive(false);
        NpcInkInteractable npc = GetOrAdd<NpcInkInteractable>(
            actor.gameObject);
        npc.Configure("Senior Chemist B", "senior_chemist_b_room3_arrival",
            indicator.gameObject);

        var paths = new ChemistTravelRoute[3];
        Transform firstPath = Child(pathRoot, "ToTable1");
        paths[0] = new ChemistTravelRoute { waypoints =
            new[] {
                Waypoint(firstPath, "LeaveEntrance", 4.5f, 1.5f),
                Waypoint(firstPath, "EnterLevel1", EntranceWidth + 2f, 0f),
                Waypoint(firstPath, "CrossLevel1",
                    positions[0].position.x + 1f, 0f),
                Waypoint(firstPath, "BesideTable",
                    positions[0].position.x + 1f, positions[0].position.y),
                positions[0]
            } };
        for (int destination = 1; destination < paths.Length; destination++)
        {
            float divider = EntranceWidth + FirstChamberWidth +
                (destination - 1) * ChamberWidth;
            float targetX = positions[destination].position.x;
            Transform path = Child(pathRoot, "ToTable" + (destination + 1));
            paths[destination] = new ChemistTravelRoute { waypoints =
                new[] {
                    Waypoint(path, "LeaveTable", divider - 2f,
                        positions[destination - 1].position.y),
                    Waypoint(path, "Approach", divider - 2f, 0f),
                    Waypoint(path, "Door", divider, 0f),
                    Waypoint(path, "BeyondDoor", divider + 1.5f, 0f),
                    Waypoint(path, "ClearInputs", divider + 1.5f, 0f),
                    Waypoint(path, "TableApproach", targetX + 2f, 0f),
                    Waypoint(path, "BesideTable", targetX + 2f,
                        positions[destination].position.y),
                    positions[destination]
                } };
        }
        Room3ChemistBDirector director = GetOrAdd<Room3ChemistBDirector>(
            actor.gameObject);
        director.Configure(npc, positions, paths);
        director.ConfigureEntranceWelcome(entranceStand,
            interaction.gameObject, "senior_chemist_b_room3_arrival",
            "senior_chemist_b_room3_arrival_once");
        for (int index = 0; index < tables.Length; index++)
            tables[index].Configure(puzzles[index],
                tables[index].transform.Find("SampleSnapPoint"), npc,
                director);
    }

    private static Transform Waypoint(Transform parent,
        string name, float x, float y)
    {
        Transform point = Child(parent, name);
        point.position = new Vector3(x, y, 0f);
        return point;
    }

    private static void StructureHintBoard(Transform parent,
        Vector2 position, string journalEntryId)
    {
        Transform board = Child(parent, "ScentHintBoard");
        board.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(board.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.2f, 0.7f);
        SpriteRenderer face = Visual(board, "Box", solid.size,
            new Color(0.28f, 0.56f, 0.68f), 4);
        TextMeshPro title = Label(board, "Title", "S",
            position, 0.65f, new Vector2(1.2f, 0.7f));
        RoomHintBoard2D.ApplySharedArt(face, title.transform);
        RoomHintBoard2D.ConfigureDiscoveryBoard(board.gameObject, journalEntryId);
    }

    private static void ConfigureChamber(
        Transform chamber, ReactionPuzzleDefinition definition,
        Vector2 triggerPosition, float width)
    {
        int level = definition.levelId == "room3_level1" ? 1 :
            definition.levelId == "room3_level2" ? 2 : 3;
        string displayObjective = DisplayObjective(level);
        LevelManager manager = GetOrAdd<LevelManager>(chamber.gameObject);
        ConfigureLevelManager(manager, definition.levelId,
            displayObjective, false, null);
        ConfigureEntryTrigger(chamber,
            $"EntryTrigger_{definition.levelId}", triggerPosition,
            definition.levelId, displayObjective);
        if (level < 3)
        {
            // Restore the previous chamber's objective when the player
            // walks back through an opened gate.
            ConfigureEntryTrigger(chamber,
                $"ReturnTrigger_{definition.levelId}",
                triggerPosition + Vector2.right * (width - 3f),
                definition.levelId, displayObjective);
        }
    }

    private static void ConfigureEntryTrigger(Transform chamber,
        string name, Vector2 position, string levelId,
        string displayObjective)
    {
        Transform entry = Child(chamber, name);
        entry.position = new Vector2(position.x, FloorCenterY);
        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(entry.gameObject);
        collider.isTrigger = true;
        collider.size = new Vector2(1f, FloorDepth);
        LevelEntryTrigger trigger =
            GetOrAdd<LevelEntryTrigger>(entry.gameObject);
        SetString(trigger, "roomId", "room3");
        SetString(trigger, "levelId", levelId);
        SetString(trigger, "objectiveText", displayObjective);
        SetBool(trigger, "triggerOnlyOnce", false);
        SetBool(trigger, "suppressUnchangedEntries", true);
    }

    private static void WireEntryObjective(Transform chamber,
        ReactionPuzzleDefinition definition, ReactionPuzzleController controller)
    {
        foreach (string prefix in new[] { "EntryTrigger_", "ReturnTrigger_" })
        {
            Transform entry = chamber.Find(prefix + definition.levelId);
            if (entry != null)
            {
                SetObject(entry.GetComponent<LevelEntryTrigger>(),
                    "objectiveStateSource", controller);
            }
        }
    }

    private static string DisplayObjective(int level)
    {
        switch (level)
        {
            case 1: return "Create ethyl ethanoate.";
            case 2: return "Create propyl ethanoate.";
            default: return "Create methyl salicylate.";
        }
    }

    private static void ConfigureLevelManager(
        LevelManager manager, string levelId, string objective,
        bool initialize, Transform spawn)
    {
        SetString(manager, "roomId", "room3");
        SetString(manager, "levelId", levelId);
        SetString(manager, "initialObjective", objective);
        manager.ConfigureStartInitialization(initialize);
        SetObject(manager, "playerSpawnPoint", spawn);
        SetObject(manager, "playerTransform", null);
    }

    private static ReactionComponentToken SelectableToken(
        Transform parent, ReactionPuzzleController controller,
        ReactionComponentDefinition component, Vector2 position)
    {
        Transform tokenObject = Child(parent,
            "Card_" + component.componentId);
        tokenObject.position = position;
        BoxCollider2D collider =
            GetOrAdd<BoxCollider2D>(tokenObject.gameObject);
        collider.isTrigger = true;
        collider.size = new Vector2(1.5f, 1.5f);
        SolidBody(tokenObject, collider.size);
        Visual(tokenObject, "Box", new Vector2(1.5f, 1.5f),
            new Color(0.35f, 0.64f, 0.84f), 5);
        Label(tokenObject, "NameLabel",
            component.displayName + "\n" + component.formula,
            position + new Vector2(0f, -1.5f), 1.25f,
            new Vector2(4.8f, 2f));
        ReactionComponentToken token =
            GetOrAdd<ReactionComponentToken>(tokenObject.gameObject);
        token.Configure(controller, component.componentId);
        return token;
    }

    private static ReactionSlot PredictionSlot(
        Transform parent, ReactionPuzzleController controller,
        ReactionSlotDefinition definition, Vector2 position)
    {
        Transform slotObject = Child(parent,
            "Slot_" + definition.slotId);
        slotObject.position = position;
        BoxCollider2D collider =
            GetOrAdd<BoxCollider2D>(slotObject.gameObject);
        collider.isTrigger = true;
        collider.size = new Vector2(1.7f, 1.7f);
        SolidBody(slotObject, collider.size);
        Visual(slotObject, "Box", new Vector2(1.7f, 1.7f),
            new Color(0.28f, 0.72f, 0.56f, 0.7f), 3);
        Label(slotObject, "RoleLabel", definition.label,
            position + new Vector2(0f, 1.25f), 1.3f,
            new Vector2(5.2f, 1.5f));
        ReactionSlot slot = GetOrAdd<ReactionSlot>(slotObject.gameObject);
        slot.Configure(controller, definition.slotId);
        return slot;
    }

    private static void InputDock(
        Transform zone, ReactionCombinationZone owner, string slotId,
        string name, string roleLabel, Vector2 position)
    {
        Transform dock = Child(zone, name);
        dock.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(dock.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(1.8f, 2.2f);
        Visual(dock, "DockVisual", reach.size,
            name == "AcidDock"
                ? new Color(0.28f, 0.61f, 0.87f, 0.55f)
                : new Color(0.93f, 0.67f, 0.30f, 0.55f), 1);
        Label(dock, "RoleLabel", roleLabel,
            position + new Vector2(0f, 1.7f), 1f,
            new Vector2(3f, 0.9f));
        GetOrAdd<ReactionInputDock2D>(dock.gameObject)
            .Configure(owner, slotId);
    }

    private static ReactionPushToken PushToken(
        Transform parent, Collider2D bounds,
        ReactionComponentDefinition component, Vector2 position)
    {
        Transform objectTransform = Child(parent,
            "Push_" + component.componentId);
        objectTransform.position = position;
        objectTransform.gameObject.layer = 3;
        BoxCollider2D collider =
            GetOrAdd<BoxCollider2D>(objectTransform.gameObject);
        collider.isTrigger = false;
        collider.size = new Vector2(1.5f, 1.5f);
        Rigidbody2D body =
            GetOrAdd<Rigidbody2D>(objectTransform.gameObject);
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Visual(objectTransform, "Box", new Vector2(1.5f, 1.5f),
            new Color(0.85f, 0.47f, 0.31f), 5);
        Label(objectTransform, "NameLabel",
            component.displayName + "\n" + component.formula,
            position + new Vector2(0f, 1.5f), 1.05f,
            new Vector2(5f, 1.6f));
        GetOrAdd<PushableObject>(objectTransform.gameObject);
        ReactionPushToken token =
            GetOrAdd<ReactionPushToken>(objectTransform.gameObject);
        token.Configure(component.componentId, bounds);
        return token;
    }

    private static void ActionStation(
        Transform parent, ReactionPuzzleController controller,
        ReactionStationAction action, Vector2 position,
        string playerThought = null)
    {
        Transform station = Child(parent,
            action == ReactionStationAction.RunModel
                ? "RunReactionModel" : "ResetModel");
        station.position = position;
        BoxCollider2D collider =
            GetOrAdd<BoxCollider2D>(station.gameObject);
        collider.isTrigger = false;
        collider.size = new Vector2(1.5f, 1.5f);
        Visual(station, "Box", new Vector2(1.5f, 1.5f),
            action == ReactionStationAction.RunModel
                ? new Color(0.45f, 0.49f, 0.52f)
                : new Color(0.65f, 0.63f, 0.3f), 5);
        Label(station, "ActionLabel",
            action == ReactionStationAction.RunModel
                ? "RUN MODEL" : "RESET",
            position + new Vector2(0f, -1.3f), 1.2f,
            new Vector2(4f, 1.5f));
        GetOrAdd<ReactionPuzzleActionStation>(station.gameObject)
            .Configure(controller, action, playerThought);
    }

    private static void BuildMentor(Transform chamber, Vector2 position)
    {
        Transform mentor = Child(chamber,
            "Mentor_Esterification_Final");
        mentor.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(mentor.gameObject);
        solid.isTrigger = false;
        solid.size = Vector2.one;
        Visual(mentor, "Body_Box", Vector2.one,
            new Color(0.93f, 0.62f, 0.22f), 7);
        Label(mentor, "NPC_Label", "Mentor\nFinal challenge",
            position + new Vector2(0f, -1.5f), 1.35f,
            new Vector2(5f, 2f));
        Transform interaction = Child(mentor, "Interaction_Zone");
        interaction.position = position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(
            interaction.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.3f, 2.3f);
        Transform indicator = Child(mentor, "Interaction_Indicator");
        indicator.position = position + new Vector2(0f, 1.3f);
        Visual(indicator, "Box", new Vector2(0.5f, 0.5f),
            new Color(0.2f, 0.8f, 1f), 8);
        Label(indicator, "Letter", "E",
            indicator.position, 1.5f, new Vector2(0.6f, 0.6f));
        indicator.gameObject.SetActive(false);
        GetOrAdd<NpcInkInteractable>(mentor.gameObject).Configure(
            "Mentor", "mentor_esterification_final",
            indicator.gameObject, true, "room3_level3",
            "mentor_esterification_final_once");
    }

    private static void CreateGate(
        Transform root, string name, Vector2 position, string requiredLevel)
    {
        Transform gate = Child(root, name);
        gate.position = position;
        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(gate.gameObject);
        collider.isTrigger = false;
        collider.size = GateSize;
        SpriteRenderer renderer = Visual(gate, "DoorVisual",
            GateSize,
            new Color(0.67f, 0.3f, 0.2f), 4);
        LevelGate component = GetOrAdd<LevelGate>(gate.gameObject);
        SetString(component, "requiredLevelId", requiredLevel);
        SetObject(component, "doorSprite", renderer);
        SetObject(component, "doorCollider", collider);
        SetBool(component, "hideWhenUnlocked", true);
    }

    private static void BuildRoutes(Transform root)
    {
        Transform routes = Child(root, "Stage3_FellowLabmate_Routes");
        Route(routes, "room3_level0", 2f, -5.5f,
            EntranceWidth - 1.5f);
        // Start the south lanes beyond each chamber's furniture group.
        float[] laneStartOffsets = { 8.5f, 14.5f, 18f };
        for (int level = 1; level <= 3; level++)
        {
            float chamberLeft = level == 1 ? EntranceWidth :
                EntranceWidth + FirstChamberWidth +
                (level - 2) * ChamberWidth;
            Route(routes, $"room3_level{level}",
                chamberLeft + laneStartOffsets[level - 1],
                -18f,
                chamberLeft + 32f);
        }
    }

    private static void Route(
        Transform root, string levelId,
        float left, float y, float right, float height = 4f)
    {
        Transform route = Child(root, "Route_" + levelId);
        Transform entry = Child(route, "CompanionEntry");
        entry.position = new Vector3(left, y, 0f);
        Transform boundsObject = Child(route, "RoamingBounds");
        boundsObject.position = new Vector3((left + right) / 2f, y, 0f);
        BoxCollider2D bounds =
            GetOrAdd<BoxCollider2D>(boundsObject.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(right - left + 2f, height);
        Transform first = Child(route, "Waypoint_1");
        Transform second = Child(route, "Waypoint_2");
        first.position = new Vector3(left + 0.5f, y, 0f);
        second.position = new Vector3(right - 0.5f, y, 0f);
        FellowLabmateRoute2D component =
            GetOrAdd<FellowLabmateRoute2D>(route.gameObject);
        component.Configure("room3", levelId, entry, bounds,
            new[] { first, second });
    }

    private static void BuildNavigation(Transform root)
    {
        Transform areaObject = Child(root,
            "Stage3_FellowLabmate_NavigationArea");
        areaObject.position = new Vector3(TotalWidth / 2f, FloorCenterY, 0f);
        BoxCollider2D bounds =
            GetOrAdd<BoxCollider2D>(areaObject.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(TotalWidth - 2f,
            FloorDepth - 2f);
        GetOrAdd<FellowLabmateNavigationArea2D>(
            areaObject.gameObject).Configure(
                bounds, 0.5f, (1 << 0) | (1 << 3));
    }

    private static void Validate(Scene room)
    {
        int managers = 0;
        int starters = 0;
        int routes = 0;
        int puzzles = 0;
        int tables = 0;
        int directors = 0;
        int hintBoards = 0;
        foreach (GameObject root in room.GetRootGameObjects())
        {
            foreach (LevelManager manager in
                root.GetComponentsInChildren<LevelManager>(true))
            {
                managers++;
                SerializedObject serialized = new SerializedObject(manager);
                if (serialized.FindProperty("initializeOnStart").boolValue)
                {
                    starters++;
                }
            }

            foreach (FellowLabmateRoute2D route in
                root.GetComponentsInChildren<FellowLabmateRoute2D>(true))
            {
                if (!route.Validate(out string error))
                {
                    throw new InvalidOperationException(error);
                }

                routes++;
            }

            puzzles += root.GetComponentsInChildren<
                ReactionPuzzleController>(true).Length;
            tables += root.GetComponentsInChildren<EsterCheckTable>(true).Length;
            directors += root.GetComponentsInChildren<
                Room3ChemistBDirector>(true).Length;
            foreach (Transform item in root.GetComponentsInChildren<Transform>(true))
                if (item.name == "ScentHintBoard") hintBoards++;
        }

        if (managers != 4 || starters != 1 || routes != 4 ||
            puzzles != 3 || tables != 3 || directors != 1 ||
            hintBoards != 3)
        {
            throw new InvalidOperationException(
                $"Room 3 structure invalid: {managers} managers, " +
                $"{starters} starters, {routes} routes, " +
                $"{puzzles} puzzles, {tables} tables, " +
                $"{directors} Chemist B directors, {hintBoards} hint boards.");
        }
    }

    private static SpriteRenderer Box(
        Transform parent, string name, Vector2 position,
        Vector2 size, Color color, int sortingOrder, bool solid)
    {
        Transform item = Child(parent, name);
        item.position = position;
        if (solid)
        {
            BoxCollider2D collider = GetOrAdd<BoxCollider2D>(
                item.gameObject);
            collider.isTrigger = false;
            collider.size = size;
        }

        return Visual(item, "Visual", size, color, sortingOrder);
    }

    private static void SolidBody(Transform parent, Vector2 size)
    {
        Transform body = Child(parent, "SolidBody");
        body.localPosition = Vector3.zero;
        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(body.gameObject);
        collider.isTrigger = false;
        collider.size = size;
    }

    private static SpriteRenderer Visual(
        Transform parent, string name, Vector2 size,
        Color color, int sortingOrder)
    {
        Transform visual = Child(parent, name);
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = new Vector3(
            size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(
            visual.gameObject);
        renderer.sprite = square;
        renderer.sharedMaterial = squareMaterial;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.color = color;
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }

    private static TextMeshPro Label(
        Transform parent, string name, string text,
        Vector2 position, float fontSize, Vector2 size)
    {
        Transform item = Child(parent, name, true);
        item.position = position;
        item.localRotation = Quaternion.identity;
        item.localScale = Vector3.one;
        TextMeshPro label = GetOrAdd<TextMeshPro>(item.gameObject);
        label.text = text;
        label.fontSize = fontSize * WorldLabelSizeScale;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.1f, 0.16f, 0.2f);
        label.rectTransform.sizeDelta = size;
        if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        MeshRenderer mesh = label.GetComponent<MeshRenderer>();
        if (mesh != null)
        {
            mesh.sortingOrder = 9;
        }

        return label;
    }

    private static Scene Open(string path, List<Scene> opened)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded)
        {
            return scene;
        }

        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        opened.Add(scene);
        return scene;
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform child in
                root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child.gameObject;
                }
            }
        }

        return null;
    }

    private static Transform Child(
        Transform parent, string name, bool rectangle = false)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            return existing;
        }

        var child = rectangle
            ? new GameObject(name, typeof(RectTransform))
            : new GameObject(name);
        child.transform.SetParent(parent, false);
        return child.transform;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void SetString(
        UnityEngine.Object target, string field, string value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(
        UnityEngine.Object target, string field, bool value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObject(
        UnityEngine.Object target, string field,
        UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
