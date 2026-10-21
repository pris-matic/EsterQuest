using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Reproducible placeholder construction. It preserves the existing Room 4
// PlayerSpawn and rebuilds only the room contents owned by this setup.
public static class ReactionSetupWingSceneSetup
{
    private const string WingPath =
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";
    private const string LandingPath =
        "Assets/EsterQuest/Scenes/Rooms/PurificationLab.unity";
    private const string HubPath =
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const float West = -10f;
    private const float Divider = 18f;
    private const float East = 46f;
    private const float North = 12f;
    private const float South = -15f;
    private const float FloorCenterY = (North + South) / 2f;
    private const float FloorDepth = North - South;
    private static Sprite square;
    private static Material material;

    [MenuItem("Tools/EsterQuest/Room 4/Apply Reaction Setup Wing")]
    public static void ApplyFromCommandLine()
    {
        ReactionSetupAssetSetup.ApplyFromCommandLine();
        Scene previous = SceneManager.GetActiveScene();
        var opened = new List<Scene>();
        try
        {
            Scene wing = Open(WingPath, opened);
            Scene hub = Open(HubPath, opened);
            if (wing.isDirty)
                throw new InvalidOperationException(
                    "Save Room 4 before rebuilding it.");

            GameObject squareSource = Find(hub, "SampleCrate_Alcohol");
            SpriteRenderer reference = squareSource != null
                ? squareSource.GetComponent<SpriteRenderer>() : null;
            if (reference == null || reference.sprite == null)
                throw new InvalidOperationException(
                    "The hub's sharp placeholder square is unavailable.");
            square = reference.sprite;
            material = reference.sharedMaterial;

            ReactionSetupDefinition level1 = Load("Room4Level1");
            ReactionSetupDefinition level2 = Load("Room4Level2");
            BuildWing(wing, level1, level2);
            RoomCameraZoneSceneSetup.ConfigureScene(wing);
            Physics2D.SyncTransforms();
            Validate(wing);
            EditorSceneManager.MarkSceneDirty(wing);
            EditorSceneManager.SaveScene(wing);
            Debug.Log("Room 4 setup complete: ethyl benzoate and aspirin synthesis, NPCs, " +
                "progression, and companion routes.");
        }
        finally
        {
            for (int index = opened.Count - 1; index >= 0; index--)
                if (opened[index].IsValid() && opened[index].isLoaded)
                    EditorSceneManager.CloseScene(opened[index], true);
            if (previous.IsValid() && previous.isLoaded)
                SceneManager.SetActiveScene(previous);
        }
    }

    private static ReactionSetupDefinition Load(string name)
    {
        ReactionSetupDefinition value = AssetDatabase.LoadAssetAtPath<
            ReactionSetupDefinition>(
            "Assets/EsterQuest/Data/ReactionSetup/" + name + ".asset");
        if (value == null)
            throw new InvalidOperationException("Missing Room 4 asset " + name);
        return value;
    }

    private static void BuildWing(Scene wing,
        ReactionSetupDefinition first, ReactionSetupDefinition second)
    {
        GameObject rootObject = Find(wing, "ReactionSetupWing");
        if (rootObject == null || rootObject.transform.parent != null)
            throw new InvalidOperationException("Room 4 root is missing.");
        Transform root = rootObject.transform;
        Transform entrance = root.Find("Entrance");
        Transform spawn = entrance != null ? entrance.Find("PlayerSpawn") : null;
        if (spawn == null || Vector2.Distance(spawn.position,
            new Vector2(-7f, 0f)) > 0.001f)
            throw new InvalidOperationException(
                "Room 4 original PlayerSpawn must stay at (-7, 0).");

        var remove = new List<GameObject>();
        foreach (Transform child in root)
            if (child != entrance) remove.Add(child.gameObject);
        foreach (GameObject child in remove)
            UnityEngine.Object.DestroyImmediate(child);
        remove.Clear();
        foreach (Transform child in entrance)
            if (child != spawn) remove.Add(child.gameObject);
        foreach (GameObject child in remove)
            UnityEngine.Object.DestroyImmediate(child);
        root.position = Vector3.zero;
        root.rotation = Quaternion.identity;
        root.localScale = Vector3.one;
        GetOrAdd<PuzzleSelectionManager>(root.gameObject);

        BuildWingEnvironment(root);
        ReactionSetupController firstController = BuildBay(root,
            "Room4_Level1", first, -4f, 22f, true);
        ReactionSetupController secondController = BuildBay(root,
            "Room4_Level2", second, Divider, 28f, false);

        Room4EntranceObjectiveState arrival =
            GetOrAdd<Room4EntranceObjectiveState>(entrance.gameObject);
        arrival.Configure(firstController, secondController);
        SetString(arrival, "firstStationObjective", first.objective);
        SetString(arrival, "secondStationObjective", second.objective);
        SetString(arrival, "completedWingObjective", second.completionObjective);
        LevelManager entryManager = GetOrAdd<LevelManager>(entrance.gameObject);
        ConfigureManager(entryManager, "room4", "room4_level0",
            "Explore the Reaction Setup Wing.", true, spawn, arrival);
        Entry(entrance, "ArrivalTrigger", new Vector2(-7f, 0f),
            new Vector2(3f, 5f), "room4", "room4_level0",
            "Explore the Reaction Setup Wing.", arrival);

        Gate(root, "GateToLevel2", new Vector2(Divider, 0f),
            "room4_level1");
        Gate(root, "ExitDoorToPurificationLab", new Vector2(East, 0f),
            "room4_level2");
        Transform exit = Child(root, "ExitToPurificationLab");
        exit.position = new Vector3(East + 1.2f, 0f);
        BoxCollider2D exitZone = GetOrAdd<BoxCollider2D>(exit.gameObject);
        exitZone.isTrigger = true;
        exitZone.size = new Vector2(1f, 2f);
        SceneTransitionTrigger transition =
            GetOrAdd<SceneTransitionTrigger>(exit.gameObject);
        SetString(transition, "targetSceneName", "PurificationLab");
        SetString(transition, "requiredLevelId", "room4_level2");
        Label(exit, "ExitLabel", "TO PURIFICATION LAB",
            new Vector2(East - 4f, 0f), 1.2f,
            new Vector2(6f, 1f));

        NpcInkInteractable chemist = BuildNpc(entrance, "SeniorChemistC", "Senior Chemist C",
            "senior_chemist_c_room4_arrival", "room4_level0",
            new Vector2(-5.4f, 3.2f));
        Transform entranceStand = Child(entrance, "ChemistCEntranceStand");
        entranceStand.position = new Vector2(-5.4f, 3.2f);
        Transform firstBay = root.Find("Room4_Level1");
        Transform secondBay = root.Find("Room4_Level2");
        GetOrAdd<Room4ChemistCPlacement2D>(chemist.gameObject).Configure(
            entranceStand, firstBay.Find("InspectionTable/ChemistStand"),
            secondBay.Find("InspectionTable/ChemistStand"));
        ConfigureInspectionTable(firstBay, chemist);
        ConfigureInspectionTable(secondBay, chemist);
        BuildNpc(root.Find("Room4_Level2"), "Mentor_ReactionSetup_Final",
            "Mentor", "mentor_reaction_setup_final", "room4_level2",
            new Vector2(Divider + 3f, 4.8f));
        BuildRoutes(root);
        BuildNavigation(root);
    }

