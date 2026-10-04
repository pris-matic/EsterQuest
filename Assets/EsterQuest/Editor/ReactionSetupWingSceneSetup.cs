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
    private const float East = 42f;
    private const float HalfHeight = 10f;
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
            Scene landing = Open(LandingPath, opened);
            Scene hub = Open(HubPath, opened);
            if (wing.isDirty || landing.isDirty)
                throw new InvalidOperationException(
                    "Save the Room 4 and Purification scenes before rebuilding them.");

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
            BuildLanding(landing);
            Physics2D.SyncTransforms();
            Validate(wing, landing);
            EditorSceneManager.MarkSceneDirty(wing);
            EditorSceneManager.SaveScene(wing);
            EditorSceneManager.MarkSceneDirty(landing);
            EditorSceneManager.SaveScene(landing);
            Debug.Log("Room 4 setup complete: two routed stations, NPCs, " +
                "progression, companion routes, and Purification landing.");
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
            "Room4_Level2", second, Divider, 24f, false);

        Room4EntranceObjectiveState arrival =
            GetOrAdd<Room4EntranceObjectiveState>(entrance.gameObject);
        arrival.Configure(firstController, secondController);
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
            new Vector2(East - 3f, 3f), 1.2f, new Vector2(7f, 1f));

        BuildNpc(entrance, "SeniorChemistC", "Senior Chemist C",
            "senior_chemist_c_room4_arrival", "room4_level0",
            new Vector2(-5.4f, 3.2f));
        BuildNpc(root.Find("Room4_Level2"), "Mentor_ReactionSetup_Final",
            "Mentor", "mentor_reaction_setup_final", "room4_level2",
            new Vector2(Divider + 3f, 4.8f));
        BuildRoutes(root);
        BuildNavigation(root);
    }

    private static void BuildWingEnvironment(Transform root)
    {
        Transform environment = Child(root, "Environment");
        Box(environment, "Floor", new Vector2((West + East) / 2f, 0f),
            new Vector2(East - West, HalfHeight * 2f),
            new Color(0.95f, 0.96f, 0.94f), -20, false);
        Color wall = new Color(0.25f, 0.35f, 0.43f);
        Box(environment, "Wall_West_North", new Vector2(West, 5.5f),
            new Vector2(1f, 9f), wall, 2, true);
        Box(environment, "Wall_West_South", new Vector2(West, -5.5f),
            new Vector2(1f, 9f), wall, 2, true);
        Box(environment, "Wall_East_North", new Vector2(East, 5.5f),
            new Vector2(1f, 9f), wall, 2, true);
        Box(environment, "Wall_East_South", new Vector2(East, -5.5f),
            new Vector2(1f, 9f), wall, 2, true);
        Box(environment, "Wall_North", new Vector2(16f, HalfHeight),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(environment, "Wall_South", new Vector2(16f, -HalfHeight),
            new Vector2(East - West + 1f, 1f), wall, 2, true);
        Box(environment, "Divider_North", new Vector2(Divider, 5.5f),
            new Vector2(1f, 9f), wall, 2, true);
        Box(environment, "Divider_South", new Vector2(Divider, -5.5f),
            new Vector2(1f, 9f), wall, 2, true);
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
        controller.SetCondenserOpen(true);
        controller.SetHeaterMode(ReactionSetupHeaterMode.Off);
        if (guided)
        {
            controller.SetAcid("ethanoic_acid");
            controller.SetAlcohol("butan_1_ol");
        }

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
        BuildReagents(bay, controller, center, guided);
        return controller;
    }

    private static void BuildRig(Transform bay,
        ReactionSetupController controller, float center, bool guided)
    {
        Transform rig = Child(bay, "ReactionRig");
        Box(rig, "Condenser", new Vector2(center - 5f, 5f),
            new Vector2(1.5f, 1.7f), new Color(0.33f, 0.62f, 0.75f), 4, true);
        Label(rig, "CondenserLabel", "OPEN CONDENSER",
            new Vector2(center - 5f, 6.35f), 0.9f, new Vector2(5f, 1f));
        Box(rig, "ReactionFlask", new Vector2(center - 1.6f, 5.1f),
            new Vector2(1.6f, 1.5f), new Color(0.68f, 0.74f, 0.79f), 4, true);
        Label(rig, "FlaskLabel",
            "REACTION FLASK\nACID + ALCOHOL -> ESTER + WATER\n" +
            "ESTER + WATER -> ACID + ALCOHOL",
            new Vector2(center - 1.6f, 7f), 0.62f,
            new Vector2(9f, 2f));
        Box(rig, "WaterTrap", new Vector2(center + 0.5f, 5.1f),
            new Vector2(1.5f, 1.5f), new Color(0.29f, 0.7f, 0.84f), 4, true);
        Label(rig, "TrapLabel", "WATER TRAP\nLOWER: WATER / UPPER: RETURN",
            new Vector2(center + 1.2f, 7f), 0.8f,
            new Vector2(8f, 1.4f));
        Label(rig, "CarrierLabel", guided
                ? "CYCLOHEXANE CARRIER + CATALYST PREPARED"
                : "TOLUENE CARRIER + CATALYST PREPARED",
            new Vector2(center - 0.5f, 8.5f), 0.8f,
            new Vector2(10f, 0.8f));

        Transform networkObject = Child(rig, "PhysicalFlowNetwork");
        ReactionSetupFlowNetwork2D network =
            GetOrAdd<ReactionSetupFlowNetwork2D>(networkObject.gameObject);
        Transform anchors = Child(networkObject, "FixedPorts");
        var fixedPorts = new[]
        {
            Port(anchors, "condenser_out", "condenser",
                ReactionSetupPortRole.CondenserSource,
                new Vector2(center - 5f, 2f), true, Vector2.right),
            Port(anchors, "direct_return", "flask_direct",
                ReactionSetupPortRole.FlaskReturn,
                new Vector2(center - 1.6f, 2f), false, Vector2.left),
            Port(anchors, "trap_in", "trap",
                ReactionSetupPortRole.TrapInlet,
                new Vector2(center + 0.4f, 2f), false, Vector2.left),
            Port(anchors, "trap_water", "trap",
                ReactionSetupPortRole.TrapWaterStore,
                new Vector2(center + 0.4f, 0.6f), true, Vector2.down),
            Port(anchors, "trap_organic", "trap",
                ReactionSetupPortRole.TrapOrganicOverflow,
                new Vector2(center + 0.6f, 0f), true, Vector2.right),
            Port(anchors, "organic_return", "flask_organic",
                ReactionSetupPortRole.FlaskReturn,
                new Vector2(center + 4.4f, 0f), false, Vector2.left),
            Port(anchors, "waste_terminal", "waste",
                ReactionSetupPortRole.Waste,
                new Vector2(center + 5.4f, 0f), false, Vector2.left)
        };
        Label(rig, "DirectReturnLabel", "DIRECT RETURN",
            new Vector2(center - 1.6f, 3f), 0.8f, new Vector2(4f, 0.7f));
        Label(rig, "TrapFeedLabel", "TRAP FEED",
            new Vector2(center + 0.4f, 3f), 0.8f, new Vector2(3f, 0.7f));
        Label(rig, "OrganicReturnLabel", "ORGANIC RETURN",
            new Vector2(center + 4.4f, -1f), 0.8f,
            new Vector2(4f, 0.7f));
        Label(rig, "WasteLabel", "WASTE / LOSS",
            new Vector2(center + 5.4f, 1f), 0.8f,
            new Vector2(3f, 0.7f));

        ReactionSetupFlowBridge2D condensate = Bridge(rig, controller,
            "CondensateBridge", new Vector2(center + (guided ? -2f : -3f), 2f),
            new Vector2(center - 1.5f, 2f), new Vector2(3.8f, 1.2f));
        ReactionSetupFlowBridge2D organic = Bridge(rig, controller,
            "OrganicReturnBridge", new Vector2(center + 2f, 0f),
            new Vector2(center + 3.5f, 0f), new Vector2(4.2f, 1.2f));
        Transform resultObject = Child(rig, "RouteAndResults");
        ReactionSetupResultPresenter presenter =
            GetOrAdd<ReactionSetupResultPresenter>(resultObject.gameObject);
        TextMeshPro route = Label(resultObject, "RouteStatus", "COLD PREVIEW OFF",
            new Vector2(center, -2.1f), 1.0f, new Vector2(15f, 0.8f));
        TextMeshPro water = Label(resultObject, "TrapStatus",
            "TRAP: NO WATER COLLECTED", new Vector2(center + 4f, 4f),
            0.75f, new Vector2(6f, 0.8f));
        TextMeshPro baseline = Label(resultObject, "BaselineVessel",
            "BASELINE\nAwaiting trial", new Vector2(center - 4.2f, -3.65f),
            0.85f, new Vector2(7f, 1.8f));
        TextMeshPro collected = Label(resultObject, "CollectionVessel",
            "WATER COLLECTED\nAwaiting trial",
            new Vector2(center + 3f, -3.65f), 0.85f,
            new Vector2(7f, 1.8f));
        LineRenderer condensatePreview = Line(resultObject, "CondensatePreview",
            new Color(0.25f, 0.65f, 0.95f));
        LineRenderer waterPreview = Line(resultObject, "WaterPreview",
            new Color(0.25f, 0.5f, 0.95f));
        LineRenderer organicPreview = Line(resultObject, "OrganicPreview",
            new Color(0.95f, 0.6f, 0.2f));
        presenter.Configure(route, baseline, collected, water,
            condensatePreview, waterPreview, organicPreview);
        Transform heaterEffect = Child(resultObject, "HeaterGlow");
        heaterEffect.position = new Vector3(center - 1.6f, 4.05f);
        SpriteRenderer glow = Visual(heaterEffect, "Box",
            new Vector2(1.3f, 0.35f),
            new Color(1f, 0.5f, 0.15f, 0.7f), 5);
        Transform bubbleEffect = Child(resultObject, "FlaskBubbles");
        bubbleEffect.position = new Vector3(center - 1.6f, 5.1f);
        SpriteRenderer bubbles = Visual(bubbleEffect, "Box",
            new Vector2(0.3f, 0.3f),
            new Color(0.65f, 0.88f, 0.98f, 0.6f), 6);
        Transform collectedWater = Child(resultObject, "TrapFill");
        collectedWater.position = new Vector3(center + 0.5f, 4.65f);
        SpriteRenderer fill = Visual(collectedWater, "Box",
            new Vector2(0.95f, 0.55f),
            new Color(0.23f, 0.54f, 0.98f, 0.8f), 6);
        Transform waterMarker = Child(resultObject, "GhostWaterMarker");
        Visual(waterMarker, "Box", new Vector2(0.22f, 0.22f),
            new Color(0.25f, 0.52f, 1f), 8);
        TextMeshPro waterMarkerLabel = Label(waterMarker,
            "NameLabel", "water", Vector2.zero,
            0.65f, new Vector2(2f, 0.6f));
        waterMarkerLabel.transform.localPosition = new Vector3(0f, -0.5f);
        Transform organicMarker = Child(resultObject, "GhostOrganicMarker");
        Visual(organicMarker, "Box", new Vector2(0.22f, 0.22f),
            new Color(0.98f, 0.68f, 0.22f), 8);
        TextMeshPro organicMarkerLabel = Label(organicMarker,
            "NameLabel", "organic condensate", Vector2.zero,
            0.65f, new Vector2(2f, 0.6f));
        organicMarkerLabel.transform.localPosition = new Vector3(0f, -0.5f);
        presenter.ConfigureEffects(glow, bubbles, fill,
            waterMarker, organicMarker);
        var links = new[]
        {
            new ReactionSetupFlowLink("condenser_out", "CondensateBridge_in"),
            new ReactionSetupFlowLink("trap_organic", "OrganicReturnBridge_in")
        };
        LineRenderer[] tethers =
        {
            Line(resultObject, "CondenserFlexibleLink", Color.gray),
            Line(resultObject, "TrapUpperFlexibleLink", Color.gray)
        };
        network.Configure(controller, presenter, fixedPorts,
            new[] { condensate, organic }, links, tethers);

        Control(rig, controller, network, "ElectricHeater",
            ReactionSetupControlAction.ElectricHeater,
            new Vector2(center - 6.6f, -5.4f), "ELECTRIC HEATER");
        Control(rig, controller, network, "ColdPreview",
            ReactionSetupControlAction.ColdPreview,
            new Vector2(center - 3.7f, -5.4f), "COLD PREVIEW");
        Control(rig, controller, network, "ResetFreshCharges",
            ReactionSetupControlAction.Reset,
            new Vector2(center - 0.8f, -5.4f), "FRESH CHARGES / RESET");
        Control(rig, controller, network, "ComparisonStand",
            ReactionSetupControlAction.Compare,
            new Vector2(center + 5.6f, -5.4f), "COMPARE MIXTURES");
        if (guided)
        {
            Control(rig, controller, network, "AfterRunDryingJar",
                ReactionSetupControlAction.DryingJar,
                new Vector2(center + 2.4f, -5.4f), "DRY FINISHED SAMPLE");
            Control(rig, controller, network, "OpenFlameBurner",
                ReactionSetupControlAction.OpenFlameDecoy,
                new Vector2(center + 8.3f, -5.4f), "OPEN FLAME?");
        }
        else
        {
            Control(rig, controller, network, "CondenserStopper",
                ReactionSetupControlAction.CondenserStopper,
                new Vector2(center + 2.4f, -5.4f), "CONDENSER STOPPER?");
        }
    }

    private static ReactionSetupFlowPortAnchor2D Port(Transform parent,
        string id, string node, ReactionSetupPortRole role,
        Vector2 position, bool output, Vector2 normal)
    {
        Transform port = Child(parent, "Port_" + id);
        port.position = position;
        Visual(port, "Marker", new Vector2(0.22f, 0.22f),
            output ? new Color(0.2f, 0.7f, 0.9f) :
                new Color(0.92f, 0.57f, 0.25f), 7);
        ReactionSetupFlowPortAnchor2D component =
            GetOrAdd<ReactionSetupFlowPortAnchor2D>(port.gameObject);
        component.Configure(id, node, role, output, normal);
        return component;
    }

    private static ReactionSetupFlowBridge2D Bridge(Transform parent,
        ReactionSetupController controller, string name, Vector2 home,
        Vector2 railCenter, Vector2 railSize)
    {
        Transform rail = Child(parent, name + "Rail");
        rail.position = railCenter;
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(rail.gameObject);
        bounds.isTrigger = true;
        bounds.size = railSize;
        Visual(rail, "RailVisual", railSize,
            new Color(0.34f, 0.43f, 0.48f, 0.3f), 1);
        Transform objectTransform = Child(parent, name);
        objectTransform.position = home;
        objectTransform.gameObject.layer = 3;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(objectTransform.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(0.8f, 0.8f);
        Rigidbody2D body = GetOrAdd<Rigidbody2D>(objectTransform.gameObject);
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.useFullKinematicContacts = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Visual(objectTransform, "ChannelBox", new Vector2(0.8f, 0.8f),
            new Color(0.45f, 0.42f, 0.86f), 6);
        Transform inlet = Child(objectTransform, "Inlet");
        inlet.localPosition = new Vector3(-0.4f, 0f);
        inlet.localRotation = Quaternion.Euler(0f, 0f, 180f);
        Transform outlet = Child(objectTransform, "Outlet");
        outlet.localPosition = new Vector3(0.4f, 0f);
        Visual(inlet, "PortMarker", new Vector2(0.15f, 0.15f), Color.cyan, 8);
        Visual(outlet, "PortMarker", new Vector2(0.15f, 0.15f), Color.yellow, 8);
        GetOrAdd<PushableObject>(objectTransform.gameObject);
        ReactionSetupFlowBridge2D bridge =
            GetOrAdd<ReactionSetupFlowBridge2D>(objectTransform.gameObject);
        bridge.Configure(name, inlet, outlet, bounds, controller);
        Label(parent, name + "Label", name == "CondensateBridge"
                ? "PUSH: CONDENSATE ROUTE" : "PUSH: UPPER ORGANIC RETURN",
            home + Vector2.up * 1.2f, 0.75f, new Vector2(6.8f, 0.8f));
        return bridge;
    }

    private static LineRenderer Line(Transform parent, string name, Color color)
    {
        Transform lineObject = Child(parent, name);
        LineRenderer line = GetOrAdd<LineRenderer>(lineObject.gameObject);
        line.useWorldSpace = true;
        line.sharedMaterial = material;
        line.startColor = line.endColor = color;
        line.sortingOrder = 8;
        line.positionCount = 0;
        return line;
    }

    private static void BuildReagents(Transform bay,
        ReactionSetupController controller, float center, bool guided)
    {
        Transform shelf = Child(bay, "ReagentShelf");
        if (guided)
        {
            Reagent(shelf, "EthanoicAcid", "ethanoic_acid",
                "Ethanoic acid", "CH3-COOH",
                new Vector2(center - 8.2f, -1.6f));
            Reagent(shelf, "Butan1Ol", "butan_1_ol",
                "Butan-1-ol", "CH3-CH2-CH2-CH2-OH",
                new Vector2(center - 3.7f, -1.6f));
        }
        else
        {
            Reagent(shelf, "ButanoicAcid", "butanoic_acid",
                "Butanoic acid", "CH3-CH2-CH2-COOH",
                new Vector2(center - 9f, -1.6f));
            Reagent(shelf, "PropanoicAcid", "propanoic_acid",
                "Propanoic acid", "CH3-CH2-COOH",
                new Vector2(center - 4.5f, -1.6f));
            Reagent(shelf, "BenzylAlcohol", "benzyl_alcohol",
                "Benzyl alcohol", "C6H5-CH2-OH",
                new Vector2(center, -1.6f));
            Reagent(shelf, "PhenethylAlcohol", "phenethyl_alcohol",
                "2-Phenylethan-1-ol", "C6H5-CH2-CH2-OH",
                new Vector2(center + 4.5f, -1.6f));
        }
        ReagentPort(shelf, controller, "AcidPort", true,
            guided ? "ethanoic_acid" : "",
            new Vector2(center - 8.2f, -4f));
        ReagentPort(shelf, controller, "AlcoholPort", false,
            guided ? "butan_1_ol" : "",
            new Vector2(center - 5.5f, -4f));
    }

    private static void Reagent(Transform parent, string name,
        string id, string label, string formula, Vector2 position)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(0.85f, 0.85f);
        Visual(item, "BottleBox", solid.size,
            new Color(0.82f, 0.48f, 0.29f), 5);
        Label(item, "ReagentLabel", label + "\n" + formula,
            position + Vector2.up * 1.25f, 0.66f,
            new Vector2(4.2f, 1.3f));
        GetOrAdd<ReactionSetupReagent>(item.gameObject).Configure(id, label);
    }

    private static void ReagentPort(Transform parent,
        ReactionSetupController controller, string name, bool acid,
        string initial, Vector2 position)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.2f, 0.8f);
        Visual(item, "PortBox", solid.size,
            acid ? new Color(0.35f, 0.62f, 0.85f) :
                new Color(0.87f, 0.64f, 0.31f), 5);
        TextMeshPro nameLabel = Label(item, "PortLabel", "",
            position + Vector2.down * 1f, 0.75f,
            new Vector2(4.5f, 0.8f));
        GetOrAdd<ReactionSetupReagentPort>(item.gameObject)
            .Configure(controller, acid, initial, nameLabel);
    }

    private static void Control(Transform parent,
        ReactionSetupController controller,
        ReactionSetupFlowNetwork2D network, string name,
        ReactionSetupControlAction action, Vector2 position,
        string label)
    {
        Transform item = Child(parent, name);
        item.position = position;
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(item.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(1.05f, 0.9f);
        Visual(item, "ControlBox", solid.size,
            action == ReactionSetupControlAction.ElectricHeater
                ? new Color(0.88f, 0.48f, 0.28f)
                : new Color(0.45f, 0.56f, 0.64f), 5);
        Label(item, "ControlLabel", label,
            position + Vector2.down * 1.15f, 0.7f,
            new Vector2(5f, 0.9f));
        GetOrAdd<ReactionSetupControl>(item.gameObject)
            .Configure(controller, network, action);
    }

    private static void WallHint(Transform bay, float x,
        bool guided, string entryId)
    {
        Transform board = Child(bay, "WallHintBoard");
        board.position = new Vector3(x, 8.4f);
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(board.gameObject);
        solid.isTrigger = false;
        solid.size = new Vector2(2f, 0.9f);
        Visual(board, "BoardBox", solid.size,
            new Color(0.24f, 0.53f, 0.66f), 5);
        Label(board, "BoardLabel", "REACTION NOTE",
            new Vector2(x, 7.4f), 0.85f, new Vector2(4f, 0.7f));
        InteractableObject note = GetOrAdd<InteractableObject>(board.gameObject);
        SetString(note, "promptText", "Press E to read reaction note");
        SetString(note, "interactionMessage", guided
            ? "Reflux brings condensed liquid back to the flask. A water trap holds the lower water layer while the upper liquid can return. Compare equal starting mixtures and equal heating. Drying a finished sample happens after the reaction."
            : "The acid supplies the -oate part of an ester name; the alcohol supplies its first part. Trace the whole path: condensate reaches the trap, water stays there, and the other liquid has a way back. Keep the heated apparatus open.");
        SetString(note, "journalEntryId", entryId);
    }

    private static void BuildNpc(Transform parent, string name,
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
    }

    private static void BuildRoutes(Transform root)
    {
        Transform routes = Child(root, "Room4_FellowLabmate_Routes");
        Route(routes, "room4_level0", -7.4f, -4.5f, -1.5f);
        Route(routes, "room4_level1", -1.5f, 15.5f, -8f);
        Route(routes, "room4_level2", 20.5f, 39.5f, -8f);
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
            levelId == "room4_level0" ? 4f : 3.2f);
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
        area.position = new Vector3((West + East) / 2f, 0f);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(area.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(East - West - 2f, HalfHeight * 2f - 2f);
        GetOrAdd<FellowLabmateNavigationArea2D>(area.gameObject)
            .Configure(bounds, 0.5f, (1 << 0) | (1 << 3));
    }

    private static void BuildLanding(Scene landing)
    {
        foreach (GameObject root in landing.GetRootGameObjects())
            UnityEngine.Object.DestroyImmediate(root);
        var rootObject = new GameObject("Room5-Purification_Lab");
        SceneManager.MoveGameObjectToScene(rootObject, landing);
        Transform rootTransform = rootObject.transform;
        Box(rootTransform, "Floor", Vector2.zero, new Vector2(20f, 14f),
            new Color(0.95f, 0.96f, 0.94f), -20, false);
        Color wall = new Color(0.25f, 0.35f, 0.43f);
        Box(rootTransform, "Wall_West_North", new Vector2(-10f, 4f),
            new Vector2(1f, 6f), wall, 2, true);
        Box(rootTransform, "Wall_West_South", new Vector2(-10f, -4f),
            new Vector2(1f, 6f), wall, 2, true);
        Box(rootTransform, "Wall_East", new Vector2(10f, 0f),
            new Vector2(1f, 15f), wall, 2, true);
        Box(rootTransform, "Wall_North", new Vector2(0f, 7f),
            new Vector2(21f, 1f), wall, 2, true);
        Box(rootTransform, "Wall_South", new Vector2(0f, -7f),
            new Vector2(21f, 1f), wall, 2, true);
        Transform spawn = Child(rootTransform, "PlayerSpawn");
        spawn.position = new Vector3(-7f, 0f);
        spawn.gameObject.tag = "PlayerSpawn";
        LevelManager manager = GetOrAdd<LevelManager>(rootObject);
        ConfigureManager(manager, "room5", "room5_level0",
            "Explore the Purification Lab.", true, spawn, null);
        Entry(rootTransform, "ArrivalTrigger", new Vector2(-7f, 0f),
            new Vector2(3f, 4f), "room5", "room5_level0",
            "Explore the Purification Lab.", null);
        Label(rootTransform, "AreaLabel", "PURIFICATION LAB",
            new Vector2(0f, 5f), 1.3f, new Vector2(8f, 1f));
        Transform route = Child(rootTransform, "Route_room5_level0");
        Transform entry = Child(route, "CompanionEntry");
        entry.position = new Vector3(-6.3f, -1.6f);
        Transform area = Child(route, "RoamingBounds");
        area.position = new Vector3(0f, -2f);
        BoxCollider2D roam = GetOrAdd<BoxCollider2D>(area.gameObject);
        roam.isTrigger = true;
        roam.size = new Vector2(18f, 8f);
        Transform first = Child(route, "Waypoint_1");
        Transform second = Child(route, "Waypoint_2");
        first.position = new Vector3(-6f, -2f);
        second.position = new Vector3(6f, -2f);
        GetOrAdd<FellowLabmateRoute2D>(route.gameObject)
            .Configure("room5", "room5_level0", entry, roam,
                new[] { first, second });
        Transform navigation = Child(rootTransform, "Room5_NavigationArea");
        BoxCollider2D navBounds =
            GetOrAdd<BoxCollider2D>(navigation.gameObject);
        navBounds.isTrigger = true;
        navBounds.size = new Vector2(18f, 12f);
        GetOrAdd<FellowLabmateNavigationArea2D>(navigation.gameObject)
            .Configure(navBounds, 0.5f, (1 << 0) | (1 << 3));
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

    private static void Validate(Scene wing, Scene landing)
    {
        Transform spawn = Find(wing, "PlayerSpawn")?.transform;
        if (spawn == null || Vector2.Distance(spawn.position,
            new Vector2(-7f, 0f)) > 0.001f)
            throw new InvalidOperationException("Room 4 spawn changed.");
        if (Count<ReactionSetupController>(wing) != 2 ||
            Count<ReactionSetupFlowBridge2D>(wing) != 4 ||
            Count<FellowLabmateRoute2D>(wing) != 3 ||
            Count<LevelGate>(wing) != 2 ||
            Count<ReactionSetupFlowPortAnchor2D>(wing) != 14 ||
            Count<FellowLabmateRoute2D>(landing) != 1)
            throw new InvalidOperationException(
                "Room 4 or Purification landing is missing required fixtures.");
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
        string text, Vector2 position, float size, Vector2 bounds)
    {
        Transform item = Child(parent, name, true);
        item.position = position;
        item.localScale = Vector3.one;
        TextMeshPro label = GetOrAdd<TextMeshPro>(item.gameObject);
        label.text = text;
        label.fontSize = size * 2f;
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

