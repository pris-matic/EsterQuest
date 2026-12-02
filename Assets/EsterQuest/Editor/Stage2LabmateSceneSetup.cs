using System;
using System.Collections.Generic;
using Pathfinding;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Stage2LabmateSceneSetup
{
    private const string BootstrapScenePath =
        "Assets/EsterQuest/Scenes/Bootstrap.unity";
    private const string IntroductionHubScenePath =
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string FunctionalGroupHallScenePath =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";
    private const string RouteRootName = "Stage2_FellowLabmate_Routes";
    private const string NavigationRootName =
        "Stage2_FellowLabmate_NavigationArea";

    [MenuItem("Tools/EsterQuest/Stage 2/Apply Fellow Labmate Setup")]
    private static void ApplyFromMenu()
    {
        try
        {
            ApplySetup();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
    }

    public static void ApplyFromCommandLine()
    {
        ApplySetup();
    }

    [MenuItem(
        "Tools/EsterQuest/Stage 2/Apply Fellow Labmate Setup",
        true)]
    private static bool CanApplyFromMenu()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static void ApplySetup()
    {
        Scene previouslyActive = SceneManager.GetActiveScene();
        var openedScenes = new List<Scene>();

        try
        {
            Scene bootstrap = GetOrOpenScene(
                BootstrapScenePath, openedScenes);
            Scene hub = GetOrOpenScene(
                IntroductionHubScenePath, openedScenes);
            Scene hall = GetOrOpenScene(
                FunctionalGroupHallScenePath, openedScenes);

            EnsureScenesAreClean(bootstrap, hub, hall);

            SpriteRenderer squareReference = FindGameObject(
                hub, "SampleCrate_Alcohol")
                ?.GetComponent<SpriteRenderer>();
            if (squareReference == null ||
                squareReference.sprite == null ||
                squareReference.sharedMaterial == null)
            {
                throw new InvalidOperationException(
                    "Introduction Hub SampleCrate_Alcohol has no usable " +
                    "square sprite and material.");
            }

            ConfigurePersistentLabmate(
                bootstrap,
                squareReference.sprite,
                squareReference.sharedMaterial);
            ConfigureHubRoute(hub);
            ConfigureHallRoutesAndMistakeSources(hall);
            ConfigureNavigationArea(
                hub, new Vector2(30f, -0.5f), new Vector2(31f, 22f));
            ConfigureNavigationArea(
                hall, new Vector2(35f, 30f), new Vector2(45f, 43f));

            Physics2D.SyncTransforms();
            ValidateRoutes(hub, hall);

            NpcSpriteArtSetup.ApplyScene(bootstrap);
            NpcSpriteArtSetup.ApplyScene(hub);
            NpcSpriteArtSetup.ApplyScene(hall);

            EditorSceneManager.SaveScene(bootstrap);
            EditorSceneManager.SaveScene(hub);
            EditorSceneManager.SaveScene(hall);
            AssetDatabase.SaveAssets();

            Debug.Log(
                "Stage 2 Fellow Labmate setup complete: one persistent " +
                "placeholder, five routes, and three analyzer source IDs.");
        }
        finally
        {
            for (int index = openedScenes.Count - 1; index >= 0; index--)
            {
                Scene scene = openedScenes[index];
                if (scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }

            if (previouslyActive.IsValid() && previouslyActive.isLoaded)
            {
                SceneManager.SetActiveScene(previouslyActive);
            }
        }
    }

    private static void ConfigurePersistentLabmate(
        Scene bootstrap,
        Sprite squareSprite,
        Material squareMaterial)
    {
        GameObject persistentRoot = FindGameObject(
            bootstrap, "PersistentGameRoot");
        GameObject player = FindGameObject(bootstrap, "Player");
        if (persistentRoot == null || player == null)
        {
            throw new InvalidOperationException(
                "Bootstrap requires PersistentGameRoot and Player.");
        }

        Transform labmateTransform = GetOrCreateChild(
            persistentRoot.transform,
            "FellowLabmate_Placeholder");
        GameObject labmate = labmateTransform.gameObject;
        labmateTransform.position = new Vector3(38f, -6.2f, 0f);
        labmateTransform.rotation = Quaternion.identity;
        labmateTransform.localScale = Vector3.one;
        labmate.layer = 0;

        ConfigureBody(
            labmateTransform,
            new Color(0.58f, 0.36f, 0.86f),
            squareSprite,
            squareMaterial);
        ConfigureLabel(
            labmateTransform,
            "NPC_Label",
            "Fellow Labmate\nLab partner",
            new Vector3(0f, -1.35f, 0f),
            2.2f,
            new Color(0.12f, 0.18f, 0.22f),
            6,
            new Vector2(5f, 1.5f));

        GameObject indicator = ConfigureInteractionIndicator(
            labmateTransform, squareSprite, squareMaterial);

        BoxCollider2D solid = GetOrAddComponent<BoxCollider2D>(labmate);
        solid.isTrigger = false;
        solid.size = Vector2.one;
        solid.offset = Vector2.zero;

        Transform interactionZone = GetOrCreateChild(
            labmateTransform, "Interaction_Zone");
        interactionZone.localPosition = Vector3.zero;
        interactionZone.localRotation = Quaternion.identity;
        interactionZone.localScale = Vector3.one;
        BoxCollider2D trigger = GetOrAddComponent<BoxCollider2D>(
            interactionZone.gameObject);
        trigger.isTrigger = true;
        trigger.size = new Vector2(2.05f, 2.25f);
        trigger.offset = Vector2.zero;

        Rigidbody2D body = GetOrAddComponent<Rigidbody2D>(labmate);
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        AstarPath astar = GetOrAddComponent<AstarPath>(labmate);
        astar.scanOnStartup = false;
        astar.showNavGraphs = false;
        astar.logPathResults = PathLog.OnlyErrors;
        if (astar.data == null)
        {
            astar.data = new AstarData();
        }

        // Unity serializes a new AstarData.dataString as "". In A* Free
        // 4.2.17 that becomes a non-null zero-byte array, which the runtime
        // tries to open as a zip on Bootstrap startup. Save a valid empty
        // graph archive; the navigator creates/scans its room grid later.
        if (astar.data.GetData() == null ||
            astar.data.GetData().Length == 0)
        {
            AstarPath previousAstar = AstarPath.active;
            AstarPath.active = astar;
            try
            {
                astar.data.SetData(astar.data.SerializeGraphs());
            }
            finally
            {
                AstarPath.active = previousAstar;
            }

            EditorUtility.SetDirty(astar);
        }
        GetOrAddComponent<Seeker>(labmate).drawGizmos = false;
        GetOrAddComponent<AIPath>(labmate);
        FellowLabmateAStarNavigator2D navigator =
            GetOrAddComponent<FellowLabmateAStarNavigator2D>(labmate);
        navigator.Configure(3.6f, 0.08f);

        NpcInkInteractable interactable =
            GetOrAddComponent<NpcInkInteractable>(labmate);
        interactable.Configure(
            "Fellow Labmate",
            "fellow_labmate",
            indicator);

        GetOrAddComponent<LabmateMistakeTracker>(labmate);
        NpcPatrol2D patrol = GetOrAddComponent<NpcPatrol2D>(labmate);
        FellowLabmateFollower2D follower =
            GetOrAddComponent<FellowLabmateFollower2D>(labmate);
        follower.Configure(player.transform, 2.2f, 3.6f);
        follower.ConfigureTrail(0.25f, 100);

        FellowLabmateDirector2D director =
            GetOrAddComponent<FellowLabmateDirector2D>(labmate);
        director.Configure(player.transform, patrol, follower);
        patrol.enabled = false;

        EditorUtility.SetDirty(labmate);
        EditorUtility.SetDirty(interactable);
        EditorUtility.SetDirty(follower);
        EditorUtility.SetDirty(director);
        EditorUtility.SetDirty(astar);
        EditorUtility.SetDirty(navigator);
        EditorSceneManager.MarkSceneDirty(bootstrap);
    }

    private static void ConfigureNavigationArea(
        Scene scene, Vector2 center, Vector2 size)
    {
        Transform root = GetOrCreateSceneRoot(scene, NavigationRootName);
        root.position = center;
        root.rotation = Quaternion.identity;
        root.localScale = Vector3.one;

        BoxCollider2D bounds = GetOrAddComponent<BoxCollider2D>(
            root.gameObject);
        bounds.isTrigger = true;
        bounds.size = size;
        bounds.offset = Vector2.zero;

        FellowLabmateNavigationArea2D area =
            GetOrAddComponent<FellowLabmateNavigationArea2D>(
                root.gameObject);
        area.Configure(bounds, 0.5f, (1 << 0) | (1 << 3));
        if (!area.Validate(out string error))
        {
            throw new InvalidOperationException(
                $"Invalid navigation area in {scene.name}: {error}");
        }

        EditorUtility.SetDirty(area);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void ConfigureHubRoute(Scene hub)
    {
        Transform routeRoot = GetOrCreateSceneRoot(hub, RouteRootName);
        ConfigureRoute(
            routeRoot,
            "Route_room1_level1",
            "room1",
            "room1_level1",
            new Vector2(38f, -6.2f),
            new Vector2(30f, -6f),
            new Vector2(29f, 5f),
            new[]
            {
                // Pass north of the tool bench, then turn between it and the balance bench.
                new Vector2(21f, -4.2f),
                new Vector2(32.45f, -4.15f),
                new Vector2(33.1f, -4.9f),
                new Vector2(38f, -6.2f)
            });
        EditorSceneManager.MarkSceneDirty(hub);
    }

    private static void ConfigureHallRoutesAndMistakeSources(Scene hall)
    {
        Transform routeRoot = GetOrCreateSceneRoot(hall, RouteRootName);

        ConfigureRoute(
            routeRoot,
            "Route_room2_level0",
            "room2",
            "room2_level0",
            new Vector2(43f, 20f),
            new Vector2(45f, 24f),
            new Vector2(18f, 12f),
            new[]
            {
                new Vector2(37f, 20f),
                new Vector2(45f, 20f),
                new Vector2(53f, 24f),
                new Vector2(45f, 30f)
            });

        ConfigureRoute(
            routeRoot,
            "Route_room2_level1",
            "room2",
            "room2_level1",
            new Vector2(33f, 25f),
            new Vector2(24.5f, 26f),
            new Vector2(18f, 10f),
            new[]
            {
                new Vector2(31.5f, 30.5f),
                new Vector2(24f, 30.5f),
                new Vector2(16.5f, 30.5f),
                new Vector2(16.5f, 25f)
            });

        ConfigureRoute(
            routeRoot,
            "Route_room2_level2",
            "room2",
            "room2_level2",
            new Vector2(26f, 35.25f),
            new Vector2(23.5f, 41f),
            new Vector2(16f, 16f),
            new[]
            {
                new Vector2(29.5f, 38f),
                new Vector2(16.5f, 38f),
                new Vector2(16.5f, 45f),
                new Vector2(29.5f, 45f)
            });

        ConfigureRoute(
            routeRoot,
            "Route_room2_level3",
            "room2",
            "room2_level3",
            new Vector2(34.5f, 42.5f),
            new Vector2(44f, 41.5f),
            new Vector2(20f, 16f),
            new[]
            {
                new Vector2(35f, 38f),
                new Vector2(52.5f, 38f),
                new Vector2(52.5f, 48.5f),
                new Vector2(39f, 48.5f)
            });

        SetMistakeSource(hall, "AnalyzerTable", "room2_l1_acid");
        SetMistakeSource(
            hall, "AlcoholAnalyzerTable", "room2_l2_alcohol");
        SetMistakeSource(
            hall, "CarboxylicAcidAnalyzerTable", "room2_l2_acid");
        ConfigureHallGate(hall, "GateToLevel2", "room2_level1");
        ConfigureHallGate(hall, "GateToLevel3", "room2_level2");
        ConfigureHallStartupManagers(hall);
        EditorSceneManager.MarkSceneDirty(hall);
    }

    private static void ConfigureHallGate(
        Scene hall, string gateName, string requiredLevelId)
    {
        GameObject gate = FindGameObject(hall, gateName);
        BoxCollider2D barrier = gate != null
            ? gate.GetComponent<BoxCollider2D>() : null;
        SpriteRenderer sprite = gate != null
            ? gate.GetComponent<SpriteRenderer>() : null;
        if (barrier == null || sprite == null || barrier.isTrigger)
        {
            throw new InvalidOperationException(
                $"Functional Group Hall gate '{gateName}' needs a " +
                "solid collider and a sprite renderer.");
        }

        LevelGate levelGate = GetOrAddComponent<LevelGate>(gate);
        SerializedObject serialized = new SerializedObject(levelGate);
        serialized.Update();
        serialized.FindProperty("requiredLevelId").stringValue =
            requiredLevelId;
        serialized.FindProperty("doorCollider").objectReferenceValue =
            barrier;
        serialized.FindProperty("doorSprite").objectReferenceValue = sprite;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(levelGate);
    }

    private static void ConfigureHallStartupManagers(Scene hall)
    {
        int entranceManagers = 0;

        foreach (GameObject root in hall.GetRootGameObjects())
        {
            foreach (LevelManager manager in
                root.GetComponentsInChildren<LevelManager>(true))
            {
                bool isEntrance = manager.GetLevelId() == "room2_level0";
                manager.ConfigureStartInitialization(isEntrance);
                EditorUtility.SetDirty(manager);
                if (isEntrance)
                {
                    entranceManagers++;
                }
            }
        }

        if (entranceManagers != 1)
        {
            throw new InvalidOperationException(
                "Functional Group Hall requires exactly one room2_level0 " +
                "LevelManager to initialize at scene load.");
        }
    }

    private static void ConfigureRoute(
        Transform routeRoot,
        string routeName,
        string roomId,
        string levelId,
        Vector2 entryPosition,
        Vector2 boundsCenter,
        Vector2 boundsSize,
        Vector2[] waypointPositions)
    {
        Transform routeTransform = GetOrCreateChild(routeRoot, routeName);
        routeTransform.localPosition = Vector3.zero;
        routeTransform.localRotation = Quaternion.identity;
        routeTransform.localScale = Vector3.one;

        Transform entry = GetOrCreateChild(routeTransform, "CompanionEntry");
        entry.position = entryPosition;

        Transform boundsTransform = GetOrCreateChild(
            routeTransform, "RoamingBounds");
        boundsTransform.position = boundsCenter;
        BoxCollider2D bounds = GetOrAddComponent<BoxCollider2D>(
            boundsTransform.gameObject);
        bounds.isTrigger = true;
        bounds.size = boundsSize;
        bounds.offset = Vector2.zero;

        var waypoints = new Transform[waypointPositions.Length];
        for (int index = 0; index < waypointPositions.Length; index++)
        {
            Transform waypoint = GetOrCreateChild(
                routeTransform, $"Waypoint_{index + 1}");
            waypoint.position = waypointPositions[index];
            waypoints[index] = waypoint;
        }

        FellowLabmateRoute2D route =
            GetOrAddComponent<FellowLabmateRoute2D>(
                routeTransform.gameObject);
        route.Configure(roomId, levelId, entry, bounds, waypoints);
        EditorUtility.SetDirty(route);
    }

    private static void ValidateRoutes(params Scene[] scenes)
    {
        foreach (Scene scene in scenes)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (FellowLabmateRoute2D route in
                    root.GetComponentsInChildren<FellowLabmateRoute2D>(true))
                {
                    if (!route.Validate(out string message))
                    {
                        throw new InvalidOperationException(
                            $"Invalid route '{route.name}': {message}");
                    }
                }
            }
        }
    }

    private static void SetMistakeSource(
        Scene scene,
        string objectName,
        string sourceId)
    {
        GameObject target = FindGameObject(scene, objectName);
        GenericSampleAnalyzer analyzer =
            target != null ? target.GetComponent<GenericSampleAnalyzer>() : null;
        if (analyzer == null)
        {
            throw new InvalidOperationException(
                $"{scene.name} requires analyzer '{objectName}'.");
        }

        SerializedObject serialized = new SerializedObject(analyzer);
        serialized.Update();
        serialized.FindProperty("mistakeSourceId").stringValue = sourceId;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(analyzer);
    }

    private static void ConfigureBody(
        Transform npc,
        Color color,
        Sprite squareSprite,
        Material squareMaterial)
    {
        Transform body = GetOrCreateChild(npc, "Body_Box");
        body.localPosition = Vector3.zero;
        body.localRotation = Quaternion.identity;
        body.localScale = Vector3.one;

        SpriteRenderer renderer = GetOrAddComponent<SpriteRenderer>(
            body.gameObject);
        ConfigureBoxRenderer(
            renderer, body, Vector2.one, squareSprite, squareMaterial);
        renderer.color = color;
        renderer.sortingOrder = 5;
    }

    private static GameObject ConfigureInteractionIndicator(
        Transform npc,
        Sprite squareSprite,
        Material squareMaterial)
    {
        Transform indicator = GetOrCreateChild(
            npc, "Interaction_Indicator");
        indicator.localPosition = new Vector3(0f, 1.25f, 0f);
        indicator.localRotation = Quaternion.identity;
        indicator.localScale = Vector3.one;

        Transform box = GetOrCreateChild(indicator, "Indicator_Box");
        box.localPosition = Vector3.zero;
        SpriteRenderer renderer = GetOrAddComponent<SpriteRenderer>(
            box.gameObject);
        ConfigureBoxRenderer(
            renderer,
            box,
            new Vector2(0.55f, 0.55f),
            squareSprite,
            squareMaterial);
        renderer.color = new Color(0.2f, 0.82f, 1f);
        renderer.sortingOrder = 7;

        ConfigureLabel(
            indicator,
            "Indicator_Text",
            "E",
            Vector3.zero,
            2.2f,
            new Color(0.04f, 0.12f, 0.16f),
            8,
            new Vector2(0.6f, 0.6f));
        indicator.gameObject.SetActive(false);
        return indicator.gameObject;
    }

    private static void ConfigureLabel(
        Transform parent,
        string name,
        string text,
        Vector3 localPosition,
        float fontSize,
        Color color,
        int sortingOrder,
        Vector2 size)
    {
        Transform labelTransform = GetOrCreateRectTransformChild(parent, name);
        labelTransform.localPosition = localPosition;
        labelTransform.localRotation = Quaternion.identity;
        labelTransform.localScale = Vector3.one;

        TextMeshPro label = GetOrAddComponent<TextMeshPro>(
            labelTransform.gameObject);
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.rectTransform.sizeDelta = size;
        if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }

        MeshRenderer meshRenderer = label.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.sortingOrder = sortingOrder;
        }
    }

    private static void ConfigureBoxRenderer(
        SpriteRenderer renderer,
        Transform rendererTransform,
        Vector2 worldSize,
        Sprite sprite,
        Material material)
    {
        Vector2 spriteSize = sprite.bounds.size;
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            throw new InvalidOperationException(
                "The placeholder square sprite has invalid bounds.");
        }

        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.drawMode = SpriteDrawMode.Simple;
        rendererTransform.localScale = new Vector3(
            worldSize.x / spriteSize.x,
            worldSize.y / spriteSize.y,
            1f);
    }

    private static Scene GetOrOpenScene(
        string path,
        List<Scene> openedScenes)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        if (scene.IsValid() && scene.isLoaded)
        {
            return scene;
        }

        scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        openedScenes.Add(scene);
        return scene;
    }

    private static void EnsureScenesAreClean(params Scene[] scenes)
    {
        foreach (Scene scene in scenes)
        {
            if (scene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Scene '{scene.name}' has unsaved changes. Save or " +
                    "revert them before applying the Stage 2 setup.");
            }
        }
    }

    private static Transform GetOrCreateSceneRoot(Scene scene, string name)
    {
        GameObject existing = FindGameObject(scene, name);
        if (existing != null)
        {
            return existing.transform;
        }

        var root = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(root, $"Create {name}");
        SceneManager.MoveGameObjectToScene(root, scene);
        return root.transform;
    }

    private static GameObject FindGameObject(Scene scene, string name)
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

    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
        {
            return child;
        }

        var childObject = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(childObject, $"Create {name}");
        Undo.SetTransformParent(
            childObject.transform, parent, $"Parent {name}");
        childObject.transform.localPosition = Vector3.zero;
        return childObject.transform;
    }

    private static Transform GetOrCreateRectTransformChild(
        Transform parent,
        string name)
    {
        Transform child = parent.Find(name);
        if (child != null)
        {
            return child;
        }

        var childObject = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(childObject, $"Create {name}");
        Undo.SetTransformParent(
            childObject.transform, parent, $"Parent {name}");
        childObject.transform.localPosition = Vector3.zero;
        return childObject.transform;
    }

    private static T GetOrAddComponent<T>(GameObject target)
        where T : Component
    {
        T component = target.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(target);
    }
}