    private static void BuildWingEnvironment(Transform root)
    {
        Transform environment = Child(root, "Environment");
        Box(environment, "Floor", new Vector2((West + East) / 2f, FloorCenterY),
            new Vector2(East - West, FloorDepth),
            new Color(0.95f, 0.96f, 0.94f), -20, false);
        Color wall = new Color(0.25f, 0.35f, 0.43f);
        Box(environment, "Wall_West_North", new Vector2(West, 6.5f),
            new Vector2(1f, 11f), wall, 2, true);
        Box(environment, "Wall_West_South", new Vector2(West, (South - 1f) / 2f),
            new Vector2(1f, -1f - South), wall, 2, true);
        Box(environment, "Wall_East_North", new Vector2(East, 6.5f),
            new Vector2(1f, 11f), wall, 2, true);
        Box(environment, "Wall_East_South", new Vector2(East, (South - 1f) / 2f),
            new Vector2(1f, -1f - South), wall, 2, true);
        Box(environment, "Wall_North", new Vector2((West + East) / 2f, North),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(environment, "Wall_South", new Vector2((West + East) / 2f, South),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(environment, "Divider_North", new Vector2(Divider, 6.5f),
            new Vector2(1f, 11f), wall, 2, true);
        Box(environment, "Divider_South", new Vector2(Divider, (South - 1f) / 2f),
            new Vector2(1f, -1f - South), wall, 2, true);
    }

    private static ReactionSetupController BuildBay(Transform root,
        string name, ReactionSetupDefinition definition,
        float left, float width, bool guided)
    {
        Transform bay = Child(root, name);
        float center = left + width / 2f;
        Transform model = Child(bay, "ReactionSetupModel");
        ReactionSetupController controller =
            GetOrAdd<ReactionSetupController>(model.gameObject);
        controller.Configure(definition);

        LevelManager manager = GetOrAdd<LevelManager>(bay.gameObject);
        ConfigureManager(manager, "room4", definition.levelId,
            definition.objective, false, null, controller);
        Entry(bay, "EntryTrigger_" + definition.levelId,
            new Vector2(left + 1.3f, 0f), new Vector2(1f, 18f),
            "room4", definition.levelId, definition.objective, controller);
        if (guided)
            Entry(bay, "ReturnTrigger_" + definition.levelId,
                new Vector2(left + width - 1.3f, 0f),
                new Vector2(1f, 18f), "room4", definition.levelId,
                definition.objective, controller);

        WallHint(bay, center + 6f, guided,
            guided ? "hint_room4_level1_wall" : "hint_room4_level2_wall");
        BuildRig(bay, controller, center, guided);
        if (!guided) BuildPushApparatus(bay, controller, center);
        BuildReagents(bay, controller, center, guided);
        BuildOutputShelf(bay, controller, center, !guided);
        BuildInspectionTable(bay, center, guided);
        return controller;
    }

    private static void BuildRig(Transform bay,
        ReactionSetupController controller, float center, bool guided)
    {
        Transform rig = Child(bay, "ReactionRig");
        Vector2 dock = new Vector2(center + 1f, 2f);
        Vector2 parked = new Vector2(center - 3f, 2f);
        Vector2 supportPosition = new Vector2(dock.x, 4.7f);
        Box(rig, "ApparatusSupport", supportPosition, new Vector2(2.8f, 1.85f),
            new Color(0.42f, 0.49f, 0.53f), 3, true);
        Transform support = rig.Find("ApparatusSupport");
        // A solid support would stop the loose bath before it reaches this footprint.
        support.GetComponent<BoxCollider2D>().isTrigger = true;
        Transform installedBath = Child(support, "InstalledBath");
        installedBath.position = supportPosition;
        Visual(installedBath, "OuterRim", new Vector2(2.5f, 1.5f),
            new Color(0.28f, 0.43f, 0.55f), 4);
        Visual(installedBath, "BathWater", new Vector2(2.1f, 1.1f),
            new Color(0.58f, 0.8f, 0.91f), 5);
        Transform emptyBath = Child(support, "EmptyBathOutline");
        emptyBath.position = supportPosition;
        Visual(emptyBath, "Outline", new Vector2(2.4f, 1.4f),
            new Color(0.68f, 0.74f, 0.76f), 4);
        Transform installedVessel = Child(support, "InstalledVessel");
        installedVessel.position = supportPosition;
        Visual(installedVessel, "GlassBody", new Vector2(1.08f, 0.95f),
            new Color(0.91f, 0.9f, 0.73f), 6);
        Visual(installedVessel, "GlassLip", new Vector2(1.32f, 0.15f),
            new Color(0.27f, 0.51f, 0.62f), 7)
            .transform.localPosition = new Vector3(0, 0.5f);
        Transform emptyVessel = Child(support, "EmptyVesselOutline");
        emptyVessel.position = supportPosition;
        Visual(emptyVessel, "Outline", new Vector2(1.1f, 0.9f),
            new Color(0.79f, 0.84f, 0.85f), 6);

        Transform bathSocket = Child(rig, "BathSocket");
        bathSocket.position = supportPosition + Vector2.left * 2.65f;
        BoxCollider2D bathArea = GetOrAdd<BoxCollider2D>(bathSocket.gameObject);
        bathArea.isTrigger = true; bathArea.size = new Vector2(1.15f, 1.15f);
        Visual(bathSocket, "SocketMarker", new Vector2(0.7f, 0.7f),
            new Color(0.39f, 0.7f, 0.83f), 4);
        GetOrAdd<ReactionSetupBath2D>(bathSocket.gameObject)
            .Configure(controller, installedBath.gameObject, emptyBath.gameObject);
        Label(rig, "BathSocketLabel", "BATH", bathSocket.position + Vector3.up * 1.12f,
            0.76f, new Vector2(2.4f, 0.6f), 1f);

        Transform vesselSocket = Child(rig, "SupportedVessel");
        vesselSocket.position = supportPosition + Vector2.right * 2.65f;
        BoxCollider2D vesselArea = GetOrAdd<BoxCollider2D>(vesselSocket.gameObject);
        vesselArea.isTrigger = true; vesselArea.size = new Vector2(1.15f, 1.15f);
        Visual(vesselSocket, "SocketMarker", new Vector2(0.7f, 0.7f),
            new Color(0.78f, 0.73f, 0.53f), 4);
        GetOrAdd<ReactionSetupVessel2D>(vesselSocket.gameObject)
            .Configure(controller, installedVessel.gameObject, emptyVessel.gameObject);
        Label(rig, "VesselSocketLabel", "VESSEL", vesselSocket.position + Vector3.up * 1.12f,
            0.76f, new Vector2(2.4f, 0.6f), 1f);
        var bounds = GetOrAdd<BoxCollider2D>(Child(rig, "HeaterRail").gameObject);
        bounds.transform.position = new Vector2(center - 1f, 2f);
        bounds.isTrigger = true; bounds.size = new Vector2(5.8f, 1.4f);
        Visual(bounds.transform, "RailTrack", new Vector2(5.8f, 0.12f), Color.gray, 1);
        Box(rig, "ParkedStop", parked, new Vector2(1.8f, 1.4f), new Color(0.7f, 0.7f, 0.7f, 0.3f), 2, false);
        Box(rig, "UnderVesselStop", dock, new Vector2(1.8f, 1.4f), new Color(0.35f, 0.7f, 0.45f, 0.3f), 2, false);
        Label(rig, "ParkedLabel", "PARKED", parked + Vector2.down * 1.3f, 0.85f, new Vector2(3f, 0.7f));
        Label(rig, "DockLabel", "UNDER BATH", dock + Vector2.down * 1.3f, 0.85f, new Vector2(4f, 0.7f));
        Box(rig, "HeaterCarriage", parked, new Vector2(1.8f, 1.2f), new Color(0.82f, 0.5f, 0.25f), 5, true);
        Transform heaterShape = rig.Find("HeaterCarriage");
        Visual(heaterShape, "BurnerTop", new Vector2(1.25f, 0.18f),
            new Color(0.28f, 0.32f, 0.37f), 6).transform.localPosition = new Vector3(0, 0.52f);
        var carriage = GetOrAdd<ReactionSetupHeaterCarriage2D>(rig.Find("HeaterCarriage").gameObject);
        carriage.Configure(controller, bounds, parked, dock);
        var presenter = GetOrAdd<ReactionSetupResultPresenter>(Child(rig, "SetupDisplay").gameObject);
        float displayCenter = center - (guided ? 3f : 1f);
        const float displayWidth = 12f;
        var status = Label(presenter.transform, "Status", "SETUP INCOMPLETE",
            new Vector2(displayCenter, 10.35f), 0.7f,
            new Vector2(displayWidth, 1.5f), 1f);
        Box(rig, "ResultPanel", new Vector2(displayCenter, 8f),
            new Vector2(displayWidth, 3.2f),
            new Color(0.84f, 0.9f, 0.92f), 3, false);
        Transform analyzer = Child(presenter.transform, "AnalyzerArtSlots");
        analyzer.position = new Vector2(displayCenter, 8f);
        SpriteRenderer housing = Visual(analyzer, "Housing", new Vector2(displayWidth, 3.2f),
            new Color(0.32f, 0.39f, 0.44f), 3);
        SpriteRenderer idle = Visual(analyzer, "IdleDisplay", new Vector2(11.4f, 2.65f),
            new Color(0.75f, 0.85f, 0.88f), 4);
        SpriteRenderer heating = Visual(analyzer, "HeatingDisplay",
            new Vector2(11.4f, 2.65f), new Color(0.88f, 0.67f, 0.39f), 4);
        SpriteRenderer correct = Visual(analyzer, "CorrectDisplay",
            new Vector2(11.4f, 2.65f), new Color(0.61f, 0.82f, 0.65f), 4);
        SpriteRenderer wrong = Visual(analyzer, "WrongDisplay",
            new Vector2(11.4f, 2.65f), new Color(0.89f, 0.64f, 0.61f), 4);
        SpriteRenderer structure = Visual(analyzer, "ResultStructure",
            new Vector2(2.8f, 1.8f), new Color(0.96f, 0.96f, 0.9f), 5);
        structure.transform.localPosition = new Vector3(4.3f, 0f);
        var result = Label(presenter.transform, "Result", "CHECK TARGET + SETUP",
            new Vector2(displayCenter - 1.7f, 8f), 0.95f,
            new Vector2(7.4f, 2.7f), 1f);
        // Detailed conditions are available by E; permanent world text stays short.
        presenter.Configure(status, result);
        presenter.ConfigureVisualSlots(housing, idle, heating, correct, wrong,
            structure);
        BoxCollider2D analyzerReach = GetOrAdd<BoxCollider2D>(
            presenter.gameObject);
        analyzerReach.isTrigger = true;
        analyzerReach.offset = new Vector2(displayCenter, 8f);
        analyzerReach.size = new Vector2(displayWidth, 3.2f);
        GetOrAdd<ReactionSetupResultInspect2D>(presenter.gameObject)
            .Configure(controller);
        SpriteRenderer glow = Box(rig, "HeaterGlow", dock, new Vector2(1.5f, 0.8f), new Color(1f, 0.5f, 0.1f, 0.6f), 6, false);
        SpriteRenderer bubblesLeft = Box(rig, "BathBubblesLeft", new Vector2(dock.x - 0.92f, 4.7f),
            new Vector2(0.22f, 0.22f), Color.white, 7, false);
        SpriteRenderer bubblesRight = Box(rig, "BathBubblesRight", new Vector2(dock.x + 0.92f, 4.55f),
            new Vector2(0.18f, 0.18f), Color.white, 7, false);
        presenter.ConfigureEffects(glow, bubblesLeft, bubblesRight); presenter.ConfigureOwner(controller);
        Control(rig, controller, "Run", ReactionSetupControlAction.Run, new Vector2(center - 2f, -8f), "RUN");
        Control(rig, controller, "Reset", ReactionSetupControlAction.Reset, new Vector2(center + 5f, -8f), "RESET");
        BuildTargetBlueprint(rig, center, guided);
    }

    private static void BuildReagents(Transform bay,
        ReactionSetupController controller, float center, bool guided)
    {
        Transform shelf = Child(bay, "ReagentShelf");
        if (guided) {
            Reagent(shelf, "Ethanol", "ethanol", "Ethanol", "C2H5OH",
                new Vector2(center - 5.5f, -2.2f), ReactionSetupReagentKind.SecondReactant, 5f,
                "CH3-CH2-OH; two carbons", "");
            Reagent(shelf, "Methanol", "methanol", "Methanol", "CH3OH",
                new Vector2(center - 5.5f, -5.4f), ReactionSetupReagentKind.SecondReactant, 5f,
                "CH3-OH; one carbon", "");
            Reagent(shelf, "SulfuricAcid", "sulfuric_acid", "Sulfuric acid", "H2SO4",
                new Vector2(center - 1f, -4f), ReactionSetupReagentKind.Catalyst, 6f,
                "Acid catalyst; not consumed by the modeled reaction", "");
        } else {
            Reagent(shelf, "SalicylicAcid", "salicylic_acid", "Salicylic acid", "C7H6O3",
                new Vector2(center - 7f, -2f), ReactionSetupReagentKind.StartingMaterial, 5f,
                "C6H4(OH)-COOH; ring OH beside COOH", "");
            Reagent(shelf, "BenzoicAcid", "benzoic_acid", "Benzoic acid", "C7H6O2",
                new Vector2(center - 7f, -5f), ReactionSetupReagentKind.StartingMaterial, 5f,
                "C6H5-COOH; ring has no OH", "");
            Reagent(shelf, "EthanoicAnhydride", "ethanoic_anhydride", "Ethanoic anhydride", "C4H6O3",
                new Vector2(center - 1.5f, -2f), ReactionSetupReagentKind.SecondReactant, 5.2f,
                "CH3-C(=O)-O-C(=O)-CH3", "");
            Reagent(shelf, "EthanoicAcid", "ethanoic_acid", "Ethanoic acid", "C2H4O2",
                new Vector2(center - 1.5f, -5f), ReactionSetupReagentKind.SecondReactant, 5.2f,
                "CH3-C(=O)-OH", "");
            Reagent(shelf, "PhosphoricAcid", "phosphoric_acid", "Phosphoric acid", "H3PO4",
                new Vector2(center - 4f, -8f), ReactionSetupReagentKind.Catalyst, 6f,
                "O=P(OH)3; acid catalyst", "");
        }
        ReagentPort(shelf, controller, "StartingMaterialPort", ReactionSetupReagentKind.StartingMaterial,
            "benzoic_acid", new Vector2(center - (guided ? 7f : 5.5f), 4.7f), false, 6f,
            guided ? "C6H5-COOH; ring with COOH" : "Compare the ring groups with the aspirin target.",
            guided ? "C6H5-COOH" : "");
        ReagentPort(shelf, controller, "SecondReactantPort", ReactionSetupReagentKind.SecondReactant,
            guided ? "methanol" : "", new Vector2(center + 7f, 4.7f), false, 6f,
            guided ? "CH3-OH; one carbon" : "Compare the donor structure with the aspirin target.",
            guided ? "CH3-OH" : "");
        ReagentPort(shelf, controller, "CatalystPort", ReactionSetupReagentKind.Catalyst,
            "", new Vector2(center + 6f, -2f), false, 6f);
    }

    private static void BuildPushApparatus(Transform bay,
        ReactionSetupController controller, float center)
    {
        Transform loose = Child(bay, "LooseApparatus");
        Transform boundsObject = Child(loose, "MovementBounds");
        boundsObject.position = new Vector2(center, FloorCenterY);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(boundsObject.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(25f, 24f);
        Transform support = bay.Find("ReactionRig/ApparatusSupport");
        if (support == null) throw new InvalidOperationException("Room 4-2 apparatus support is missing.");

        PushApparatus(loose, controller, "LooseWarmBath", ReactionSetupApparatusKind.Bath,
            new Vector2(center + 1f, -8f), new Vector2(1.8f, 1.5f),
            new Color(0.25f, 0.43f, 0.55f), "BATH", support, bounds);
        PushApparatus(loose, controller, "LooseReactionVessel", ReactionSetupApparatusKind.Vessel,
            new Vector2(center + 10f, -2f), new Vector2(1.4f, 1.3f),
            new Color(0.91f, 0.9f, 0.73f), "VESSEL", support, bounds);
        PushApparatus(loose, controller, "LooseIceBath", ReactionSetupApparatusKind.IceBath,
            new Vector2(center + 9f, -5f), new Vector2(1.8f, 1.5f),
            new Color(0.69f, 0.85f, 0.94f), "ICE BATH", support, bounds);
    }

    private static void PushApparatus(Transform parent, ReactionSetupController controller,
        string name, ReactionSetupApparatusKind kind, Vector2 position, Vector2 size,
        Color color, string label, Transform support, Collider2D bounds)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false; solid.size = size;
        Transform art = Child(item, kind == ReactionSetupApparatusKind.Vessel
            ? "VesselArt" : "BathArt");
        art.position = position;
        Visual(art, kind == ReactionSetupApparatusKind.Vessel
            ? "GlassBody" : "OuterRim", size, color, 5);
        Color inset = kind == ReactionSetupApparatusKind.Vessel
            ? new Color(0.76f, 0.9f, 0.94f)
            : kind == ReactionSetupApparatusKind.IceBath
                ? new Color(0.9f, 0.97f, 1f)
                : new Color(0.59f, 0.81f, 0.92f);
        Visual(art, kind == ReactionSetupApparatusKind.Vessel
            ? "GlassLip" : "Water",
            kind == ReactionSetupApparatusKind.Vessel
                ? new Vector2(size.x * 0.85f, 0.18f) : size * 0.68f,
            inset, 6).transform.localPosition = kind == ReactionSetupApparatusKind.Vessel
                ? new Vector3(0f, 0.52f) : Vector3.zero;
        Label(art, kind == ReactionSetupApparatusKind.Vessel
            ? "VesselLabel" : "BathLabel", label,
            position + (kind != ReactionSetupApparatusKind.IceBath
                ? Vector2.up : Vector2.down) * 1.12f,
            0.8f, new Vector2(3f, 0.6f), 1f);
        GetOrAdd<ReactionSetupPushApparatus2D>(item.gameObject).Configure(
            controller, kind, support, bounds, 0.65f);
    }

    private static void BuildTargetBlueprint(Transform rig, float center, bool guided)
    {
        Transform blueprint = Child(rig, "TargetBlueprint");
        blueprint.position = new Vector2(center, -11.5f);
        Visual(blueprint, "Panel", new Vector2(16f, 4.5f),
            new Color(0.86f, 0.9f, 0.9f), 2);
        Label(blueprint, "Prompt", guided ? "ETHYL BENZOATE TARGET — INSPECT" : "ASPIRIN TARGET — INSPECT",
            new Vector2(center, -9.95f), 0.7f, new Vector2(14f, 0.5f), 1f);
        Label(blueprint, "TargetStructure",
            guided ? "C6H5-C(=O)-O-CH2CH3" :
                "START: C6H4(OH)-COOH\nTARGET: C6H4(OC(=O)CH3)-COOH",
            new Vector2(center, -11.1f), 0.62f, new Vector2(14f, 1.3f), 1f);
        BoxCollider2D inspect = GetOrAdd<BoxCollider2D>(blueprint.gameObject);
        inspect.isTrigger = true;
        inspect.size = new Vector2(2f, 1f);
        InteractableObject card = GetOrAdd<InteractableObject>(blueprint.gameObject);
        SetString(card, "promptText", "Press E to inspect target structure");
        SetString(card, "interactionMessage", guided
            ? "Target: ethyl benzoate, C6H5-C(=O)-O-CH2-CH3. The alcohol-derived part attached to oxygen has two carbons. Compare this with the currently placed alcohol and shelf candidates; Run checks your proposal."
            : "Aspirin target: salicylic-acid ring oxygen becomes ring-O-C(=O)-CH3. The ring oxygen stays attached and the carboxylic acid group, COOH, remains. Compare the candidate starting structures and acetyl donors before Run.");
    }

    private static void BuildOutputShelf(Transform bay,
        ReactionSetupController controller, float center, bool aspirinBay)
    {
        Transform shelf = Child(bay, "OutputShelf");
        float x = center + (aspirinBay ? 9f : 7f);
        shelf.position = new Vector2(x, 8f);
        Box(shelf, "Shelf", new Vector2(x, 8f), new Vector2(6.6f, 0.4f),
            new Color(0.4f, 0.5f, 0.56f), 3, false);
        Label(shelf, "ShelfLabel", "RUN OUTPUT — INSPECT",
            new Vector2(x, 6.7f), 0.8f, new Vector2(7f, 0.7f));
        Room4OutcomeSample2D product = OutcomeJar(shelf, "ProductJar",
            new Vector2(x - 1.7f, 8.95f), new Color(0.42f, 0.75f, 0.66f));
        Room4OutcomeSample2D coproduct = OutcomeJar(shelf, "CoproductJar",
            new Vector2(x + 1.7f, 8.95f), new Color(0.58f, 0.76f, 0.9f));
        GetOrAdd<Room4OutcomeShelf2D>(shelf.gameObject)
            .Configure(controller, product, coproduct);
        if (!aspirinBay) return;
        Transform vial = Child(shelf, "CrudeAspirinVial");
        vial.position = new Vector2(x, 8.95f);
        BoxCollider2D collider = GetOrAdd<BoxCollider2D>(vial.gameObject);
        collider.size = new Vector2(0.85f, 1.1f);
        SpriteRenderer visual = Visual(vial, "VialVisual", collider.size,
            new Color(0.86f, 0.73f, 0.32f), 7);
        Visual(vial, "VialCap", new Vector2(0.55f, 0.18f),
            new Color(0.3f, 0.34f, 0.38f), 8).transform.localPosition = new Vector3(0, 0.62f);
        GetOrAdd<Room4CrudeSample2D>(vial.gameObject).Configure(visual, collider);
    }

    private static Room4OutcomeSample2D OutcomeJar(Transform shelf,
        string name, Vector2 position, Color color)
    {
        Transform jar = Child(shelf, name);
        jar.position = position;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(jar.gameObject);
        reach.size = new Vector2(1.5f, 1.5f);
        reach.isTrigger = true;
        Visual(jar, "JarArtSlot", new Vector2(1.5f, 1.5f), color, 7);
        Visual(jar, "StructureLabelArtSlot", new Vector2(1.05f, 0.56f),
            Color.white, 8).transform.localPosition = Vector3.down * 0.1f;
        Visual(jar, "CapArtSlot", new Vector2(0.9f, 0.16f),
            new Color(0.3f, 0.34f, 0.38f), 9)
            .transform.localPosition = Vector3.up * 0.78f;
        return GetOrAdd<Room4OutcomeSample2D>(jar.gameObject);
    }

    private static void BuildInspectionTable(Transform bay, float center,
        bool guided)
    {
        // The output shelf belongs beside the analyzer. C checks jars at a
        // separate table so players carry and discuss each result.
        // Keep the guided table west of the reagent work area and both tables
        // above the companion's lower patrol lane. C has room on the left.
        float x = guided ? -2f : 23f;
        float y = guided ? -7.5f : -8f;
        Transform table = Child(bay, "InspectionTable");
        table.position = new Vector2(x, y);
        BoxCollider2D body = GetOrAdd<BoxCollider2D>(table.gameObject);
        body.isTrigger = false;
        body.size = new Vector2(1.1f, 2.5f);
        Visual(table, "TableArtSlot", new Vector2(1.1f, 2.5f),
            new Color(0.62f, 0.49f, 0.35f), 4);
        Label(table, "TableLabel", "CHECK SAMPLE",
            new Vector2(x, y + 2f), 0.75f, new Vector2(3.2f, 0.65f));
        Transform stand = Child(table, "ChemistStand");
        stand.position = new Vector2(x - 2.2f, y);
        GetOrAdd<Room4InspectionTable2D>(table.gameObject);
    }

    private static void ConfigureInspectionTable(Transform bay,
        NpcInkInteractable chemist)
    {
        Room4OutcomeShelf2D shelf = bay.Find("OutputShelf")
            .GetComponent<Room4OutcomeShelf2D>();
        Room4InspectionTable2D table = bay.Find("InspectionTable")
            .GetComponent<Room4InspectionTable2D>();
        table.Configure(shelf, chemist);
    }

    private static void Reagent(Transform parent, string name,
        string id, string label, string formula, Vector2 position,
        ReactionSetupReagentKind kind, float labelWidth = 4.2f,
        string structureDescription = null, string structureFormula = null)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.15f, 1.15f);
        Color glass = kind == ReactionSetupReagentKind.Catalyst
            ? new Color(0.65f, 0.48f, 0.76f)
            : kind == ReactionSetupReagentKind.StartingMaterial
                ? new Color(0.35f, 0.62f, 0.85f)
                : id == "methanol" || id == "ethanoic_acid"
                    ? new Color(0.91f, 0.62f, 0.35f)
                    : new Color(0.38f, 0.72f, 0.59f);
        Visual(item, "BottleBox", new Vector2(0.85f, 0.85f), glass, 5)
            .transform.localPosition = new Vector3(0, -0.13f);
        Visual(item, "BottleNeck", new Vector2(0.36f, 0.32f), glass, 5)
            .transform.localPosition = new Vector3(0, 0.46f);
        Visual(item, "BottleCap", new Vector2(0.48f, 0.16f),
            new Color(0.25f, 0.31f, 0.35f), 6).transform.localPosition = new Vector3(0, 0.63f);
        Label(item, "ReagentLabel", label,
            position + Vector2.up * 1.25f, 0.95f,
            new Vector2(labelWidth, 1.1f), 1.25f);
        if (!string.IsNullOrWhiteSpace(structureFormula))
            Label(item, "StructureLabel", structureFormula,
                position + Vector2.right *
                    (kind == ReactionSetupReagentKind.StartingMaterial ? -3.8f : 3.8f),
                1.05f, new Vector2(4.5f, 1.2f), 1f);
        GetOrAdd<ReactionSetupReagent>(item.gameObject)
            .Configure(id, label, kind, formula, structureDescription);
    }

