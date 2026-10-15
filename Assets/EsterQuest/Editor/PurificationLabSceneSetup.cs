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
    private const string HubPath = "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string FinalPath = "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private const float West = -10f, Divider = 18f, East = 46f, South = -15f, North = 12f;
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

    [MenuItem("Tools/EsterQuest/Room 5/Apply Separation Chain")]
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
            EditorSceneManager.MarkSceneDirty(lab);
            EditorSceneManager.SaveScene(lab);
            Debug.Log("Room 5 separation chain saved with two playable benches.");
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
        var remove = new List<GameObject>();
        foreach (Transform child in root)
            if (GeneratedChildren.Contains(child.name)) remove.Add(child.gameObject);
        foreach (GameObject child in remove) UnityEngine.Object.DestroyImmediate(child);

        Environment(root);
        PurificationBenchController2D aspirin = Bay(root, "Room5_Level1",
            PurificationChainStage.AspirinIsolation, "room5_level1", 4f);
        PurificationBenchController2D extraction = Bay(root, "Room5_Level2",
            PurificationChainStage.Extraction, "room5_level2", 32f);
        ChemistD(root);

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
        Entry(root, "EntryTrigger_room5_level2", new Vector2(20.2f, -10f),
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
        Label(exit, "ExitLabel", "FINAL CHAMBER", new Vector2(East - 4.5f, -12.5f),
            4f, new Vector2(6.5f, 1f));

        Routes(root);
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
        Box(area, "WallEastLower", new Vector2(East, -13.25f),
            new Vector2(1f, 3.5f), wall, 2, true);
        Box(area, "DividerUpper", new Vector2(Divider, 1.75f),
            new Vector2(1f, 20.5f), wall, 2, true);
        Box(area, "DividerLower", new Vector2(Divider, -13.25f),
            new Vector2(1f, 3.5f), wall, 2, true);
        Box(area, "DividerLabel", new Vector2(Divider, 10f),
            new Vector2(1.3f, 1.2f), new Color(0.39f, 0.57f, 0.59f), 3, false);
    }

    private static PurificationBenchController2D Bay(Transform root, string name,
        PurificationChainStage stage, string levelId, float centerX)
    {
        Transform bay = Child(root, name);
        PurificationBenchController2D bench = GetOrAdd<PurificationBenchController2D>(bay.gameObject);
        Transform panelObject = Child(bay, "BenchPanel");
        var presenter = GetOrAdd<PurificationSamplePresenter2D>(panelObject.gameObject);
        var panel = GetOrAdd<PurificationBenchPanel2D>(panelObject.gameObject);
        bench.Configure(stage, levelId, presenter);
        panel.Configure(bench, null, null);

        Vector2 benchPoint = new Vector2(centerX - 1f, 0.5f);
        Transform art = Child(bay, "BenchArtSlot");
        art.position = benchPoint;
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(art.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(5.2f, 2.8f);
        Box(art, "BenchVisual", benchPoint, reach.size,
            new Color(0.43f, 0.66f, 0.69f), 4, false);
        Label(art, "BenchLabel", "SEPARATION BENCH", benchPoint + Vector2.up * 1.8f,
            3.5f, new Vector2(7f, 0.8f));
        GetOrAdd<PurificationBenchInteractable2D>(art.gameObject).Configure(bench, panel);

        Vector2 samplePoint = benchPoint + Vector2.left * 1.7f;
        Box(bay, "SampleArtSlot", samplePoint, new Vector2(0.85f, 1.1f),
            stage == PurificationChainStage.AspirinIsolation
                ? new Color(0.36f, 0.7f, 0.82f) : new Color(0.63f, 0.4f, 0.68f), 6, false);
        Label(bay, "StageLabel", stage == PurificationChainStage.AspirinIsolation
                ? "5-1  ASPIRIN ISOLATION" : "5-2  EXTRACTION FRACTIONS",
            new Vector2(centerX, 8.3f), 4f, new Vector2(18f, 1f));

        Transform inspection = Child(bay, "InspectResult");
        inspection.position = new Vector3(centerX + 8f, 1f);
        BoxCollider2D inspectReach = GetOrAdd<BoxCollider2D>(inspection.gameObject);
        inspectReach.isTrigger = true;
        inspectReach.size = new Vector2(1.8f, 1.8f);
        Box(inspection, "ResultArtSlot", inspection.position, inspectReach.size,
            new Color(0.28f, 0.59f, 0.62f), 5, false);
        Label(inspection, "InspectLabel", "RESULT", inspection.position + Vector3.down * 1.3f,
            3.4f, new Vector2(3f, 0.8f));
        GetOrAdd<PurificationSampleWindow2D>(inspection.gameObject).Configure(bench);

        if (stage == PurificationChainStage.AspirinIsolation)
        {
            Transform product = Child(bay, "ProductCollectionSlot");
            product.position = new Vector3(centerX + 8f, -5.5f);
            BoxCollider2D productReach = GetOrAdd<BoxCollider2D>(product.gameObject);
            productReach.isTrigger = true;
            productReach.size = new Vector2(1.6f, 1.6f);
            Box(product, "ProductVesselArtSlot", product.position, productReach.size,
                new Color(0.81f, 0.74f, 0.48f), 5, false);
            Label(product, "ProductLabel", "SOLID VESSEL", product.position + Vector3.down * 1.2f,
                3.2f, new Vector2(4f, 0.8f));
            GetOrAdd<PurificationProductCollector2D>(product.gameObject).Configure(bench);
        }
        else
        {
            Receiver(bay, "BenzoateReceiverArtSlot", "A", new Vector2(centerX + 4f, 5f),
                new Color(0.43f, 0.69f, 0.85f));
            Receiver(bay, "PhenoxideReceiverArtSlot", "B", new Vector2(centerX + 7f, 5f),
                new Color(0.54f, 0.76f, 0.8f));
            Receiver(bay, "OrganicReceiverArtSlot", "C", new Vector2(centerX + 10f, 5f),
                new Color(0.76f, 0.61f, 0.4f));
            Box(bay, "OtherMethodsControl", new Vector2(centerX - 8f, -7f),
                new Vector2(2f, 1.5f), new Color(0.53f, 0.57f, 0.61f), 4, false);
            Label(bay, "OtherMethodsLabel", "MORE METHODS\nON BENCH", new Vector2(centerX - 8f, -8.5f),
                3f, new Vector2(5f, 1.5f));
        }
        ResetControl(bay, bench, centerX + 8f);
        HintBoard(bay, bench, stage, centerX + 8f);
        return bench;
    }

    private static void Receiver(Transform bay, string name, string label, Vector2 position, Color color)
    {
        Box(bay, name, position, new Vector2(1.25f, 1.5f), color, 5, false);
        Label(bay, name + "Label", "JAR " + label, position + Vector2.down * 1.15f,
            3f, new Vector2(3f, 0.7f));
    }

    private static void ResetControl(Transform bay, PurificationBenchController2D bench, float x)
    {
        Transform reset = Child(bay, "ResetTrial");
        reset.position = new Vector3(x, -9.5f);
        BoxCollider2D reach = GetOrAdd<BoxCollider2D>(reset.gameObject);
        reach.isTrigger = true;
        reach.size = new Vector2(1.7f, 1.4f);
        Box(reset, "ResetButton", reset.position, reach.size,
            new Color(0.68f, 0.36f, 0.29f), 5, false);
        Label(reset, "ResetLabel", "RESET", reset.position + Vector3.down * 1.2f,
            3.6f, new Vector2(3f, 0.8f));
        GetOrAdd<PurificationResetControl2D>(reset.gameObject).Configure(bench);
    }

    private static void HintBoard(Transform bay, PurificationBenchController2D bench,
        PurificationChainStage stage, float x)
    {
        Transform board = Child(bay, "ConceptHintBoard");
        board.position = new Vector3(x, North - 0.8f);
        BoxCollider2D solid = GetOrAdd<BoxCollider2D>(board.gameObject);
        solid.size = new Vector2(2.2f, 1.4f);
        Box(board, "BoardFace", board.position, solid.size,
            new Color(0.28f, 0.55f, 0.63f), 5, false);
        Label(board, "BoardLabel", "HINT", board.position, 3.8f, new Vector2(2.2f, 0.9f));
        GetOrAdd<PurificationHintBoard2D>(board.gameObject).Configure(bench, stage,
            stage == PurificationChainStage.AspirinIsolation
                ? "hint_room5_aspirin_chain" : "hint_room5_extraction_chain");
    }

    private static void ChemistD(Transform root)
    {
        Transform first = Child(root.Find("Room5_Level1"), "SeniorChemistDStand");
        first.position = new Vector3(-6.5f, -9f);
        Transform second = Child(root.Find("Room5_Level2"), "SeniorChemistDStand");
        second.position = new Vector3(40f, -4f);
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
        GetOrAdd<Room5ChemistDDirector2D>(npc.gameObject).Configure(interaction, first, second);
    }

    private static void Routes(Transform root)
    {
        Transform routes = Child(root, "Room5_FellowLabmate_Routes");
        Route(routes, "room5_level1", -8f, 16f);
        Route(routes, "room5_level2", 20f, 44f);
    }

    private static void Route(Transform parent, string levelId, float left, float right)
    {
        Transform route = Child(parent, "Route_" + levelId);
        Transform entry = Child(route, "CompanionEntry");
        entry.position = new Vector3(left + 1f, -12f);
        Transform area = Child(route, "RoamingBounds");
        area.position = new Vector3((left + right) / 2f, -1.5f);
        BoxCollider2D bounds = GetOrAdd<BoxCollider2D>(area.gameObject);
        bounds.isTrigger = true;
        bounds.size = new Vector2(right - left, 24f);
        Transform a = Child(route, "Waypoint_1");
        Transform b = Child(route, "Waypoint_2");
        a.position = new Vector3(left + 2f, -10f);
        b.position = new Vector3(right - 2f, 8f);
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
            Count<LevelGate>(lab) != 2 || Count<RoomCameraZone2D>(lab) != 2 ||
            Find(lab, "ExitToAspirinApplicationChamber") == null ||
            Find(lab, "ProductCollectionSlot") == null)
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
