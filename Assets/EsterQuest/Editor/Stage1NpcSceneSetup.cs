using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Stage1NpcSceneSetup
{
    private const string BootstrapScenePath =
        "Assets/EsterQuest/Scenes/Bootstrap.unity";
    private const string IntroductionHubScenePath =
        "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity";
    private const string FunctionalGroupHallScenePath =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";
    private const string StoryJsonPath =
        "Assets/EsterQuest/Dialogue/Ink/EsterQuestDialogue.json";
    private const string PlaceholderRootName = "Stage1_NPC_Placeholders";

    [MenuItem("Tools/EsterQuest/Stage 1/Apply NPC Placeholder Setup")]
    public static void ApplyNpcPlaceholderSetup()
    {
        Scene previouslyActiveScene = SceneManager.GetActiveScene();
        List<Scene> scenesOpenedBySetup = new List<Scene>();

        try
        {
            Scene bootstrap = GetOrOpenScene(
                BootstrapScenePath,
                scenesOpenedBySetup
            );
            Scene introductionHub = GetOrOpenScene(
                IntroductionHubScenePath,
                scenesOpenedBySetup
            );
            Scene functionalGroupHall = GetOrOpenScene(
                FunctionalGroupHallScenePath,
                scenesOpenedBySetup
            );

            EnsureScenesAreClean(
                bootstrap,
                introductionHub,
                functionalGroupHall
            );

            GameObject sampleCrate = FindGameObject(
                introductionHub, "SampleCrate_Alcohol");
            SpriteRenderer sampleSquare = sampleCrate != null
                ? sampleCrate.GetComponent<SpriteRenderer>()
                : null;
            if (sampleSquare == null || sampleSquare.sprite == null ||
                sampleSquare.sharedMaterial == null ||
                sampleSquare.sprite.bounds.size.x <= 0f ||
                sampleSquare.sprite.bounds.size.y <= 0f)
            {
                throw new InvalidOperationException(
                    "Introduction Hub sample crate has no usable square sprite."
                );
            }

            ConfigureBootstrap(bootstrap);
            ConfigureIntroductionHub(
                introductionHub,
                sampleSquare.sprite,
                sampleSquare.sharedMaterial);
            ConfigureFunctionalGroupHall(
                functionalGroupHall,
                sampleSquare.sprite,
                sampleSquare.sharedMaterial);

            NpcSpriteArtSetup.ApplyScene(bootstrap);
            NpcSpriteArtSetup.ApplyScene(introductionHub);
            NpcSpriteArtSetup.ApplyScene(functionalGroupHall);

            EditorSceneManager.SaveScene(bootstrap);
            EditorSceneManager.SaveScene(introductionHub);
            EditorSceneManager.SaveScene(functionalGroupHall);
            AssetDatabase.SaveAssets();

            Debug.Log(
                "Stage 1 NPC setup complete: Ink controller, three senior " +
                "chemists, and both mentor placeholders were configured."
            );
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
        finally
        {
            for (int index = scenesOpenedBySetup.Count - 1; index >= 0; index--)
            {
                Scene openedScene = scenesOpenedBySetup[index];

                if (openedScene.IsValid() && openedScene.isLoaded)
                {
                    EditorSceneManager.CloseScene(openedScene, true);
                }
            }

            if (previouslyActiveScene.IsValid() &&
                previouslyActiveScene.isLoaded)
            {
                SceneManager.SetActiveScene(previouslyActiveScene);
            }
        }
    }

    [MenuItem(
        "Tools/EsterQuest/Stage 1/Apply NPC Placeholder Setup",
        true
    )]
    private static bool CanApplyNpcPlaceholderSetup()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static Scene GetOrOpenScene(
        string scenePath,
        List<Scene> scenesOpenedBySetup
    )
    {
        Scene scene = SceneManager.GetSceneByPath(scenePath);

        if (scene.IsValid() && scene.isLoaded)
        {
            return scene;
        }

        scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        scenesOpenedBySetup.Add(scene);
        return scene;
    }

    private static void EnsureScenesAreClean(params Scene[] scenes)
    {
        foreach (Scene scene in scenes)
        {
            if (scene.isDirty)
            {
                throw new InvalidOperationException(
                    $"Scene '{scene.name}' has unsaved changes. Save or revert " +
                    "those changes before applying the Stage 1 NPC setup."
                );
            }
        }
    }

    private static void ConfigureBootstrap(Scene scene)
    {
        TextAsset storyJson =
            AssetDatabase.LoadAssetAtPath<TextAsset>(StoryJsonPath);

        if (storyJson == null)
        {
            throw new InvalidOperationException(
                $"Compiled Ink story was not found at '{StoryJsonPath}'."
            );
        }

        GameObject gameManagers = FindGameObject(scene, "GameManagers");

        if (gameManagers == null)
        {
            throw new InvalidOperationException(
                "Bootstrap scene does not contain GameManagers."
            );
        }

        InkDialogueController controller =
            GetOrAddComponent<InkDialogueController>(gameManagers);
        SerializedObject serializedController =
            new SerializedObject(controller);
        serializedController.Update();
        serializedController.FindProperty("inkJsonAsset").objectReferenceValue =
            storyJson;
        serializedController.ApplyModifiedProperties();

        EditorUtility.SetDirty(controller);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void ConfigureIntroductionHub(
        Scene scene, Sprite squareSprite, Material squareMaterial)
    {
        LevelManager levelManager = FindLevelManager(scene, "room1_level1");
        Transform placeholderRoot = GetOrCreateChild(
            levelManager.transform,
            PlaceholderRootName
        );

        ConfigureNpc(
            placeholderRoot,
            "Mentor_Introduction_Placeholder",
            "Mentor",
            "Introduction Guide",
            "mentor_intro",
            new Vector3(39.5f, -4f, 0f),
            new Color(0.95f, 0.65f, 0.18f),
            squareSprite,
            squareMaterial,
            true,
            "room1_level1",
            "mentor_intro_once"
        );

        GameObject roamingChemist = ConfigureNpc(
            placeholderRoot,
            "SeniorChemist_A_Placeholder",
            "Senior Chemist A",
            "Walking through the hub",
            "senior_chemist_a",
            new Vector3(34f, -3.5f, 0f),
            new Color(0.76f, 0.22f, 0.25f),
            squareSprite,
            squareMaterial
        );

        Transform leftWaypoint = GetOrCreateWaypoint(
            placeholderRoot,
            "SeniorChemist_A_Waypoint_Left",
            new Vector3(28f, -3.5f, 0f)
        );
        Transform rightWaypoint = GetOrCreateWaypoint(
            placeholderRoot,
            "SeniorChemist_A_Waypoint_Right",
            new Vector3(36f, -3.5f, 0f)
        );
        NpcPatrol2D patrol = GetOrAddComponent<NpcPatrol2D>(roamingChemist);
        Undo.RecordObject(patrol, "Configure senior chemist patrol");
        patrol.Configure(new[] { leftWaypoint, rightWaypoint }, 1.2f);
        EditorUtility.SetDirty(patrol);

        GameObject chemistB = ConfigureNpc(
            placeholderRoot,
            "SeniorChemist_B_Placeholder",
            "Senior Chemist B",
            "At the chemical table",
            "senior_chemist_b",
            new Vector3(26.61f, 7.05f, 0f),
            new Color(0.28f, 0.68f, 0.24f),
            squareSprite,
            squareMaterial
        );
        ConfigureIdleFacing(chemistB, NpcSpriteAnimator2D.Direction.Down);

        SpriteRenderer table = FindGameObject(scene, "ChemicalTableTop")
            ?.GetComponent<SpriteRenderer>();
        if (table != null)
        {
            SpriteRenderer body = chemistB.transform.Find("Body_Box")
                .GetComponent<SpriteRenderer>();
            Undo.RecordObject(body, "Layer Senior Chemist B behind the chemical table");
            body.sortingOrder = table.sortingOrder - 1;

            Transform label = chemistB.transform.Find("NPC_Label");
            Undo.RecordObject(label, "Position label below the chemical table");
            label.localPosition = new Vector3(0f, -2.75f, 0f);
        }

        ConfigureNpc(
            placeholderRoot,
            "SeniorChemist_C_Placeholder",
            "Senior Chemist C",
            "At the lesson table",
            "senior_chemist_c",
            new Vector3(22.7f, -1.35f, 0f),
            new Color(0.28f, 0.48f, 0.82f),
            squareSprite,
            squareMaterial
        );

        GameObject chemistD = ConfigureNpc(
            placeholderRoot,
            "SeniorChemist_D_Placeholder",
            "Senior Chemist D",
            "Checking sample records",
            "senior_chemist_d",
            new Vector3(16.5f, 3.45f, 0f),
            new Color(0.55f, 0.38f, 0.73f),
            squareSprite,
            squareMaterial
        );
        ConfigureIdleFacing(chemistD, NpcSpriteAnimator2D.Direction.Up);

        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void ConfigureIdleFacing(GameObject npc,
        NpcSpriteAnimator2D.Direction direction)
    {
        NpcSpriteAnimator2D animator = GetOrAddComponent<NpcSpriteAnimator2D>(npc);
        Undo.RecordObject(animator, "Set NPC idle facing");
        animator.ConfigureIdleFacing(direction);
    }

    private static void ConfigureFunctionalGroupHall(
        Scene scene, Sprite squareSprite, Material squareMaterial)
    {
        LevelManager levelManager = FindLevelManager(scene, "room2_level3");
        LevelManager arrivalManager = FindLevelManager(scene, "room2_level0");
        Transform arrivalPlaceholders = GetOrCreateChild(
            arrivalManager.transform, PlaceholderRootName);
        GameObject chemistA = ConfigureNpc(
            arrivalPlaceholders,
            "SeniorChemist_A_Room2_Placeholder",
            "Senior Chemist A",
            "Functional Group Hall guide",
            "senior_chemist_a_room2_arrival",
            new Vector3(46f, 22f, 0f),
            new Color(0.76f, 0.22f, 0.25f),
            squareSprite,
            squareMaterial,
            true,
            "room2_level0",
            "senior_chemist_a_room2_arrival_once"
        );
        Transform route = GetOrCreateChild(
            arrivalPlaceholders, "SeniorChemist_A_Room2_Route");
        Transform entrance = GetOrCreateWaypoint(route,
            "EntranceStand", new Vector3(46f, 22f, 0f));
        Transform first = GetOrCreateWaypoint(route,
            "FirstBayStand", new Vector3(26f, 27f, 0f));
        Transform second = GetOrCreateWaypoint(route,
            "SecondBayStand", new Vector3(28f, 39.5f, 0f));
        Transform[] toFirst = {
            GetOrCreateWaypoint(route, "First_Approach",
                new Vector3(46f, 24.75f, 0f)),
            GetOrCreateWaypoint(route, "First_EntryRight",
                new Vector3(36f, 24.75f, 0f)),
            GetOrCreateWaypoint(route, "First_EntryLeft",
                new Vector3(33f, 24.75f, 0f)),
            first
        };
        Transform[] toSecond = {
            GetOrCreateWaypoint(route, "Second_DividerSouth",
                new Vector3(26f, 30.5f, 0f)),
            GetOrCreateWaypoint(route, "Second_DividerNorth",
                new Vector3(26f, 34.5f, 0f)),
            GetOrCreateWaypoint(route, "Second_Approach",
                new Vector3(29.5f, 34.5f, 0f)),
            GetOrCreateWaypoint(route, "Second_TableSouth",
                new Vector3(29.5f, 39.5f, 0f)),
            second
        };
        Room2ChemistADirector2D director =
            GetOrAddComponent<Room2ChemistADirector2D>(chemistA);
        director.Configure(chemistA.GetComponent<NpcInkInteractable>(),
            entrance, first, second, toFirst, toSecond);
        EditorUtility.SetDirty(director);
        Transform placeholderRoot = GetOrCreateChild(
            levelManager.transform,
            PlaceholderRootName
        );

        ConfigureNpc(
            placeholderRoot,
            "Mentor_FunctionalGroupFinal_Placeholder",
            "Mentor",
            "Final Challenge Guide",
            "mentor_functional_group_final",
            new Vector3(35.5f, 46.5f, 0f),
            new Color(0.95f, 0.65f, 0.18f),
            squareSprite,
            squareMaterial,
            true,
            "room2_level3",
            "mentor_room2_final_once"
        );

        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static GameObject ConfigureNpc(
        Transform parent,
        string objectName,
        string displayName,
        string roleLabel,
        string inkKnot,
        Vector3 worldPosition,
        Color bodyColor,
        Sprite squareSprite,
        Material squareMaterial,
        bool autoStart = false,
        string autoStartLevelId = "",
        string automaticDialogueKey = ""
    )
    {
        Transform npcTransform = GetOrCreateChild(parent, objectName);
        GameObject npc = npcTransform.gameObject;

        Undo.RecordObject(npcTransform, "Position NPC placeholder");
        npcTransform.position = worldPosition;
        npcTransform.rotation = Quaternion.identity;
        npcTransform.localScale = Vector3.one;
        npc.layer = 0;

        ConfigureBody(
            npcTransform, bodyColor, squareSprite, squareMaterial);
        ConfigureLabel(
            npcTransform,
            "NPC_Label",
            $"{displayName}\n{roleLabel}",
            new Vector3(0f, -1.35f, 0f),
            2.2f,
            new Color(0.12f, 0.18f, 0.22f),
            6
        );

        GameObject interactionIndicator = ConfigureInteractionIndicator(
            npcTransform, squareSprite, squareMaterial);

        BoxCollider2D solidCollider =
            GetOrAddComponent<BoxCollider2D>(npc);
        Undo.RecordObject(solidCollider, "Configure solid NPC hitbox");
        solidCollider.isTrigger = false;
        solidCollider.size = Vector2.one;
        solidCollider.offset = Vector2.zero;

        Transform interactionZone = GetOrCreateChild(
            npcTransform,
            "Interaction_Zone"
        );
        interactionZone.localPosition = Vector3.zero;
        interactionZone.localRotation = Quaternion.identity;
        interactionZone.localScale = Vector3.one;

        BoxCollider2D interactionCollider =
            GetOrAddComponent<BoxCollider2D>(interactionZone.gameObject);
        Undo.RecordObject(interactionCollider, "Configure NPC talk range");
        interactionCollider.isTrigger = true;
        interactionCollider.size = new Vector2(2.05f, 2.25f);
        interactionCollider.offset = Vector2.zero;

        Rigidbody2D body = GetOrAddComponent<Rigidbody2D>(npc);
        Undo.RecordObject(body, "Configure NPC rigidbody");
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        NpcInkInteractable interactable =
            GetOrAddComponent<NpcInkInteractable>(npc);
        Undo.RecordObject(interactable, "Configure NPC dialogue");
        interactable.Configure(
            displayName,
            inkKnot,
            interactionIndicator,
            autoStart,
            autoStartLevelId,
            automaticDialogueKey
        );

        EditorUtility.SetDirty(npc);
        EditorUtility.SetDirty(interactable);
        return npc;
    }

    private static void ConfigureBody(
        Transform npcTransform, Color bodyColor,
        Sprite squareSprite, Material squareMaterial)
    {
        Transform bodyTransform = GetOrCreateChild(npcTransform, "Body_Box");
        bodyTransform.localPosition = Vector3.zero;
        bodyTransform.localRotation = Quaternion.identity;
        bodyTransform.localScale = Vector3.one;

        SpriteRenderer bodyRenderer =
            GetOrAddComponent<SpriteRenderer>(bodyTransform.gameObject);
        Undo.RecordObject(bodyRenderer, "Configure NPC placeholder body");
        ConfigureBoxRenderer(
            bodyRenderer,
            bodyTransform,
            Vector2.one,
            squareSprite,
            squareMaterial
        );
        bodyRenderer.color = bodyColor;
        bodyRenderer.sortingOrder = 5;
    }

    private static GameObject ConfigureInteractionIndicator(
        Transform npcTransform, Sprite squareSprite, Material squareMaterial)
    {
        Transform indicator = GetOrCreateChild(
            npcTransform,
            "Interaction_Indicator"
        );
        indicator.gameObject.SetActive(true);
        indicator.localPosition = new Vector3(0f, 1.25f, 0f);
        indicator.localRotation = Quaternion.identity;
        indicator.localScale = Vector3.one;

        Transform box = GetOrCreateChild(indicator, "Indicator_Box");
        box.localPosition = Vector3.zero;
        box.localRotation = Quaternion.identity;
        box.localScale = Vector3.one;

        SpriteRenderer boxRenderer =
            GetOrAddComponent<SpriteRenderer>(box.gameObject);
        ConfigureBoxRenderer(
            boxRenderer,
            box,
            new Vector2(0.55f, 0.55f),
            squareSprite,
            squareMaterial
        );
        boxRenderer.color = new Color(0.2f, 0.82f, 1f);
        boxRenderer.sortingOrder = 7;

        ConfigureLabel(
            indicator,
            "Indicator_Text",
            "E",
            Vector3.zero,
            2.2f,
            new Color(0.04f, 0.12f, 0.16f),
            8,
            new Vector2(0.6f, 0.6f)
        );

        indicator.gameObject.SetActive(false);
        return indicator.gameObject;
    }

    private static void ConfigureLabel(
        Transform parent,
        string objectName,
        string content,
        Vector3 localPosition,
        float fontSize,
        Color color,
        int sortingOrder,
        Vector2? size = null
    )
    {
        Transform labelTransform = GetOrCreateRectTransformChild(
            parent,
            objectName
        );
        labelTransform.localPosition = localPosition;
        labelTransform.localRotation = Quaternion.identity;
        labelTransform.localScale = Vector3.one;

        TextMeshPro label = GetOrAddComponent<TextMeshPro>(
            labelTransform.gameObject
        );
        Undo.RecordObject(label, "Configure NPC placeholder label");
        label.text = content;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.richText = true;
        label.rectTransform.sizeDelta = size ?? new Vector2(5f, 1.5f);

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

    private static Transform GetOrCreateWaypoint(
        Transform parent,
        string objectName,
        Vector3 worldPosition
    )
    {
        Transform waypoint = GetOrCreateChild(parent, objectName);
        Undo.RecordObject(waypoint, "Position NPC patrol waypoint");
        waypoint.position = worldPosition;
        waypoint.rotation = Quaternion.identity;
        waypoint.localScale = Vector3.one;
        return waypoint;
    }

    private static LevelManager FindLevelManager(Scene scene, string levelId)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            LevelManager[] levelManagers =
                rootObject.GetComponentsInChildren<LevelManager>(true);

            foreach (LevelManager levelManager in levelManagers)
            {
                if (levelManager.GetLevelId() == levelId)
                {
                    return levelManager;
                }
            }
        }

        throw new InvalidOperationException(
            $"Scene '{scene.name}' has no LevelManager for '{levelId}'."
        );
    }

    private static GameObject FindGameObject(Scene scene, string objectName)
    {
        foreach (GameObject rootObject in scene.GetRootGameObjects())
        {
            Transform[] transforms =
                rootObject.GetComponentsInChildren<Transform>(true);

            foreach (Transform transform in transforms)
            {
                if (transform.name == objectName)
                {
                    return transform.gameObject;
                }
            }
        }

        return null;
    }

    private static Transform GetOrCreateChild(Transform parent, string name)
    {
        Transform existingChild = parent.Find(name);

        if (existingChild != null)
        {
            return existingChild;
        }

        GameObject child = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(child, $"Create {name}");
        Undo.SetTransformParent(child.transform, parent, $"Parent {name}");
        child.transform.localPosition = Vector3.zero;
        return child.transform;
    }

    private static Transform GetOrCreateRectTransformChild(
        Transform parent,
        string name
    )
    {
        Transform existingChild = parent.Find(name);

        if (existingChild != null)
        {
            return existingChild;
        }

        GameObject child = new GameObject(name, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(child, $"Create {name}");
        Undo.SetTransformParent(child.transform, parent, $"Parent {name}");
        child.transform.localPosition = Vector3.zero;
        return child.transform;
    }

    private static T GetOrAddComponent<T>(GameObject gameObject)
        where T : Component
    {
        T component = gameObject.GetComponent<T>();
        return component != null ? component : Undo.AddComponent<T>(gameObject);
    }

    private static void ConfigureBoxRenderer(
        SpriteRenderer renderer,
        Transform rendererTransform,
        Vector2 worldSize,
        Sprite sprite,
        Material material
    )
    {
        Vector2 spriteSize = sprite.bounds.size;

        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
        {
            throw new InvalidOperationException(
                "NPC square sprite has invalid bounds."
            );
        }

        Undo.RecordObject(rendererTransform, "Scale NPC placeholder box");
        renderer.sprite = sprite;
        renderer.sharedMaterial = material;
        renderer.drawMode = SpriteDrawMode.Simple;
        rendererTransform.localScale = new Vector3(
            worldSize.x / spriteSize.x,
            worldSize.y / spriteSize.y,
            1f
        );
    }
}