    private static void ReagentPort(Transform parent,
        ReactionSetupController controller, string name,
        ReactionSetupReagentKind kind, string initial, Vector2 position,
        bool labelAbove = false, float labelWidth = 4.5f,
        string structureDescription = null, string structureFormula = null)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.45f, 1f);
        Visual(item, "PortBox", solid.size,
            kind == ReactionSetupReagentKind.StartingMaterial
                ? new Color(0.35f, 0.62f, 0.85f)
                : kind == ReactionSetupReagentKind.SecondReactant
                    ? new Color(0.38f, 0.72f, 0.59f)
                    : kind == ReactionSetupReagentKind.Catalyst
                        ? new Color(0.65f, 0.48f, 0.76f)
                        : new Color(0.87f, 0.64f, 0.31f), 5);
        TextMeshPro nameLabel = Label(item, "PortLabel", "",
            position + (labelAbove ? Vector2.up : Vector2.down) * 1f,
            0.9f, new Vector2(labelWidth, 0.8f), 1.25f);
        GetOrAdd<ReactionSetupReagentPort>(item.gameObject)
            .Configure(controller, kind, initial, nameLabel, structureDescription);
        if (!string.IsNullOrWhiteSpace(structureFormula))
            Label(item, "StructureLabel", structureFormula,
                position + Vector2.down * 2.25f, 1.05f,
                new Vector2(labelWidth - 0.7f, 1.4f), 1f);
    }

    private static void Control(Transform parent,
        ReactionSetupController controller,
        string name,
        ReactionSetupControlAction action, Vector2 position,
        string label)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.3f, 1.1f);
        Visual(item, "ControlBox", solid.size,
            action == ReactionSetupControlAction.Run
                ? new Color(0.88f, 0.48f, 0.28f)
                : new Color(0.45f, 0.56f, 0.64f), 5);
        Label(item, "ControlLabel", label,
            position + Vector2.down * 1.15f, 0.95f,
            new Vector2(2.7f, 0.9f));
        GetOrAdd<ReactionSetupControl>(item.gameObject)
            .Configure(controller, action);
    }

    private static void WallHint(Transform bay, float x,
        bool guided, string entryId)
    {
        Transform board = Child(bay, "WallHintBoard");
        board.position = new Vector3(x, North);
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(board.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(2.3f, 1.1f);
        Visual(board, "BoardBox", solid.size,
            new Color(0.24f, 0.53f, 0.66f), 5);
        Label(board, "BoardLabel", "HINT",
            new Vector2(x, North), 0.7f, new Vector2(2f, 0.7f));
        InteractableObject note = GetOrAdd<InteractableObject>(board.gameObject);
        SetString(note, "promptText", "Press E to read reaction note");
        SetString(note, "interactionMessage", guided
            ? "The target is ethyl benzoate. Compare the alcohol-derived part of the target with the bottle structures. The bath and vessel are already arranged. Add an acid catalyst, warm the setup, then compare the product with the target."
            : "Compare the target's ring groups and the group supplied by the second reactant. Put the proposed mixture in a vessel and arrange controlled warming before testing it. Cooling has a different role after the reaction.");
        SetString(note, "journalEntryId", entryId);
    }

    private static NpcInkInteractable BuildNpc(Transform parent, string name,
        string speaker, string knot, string levelId, Vector2 position)
    {
        Transform npc = Child(parent, name);
        npc.position = position;
        BoxCollider2D body = GetOrAdd<BoxCollider2D>(npc.gameObject);
        body.isTrigger = false;
        body.size = Vector2.one;
        Visual(npc, "BodyBox", Vector2.one,
            speaker == "Mentor" ? new Color(0.93f, 0.62f, 0.22f) :
                new Color(0.27f, 0.56f, 0.83f), 7);
        Label(npc, "NameLabel", speaker,
            position + Vector2.down * 1.25f, 0.9f,
            new Vector2(5f, 0.8f));
        Transform reach = Child(npc, "Interaction_Zone");
        reach.position = position;
        BoxCollider2D trigger = GetOrAdd<BoxCollider2D>(reach.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.5f, 2.5f);
        Transform indicator = Child(npc, "Interaction_Indicator");
        indicator.position = position + Vector2.up * 1.2f;
        Visual(indicator, "IndicatorBox", new Vector2(0.5f, 0.5f),
            new Color(0.2f, 0.8f, 1f), 8);
        Label(indicator, "Letter", "E", indicator.position,
            1f, new Vector2(0.7f, 0.7f));
        indicator.gameObject.SetActive(false);
        NpcInkInteractable interaction =
            GetOrAdd<NpcInkInteractable>(npc.gameObject);
        interaction.Configure(speaker, knot, indicator.gameObject,
            true, levelId, knot + "_once");
        return interaction;
    }

    private static void BuildRoutes(Transform root)
    {
        Transform routes = Child(root, "Room4_FellowLabmate_Routes");
        Route(routes, "room4_level0", -7.4f, -4.5f, -1.5f);
        Route(routes, "room4_level1", -1.5f, 15.5f, -12.1f);
        Route(routes, "room4_level2", 20.5f, 43.5f, -12.1f);
    }

    private static void Route(Transform root, string levelId,
        float left, float right, float y)
    {
        Transform item = Child(root, "Route_" + levelId);
        Transform entry = Child(item, "CompanionEntry");
        entry.position = new Vector3(left + 0.5f, y);
        Transform area = Child(item, "RoamingBounds");
        area.position = new Vector3((left + right) / 2f, y);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(area.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(right - left + 2f,
            4f);
        Transform one = Child(item, "Waypoint_1");
        Transform two = Child(item, "Waypoint_2");
        one.position = new Vector3(left + 0.4f, y);
        two.position = new Vector3(right - 0.4f, y);
        GetOrAdd<FellowLabmateRoute2D>(item.gameObject)
            .Configure("room4", levelId, entry, bounds,
                new[] { one, two });
    }

    private static void BuildNavigation(Transform root)
    {
        Transform area = Child(root, "Room4_FellowLabmate_NavigationArea");
        area.position = new Vector3((West + East) / 2f, FloorCenterY);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(area.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(East - West - 2f, FloorDepth - 2f);
        GetOrAdd<FellowLabmateNavigationArea2D>(area.gameObject)
            .Configure(bounds, 0.5f, (1 << 0) | (1 << 3));
    }

    private static void Gate(Transform root, string name,
        Vector2 position, string requiredLevel)
    {
        Transform gate = Child(root, name);
        gate.position = position;
        BoxCollider2D collision = GetOrAdd<BoxCollider2D>(gate.gameObject);
        collision.isTrigger = false;
        collision.size = new Vector2(1f, 2f);
        SpriteRenderer visual = Visual(gate, "DoorVisual",
            collision.size, new Color(0.67f, 0.3f, 0.2f), 4);
        LevelGate levelGate = GetOrAdd<LevelGate>(gate.gameObject);
        SetString(levelGate, "requiredLevelId", requiredLevel);
        SetObject(levelGate, "doorSprite", visual);
        SetObject(levelGate, "doorCollider", collision);
        SetBool(levelGate, "hideWhenUnlocked", true);
    }

    private static void Entry(Transform parent, string name,
        Vector2 position, Vector2 size, string room, string level,
        string objective, MonoBehaviour source)
    {
        Transform triggerObject = Child(parent, name);
        triggerObject.position = position;
        BoxCollider2D trigger =
            GetOrAdd<BoxCollider2D>(triggerObject.gameObject);
        trigger.isTrigger = true;
        trigger.size = size;
        LevelEntryTrigger component =
            GetOrAdd<LevelEntryTrigger>(triggerObject.gameObject);
        SetString(component, "roomId", room);
        SetString(component, "levelId", level);
        SetString(component, "objectiveText", objective);
        SetObject(component, "objectiveStateSource", source);
        SetBool(component, "triggerOnlyOnce", false);
        SetBool(component, "suppressUnchangedEntries", true);
    }

    private static void ConfigureManager(LevelManager manager,
        string room, string level, string objective, bool initialize,
        Transform spawn, MonoBehaviour source)
    {
        SetString(manager, "roomId", room);
        SetString(manager, "levelId", level);
        SetString(manager, "initialObjective", objective);
        SetObject(manager, "objectiveStateSource", source);
        SetObject(manager, "playerSpawnPoint", spawn);
        SetObject(manager, "playerTransform", null);
        manager.ConfigureStartInitialization(initialize);
    }

    private static void Validate(Scene wing)
    {
        Transform spawn = Find(wing, "PlayerSpawn")?.transform;
        if (spawn == null || Vector2.Distance(spawn.position,
            new Vector2(-7f, 0f)) > 0.001f)
            throw new InvalidOperationException("Room 4 spawn changed.");
        if (Count<ReactionSetupController>(wing) != 2 ||
            Count<ReactionSetupHeaterCarriage2D>(wing) != 2 ||
            Count<ReactionSetupBath2D>(wing) != 2 ||
            Count<ReactionSetupVessel2D>(wing) != 2 ||
            Count<ReactionSetupPushApparatus2D>(wing) != 3 ||
            Count<ReactionSetupReagentPort>(wing) != 6 ||
            Count<ReactionSetupControl>(wing) != 4 ||
            Count<Room4CrudeSample2D>(wing) != 1 ||
            Count<ReactionSetupSiteMarker2D>(wing) != 0 ||
            Count<FellowLabmateRoute2D>(wing) != 3 || Count<LevelGate>(wing) != 2)
            throw new InvalidOperationException("Room 4 is missing required aspirin fixtures.");

        GameObject guidedBay = Find(wing, "Room4_Level1");
        GameObject aspirinBay = Find(wing, "Room4_Level2");
        if (guidedBay == null || aspirinBay == null ||
            guidedBay.GetComponentsInChildren<ReactionSetupPushApparatus2D>(true).Length != 0)
            throw new InvalidOperationException("Loose apparatus belongs only in Room 4-2.");
        Transform loose = aspirinBay.transform.Find("LooseApparatus");
        ReactionSetupController aspirinController =
            aspirinBay.GetComponentInChildren<ReactionSetupController>(true);
        ReactionSetupPushApparatus2D[] pieces =
            aspirinBay.GetComponentsInChildren<ReactionSetupPushApparatus2D>(true);
        if (loose == null || aspirinController == null || pieces.Length != 3 ||
            Array.Exists(pieces, piece => piece.Owner != aspirinController ||
                !piece.transform.IsChildOf(loose)) ||
            Array.FindAll(pieces, piece => piece.Kind == ReactionSetupApparatusKind.Bath).Length != 1 ||
            Array.FindAll(pieces, piece => piece.Kind == ReactionSetupApparatusKind.Vessel).Length != 1 ||
            Array.FindAll(pieces, piece => piece.Kind == ReactionSetupApparatusKind.IceBath).Length != 1)
            throw new InvalidOperationException("Room 4-2 needs separated pushable bath, vessel, and ice bath.");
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
            foreach (Transform item in
                root.GetComponentsInChildren<Transform>(true))
                if (item.name == name) return item.gameObject;
        return null;
    }

    private static Transform Child(Transform parent, string name,
        bool rectangle = false)
    {
        Transform found = parent.Find(name);
        if (found != null) return found;
        var item = rectangle
            ? new GameObject(name, typeof(RectTransform))
            : new GameObject(name);
        item.transform.SetParent(parent, false);
        return item.transform;
    }

    private static SpriteRenderer Box(Transform parent, string name,
        Vector2 position, Vector2 size, Color color, int order, bool solid)
    {
        Transform item = Child(parent, name);
        item.position = position;
        if (solid)
        {
            BoxCollider2D collider = GetOrAdd<BoxCollider2D>(item.gameObject);
            collider.isTrigger = false;
            collider.size = size;
        }
        return Visual(item, "Visual", size, color, order);
    }

    private static SpriteRenderer Visual(Transform parent, string name,
        Vector2 size, Color color, int order)
    {
        Transform item = Child(parent, name);
        item.localPosition = Vector3.zero;
        item.localRotation = Quaternion.identity;
        item.localScale = new Vector3(
            size.x / square.bounds.size.x,
            size.y / square.bounds.size.y, 1f);
        SpriteRenderer renderer = GetOrAdd<SpriteRenderer>(item.gameObject);
        renderer.sprite = square;
        renderer.sharedMaterial = material;
        renderer.color = color;
        renderer.sortingOrder = order;
        return renderer;
    }

    private static TextMeshPro Label(Transform parent, string name,
        string text, Vector2 position, float size, Vector2 bounds,
        float fontScale = 2.5f)
    {
        Transform item = Child(parent, name, true);
        item.position = position;
        item.localScale = Vector3.one;
        TextMeshPro label = GetOrAdd<TextMeshPro>(item.gameObject);
        label.text = text;
        label.fontSize = Mathf.Max(3f, size * fontScale);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.1f, 0.16f, 0.2f);
        label.rectTransform.sizeDelta = bounds;
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        MeshRenderer mesh = label.GetComponent<MeshRenderer>();
        if (mesh != null) mesh.sortingOrder = 9;
        return label;
    }

    private static T GetOrAdd<T>(GameObject target) where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : target.AddComponent<T>();
    }

    private static void SetString(UnityEngine.Object target,
        string field, string value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).stringValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetBool(UnityEngine.Object target,
        string field, bool value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).boolValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObject(UnityEngine.Object target,
        string field, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.Update();
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}

