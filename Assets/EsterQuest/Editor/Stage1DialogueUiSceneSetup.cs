using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

internal static class Stage1DialogueUiSceneSetup
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Bootstrap.unity";
    private const string MenuPath =
        "Tools/EsterQuest/Stage 1/Apply Dialogue Placeholder UI";
    private const string DialogueFramePath =
        "Assets/EsterQuest/OwnAssets/DialogueUI/dialogueFrame.png";
    private const string PortraitFramePath =
        "Assets/EsterQuest/OwnAssets/DialogueUI/portraitFrame.png";
    private static readonly Color BorderColor =
        new Color(0.08f, 0.10f, 0.12f, 1f);
    private static readonly Color InteriorColor =
        new Color(214f / 255f, 201f / 255f, 166f / 255f, 1f);
    private static readonly Color TextColor =
        new Color(0.10f, 0.14f, 0.17f, 1f);

    [MenuItem(MenuPath)]
    private static void Apply()
    {
        Scene activeBefore = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedBySetup = !scene.IsValid() || !scene.isLoaded;

        try
        {
            if (openedBySetup)
            {
                scene = EditorSceneManager.OpenScene(
                    ScenePath, OpenSceneMode.Additive);
            }

            if (scene.isDirty)
            {
                throw new InvalidOperationException(
                    "Bootstrap has unsaved changes. Save them before " +
                    "applying the dialogue placeholder UI.");
            }

            Configure(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Stage 1 dialogue placeholder UI applied to Bootstrap.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
        }
        finally
        {
            if (openedBySetup && scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            if (activeBefore.IsValid() && activeBefore.isLoaded)
            {
                SceneManager.SetActiveScene(activeBefore);
            }
        }
    }

    [MenuItem(MenuPath, true)]
    private static bool CanApply()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static void Configure(Scene scene)
    {
        GameObject gameUi = Find(scene, "GameUI");
        GameObject player = Find(scene, "Player");
        GameObject interactionUi = Find(scene, "InteractionUI");
        if (gameUi == null || player == null || interactionUi == null)
        {
            throw new InvalidOperationException(
                "Bootstrap is missing GameUI, Player, or InteractionUI.");
        }

        RectTransform root = GetOrCreateRectChild(
            gameUi.transform, "DialogueRoot");
        root.gameObject.SetActive(true);
        SetRect(root, Vector2.zero, new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 8f),
            new Vector2(-32f, 78f));

        GameObject conversationObject = Find(scene, "DialogueBox");
        GameObject storyTextObject = Find(scene, "DialogueText");
        if (conversationObject == null || storyTextObject == null)
        {
            throw new InvalidOperationException(
                "Bootstrap is missing DialogueBox or DialogueText.");
        }

        RectTransform conversation =
            conversationObject.GetComponent<RectTransform>();
        TextMeshProUGUI storyText =
            storyTextObject.GetComponent<TextMeshProUGUI>();
        if (conversation == null || storyText == null)
        {
            throw new InvalidOperationException(
                "The existing dialogue box or text has the wrong component.");
        }

        DialogueBoxUI oldController =
            conversationObject.GetComponent<DialogueBoxUI>();
        Undo.SetTransformParent(
            conversation, root, "Parent fixed conversation box");
        SetRect(conversation, Vector2.zero, new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(37f, 0f),
            new Vector2(-74f, 78f));
        ConfigureFrameImage(conversationObject, DialogueFramePath,
            Image.Type.Sliced, 2f);

        RectTransform conversationInterior =
            GetOrCreateImageChild(conversation, "DialogueInterior",
                InteriorColor);
        SetStretch(conversationInterior,
            new Vector2(5f, 5f), new Vector2(-5f, -5f));
        conversationInterior.SetAsFirstSibling();

        RectTransform portrait =
            GetOrCreateImageChild(root, "PortraitBox", BorderColor);
        SetRect(portrait, Vector2.zero, Vector2.zero, Vector2.zero,
            Vector2.zero, new Vector2(68f, 68f));
        ConfigureFrameImage(portrait.gameObject, PortraitFramePath,
            Image.Type.Simple);
        portrait.SetAsFirstSibling();

        RectTransform portraitInterior =
            GetOrCreateImageChild(
                portrait, "PortraitInterior", Color.white);
        SetStretch(portraitInterior,
            new Vector2(5.5f, 5.5f), new Vector2(-5.5f, -5.5f));
        RectTransform portraitName =
            GetOrCreateTextChild(portraitInterior, "Speaker_Name");
        SetStretch(portraitName,
            new Vector2(4f, 4f), new Vector2(-4f, -4f));
        TextMeshProUGUI speakerLabel =
            portraitName.GetComponent<TextMeshProUGUI>();
        ConfigureText(speakerLabel, storyText, 10f,
            TextAlignmentOptions.Center, "Portrait placeholder");
        speakerLabel.enableAutoSizing = true;
        speakerLabel.fontSizeMin = 8f;
        speakerLabel.fontSizeMax = 10f;
        speakerLabel.color = TextColor;

        RectTransform viewport =
            GetOrCreateRectChild(conversation, "DialogueViewport");
        SetStretch(viewport,
            new Vector2(10f, 17f), new Vector2(-10f, -5f));
        if (viewport.GetComponent<RectMask2D>() == null)
        {
            Undo.AddComponent<RectMask2D>(viewport.gameObject);
        }

        Undo.SetTransformParent(
            storyText.rectTransform, viewport,
            "Parent dialogue text in clipped viewport");
        SetRect(storyText.rectTransform,
            new Vector2(0f, 1f), Vector2.one,
            new Vector2(0.5f, 1f), Vector2.zero,
            new Vector2(-4f, 14f));
        ConfigureText(storyText, storyText, 12f,
            TextAlignmentOptions.TopLeft, storyText.text);
        storyText.overflowMode = TextOverflowModes.Overflow;
        storyText.color = TextColor;

        RectTransform hint =
            GetOrCreateTextChild(conversation, "KeyHint");
        SetRect(hint, Vector2.zero, new Vector2(1f, 0f),
            new Vector2(0.5f, 0f), new Vector2(0f, 5f),
            new Vector2(-24f, 11f));
        TextMeshProUGUI hintLabel =
            hint.GetComponent<TextMeshProUGUI>();
        ConfigureText(hintLabel, storyText, 9f,
            TextAlignmentOptions.MidlineLeft, "Press E to close");
        hintLabel.enableAutoSizing = true;
        hintLabel.fontSizeMin = 8f;
        hintLabel.fontSizeMax = 9f;
        hintLabel.color = TextColor;

        GameObject objectiveObject = Find(scene, "ObjectivePanel");
        GameObject objectiveTextObject = Find(scene, "ObjectiveText");
        if (objectiveObject != null && objectiveTextObject != null)
        {
            RectTransform objectiveRect =
                objectiveObject.GetComponent<RectTransform>();
            TextMeshProUGUI objectiveLabel =
                objectiveTextObject.GetComponent<TextMeshProUGUI>();
            if (objectiveRect != null && objectiveLabel != null)
            {
                SetRect(objectiveRect, new Vector2(0f, 1f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(12f, -12f), new Vector2(272f, 48f));
                SetStretch(objectiveLabel.rectTransform,
                    new Vector2(10f, 8f), new Vector2(-10f, -8f));
                Undo.RecordObject(objectiveLabel, "Compact objective text");
                objectiveLabel.fontSize = 13f;
                objectiveLabel.enableAutoSizing = true;
                objectiveLabel.fontSizeMin = 10f;
                objectiveLabel.fontSizeMax = 13f;
                objectiveLabel.overflowMode = TextOverflowModes.Ellipsis;
            }
        }

        DialogueBoxUI controller =
            root.GetComponent<DialogueBoxUI>();
        if (controller == null)
        {
            controller = Undo.AddComponent<DialogueBoxUI>(
                root.gameObject);
        }

        SerializedObject serialized = new SerializedObject(controller);
        serialized.Update();
        serialized.FindProperty("dialoguePanel").objectReferenceValue =
            conversationObject;
        serialized.FindProperty("dialogueText").objectReferenceValue =
            storyText;
        serialized.FindProperty("portraitPanel").objectReferenceValue =
            portrait.gameObject;
        serialized.FindProperty("portraitLabel").objectReferenceValue =
            speakerLabel;
        serialized.FindProperty("dialogueViewport").objectReferenceValue =
            viewport;
        serialized.FindProperty("dialogueHint").objectReferenceValue =
            hintLabel;
        SetPortrait(serialized, "playerPortrait", "mcNeutral.png");
        SetPortrait(serialized, "playerThinkingPortrait", "mcThinking.png");
        SetPortrait(serialized, "playerHappyPortrait", "mcHappy.png");
        SetPortrait(serialized, "mentorPortrait", "mentorNeutral.png");
        SetPortrait(serialized, "mentorThinkingPortrait", "mentorThinking.png");
        SetPortrait(serialized, "mentorHappyPortrait", "mentorHappy.png");
        SetPortrait(serialized, "labmatePortrait", "labmateNeutral.png");
        SetPortrait(serialized, "labmateThinkingPortrait", "labmateThinking.png");
        SetPortrait(serialized, "labmateHappyPortrait", "labmateHappy.png");
        SetPortrait(serialized, "seniorChemistAPortrait",
            "seniorChemistANeutral.png.png");
        SetPortrait(serialized, "seniorChemistAHappyPortrait",
            "seniorChemistAHappy.png");
        SetPortrait(serialized, "seniorChemistBPortrait",
            "seniorChemistBNeutral.png");
        SetPortrait(serialized, "seniorChemistBHappyPortrait",
            "seniorChemistBHappy.png");
        SetPortrait(serialized, "seniorChemistCPortrait",
            "seniorChemistCNeutral.png");
        SetPortrait(serialized, "seniorChemistCHappyPortrait",
            "seniorChemistCHappy.png");
        serialized.FindProperty("playerController").objectReferenceValue =
            player.GetComponent<PlayerController>();
        serialized.FindProperty("playerInteractor").objectReferenceValue =
            player.GetComponentInChildren<PlayerInteractor2D>(true);
        serialized.FindProperty("interactionUI").objectReferenceValue =
            interactionUi.GetComponent<InteractionUI>();
        serialized.ApplyModifiedProperties();

        if (oldController != null && oldController != controller)
        {
            Undo.DestroyObjectImmediate(oldController);
        }

        portrait.gameObject.SetActive(false);
        conversationObject.SetActive(false);
        EditorUtility.SetDirty(controller);
    }

    private static GameObject Find(Scene scene, string name)
    {
        foreach (GameObject sceneRoot in scene.GetRootGameObjects())
        {
            foreach (Transform child in
                sceneRoot.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child.gameObject;
                }
            }
        }

        return null;
    }

    private static RectTransform GetOrCreateRectChild(
        Transform parent, string name)
    {
        Transform existing = parent.Find(name);
        if (existing != null)
        {
            RectTransform rect = existing as RectTransform;
            if (rect == null)
            {
                throw new InvalidOperationException(
                    $"{name} exists but is not a RectTransform.");
            }
            return rect;
        }

        GameObject created = new GameObject(
            name, typeof(RectTransform));
        created.layer = 5;
        Undo.RegisterCreatedObjectUndo(created, $"Create {name}");
        Undo.SetTransformParent(
            created.transform, parent, $"Parent {name}");
        return created.GetComponent<RectTransform>();
    }

    private static RectTransform GetOrCreateImageChild(
        Transform parent, string name, Color color)
    {
        RectTransform rect = GetOrCreateRectChild(parent, name);
        if (rect.GetComponent<CanvasRenderer>() == null)
        {
            Undo.AddComponent<CanvasRenderer>(rect.gameObject);
        }
        if (rect.GetComponent<Image>() == null)
        {
            Undo.AddComponent<Image>(rect.gameObject);
        }
        ConfigureImage(rect.gameObject, color);
        return rect;
    }

    private static RectTransform GetOrCreateTextChild(
        Transform parent, string name)
    {
        RectTransform rect = GetOrCreateRectChild(parent, name);
        if (rect.GetComponent<CanvasRenderer>() == null)
        {
            Undo.AddComponent<CanvasRenderer>(rect.gameObject);
        }
        if (rect.GetComponent<TextMeshProUGUI>() == null)
        {
            Undo.AddComponent<TextMeshProUGUI>(rect.gameObject);
        }
        return rect;
    }

    private static void ConfigureImage(GameObject target, Color color)
    {
        Image image = target.GetComponent<Image>();
        if (image == null)
        {
            throw new InvalidOperationException(
                $"{target.name} is missing its Image component.");
        }

        Undo.RecordObject(image, $"Configure {target.name} placeholder");
        image.sprite = null;
        image.type = Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
    }

    private static void ConfigureFrameImage(
        GameObject target, string assetPath, Image.Type type,
        float pixelsPerUnitMultiplier = 1f)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        if (sprite == null)
            throw new InvalidOperationException(
                $"Dialogue frame art is missing: {assetPath}");

        Image image = target.GetComponent<Image>();
        if (image == null)
            throw new InvalidOperationException(
                $"{target.name} is missing its Image component.");

        Undo.RecordObject(image, $"Set {target.name} frame art");
        image.sprite = sprite;
        image.type = type;
        image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
        image.color = Color.white;
        image.raycastTarget = false;
    }

    private static void ConfigureText(
        TextMeshProUGUI target, TMP_Text fontSource,
        float fontSize, TextAlignmentOptions alignment,
        string content)
    {
        Undo.RecordObject(target, $"Configure {target.name} text");
        target.font = fontSource.font;
        target.fontSize = fontSize;
        target.enableAutoSizing = false;
        target.alignment = alignment;
        target.text = content;
        target.raycastTarget = false;
    }

    private static void SetPortrait(
        SerializedObject controller, string propertyName, string fileName)
    {
        string path = "Assets/EsterQuest/OwnAssets/Portraits/" + fileName;
        Sprite portrait = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (portrait == null)
            throw new InvalidOperationException(
                $"Dialogue portrait is missing: {path}");
        controller.FindProperty(propertyName).objectReferenceValue = portrait;
    }

    private static void SetRect(
        RectTransform rect, Vector2 min, Vector2 max,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        Undo.RecordObject(rect, $"Set {rect.name} layout");
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static void SetStretch(
        RectTransform rect, Vector2 min, Vector2 max)
    {
        Undo.RecordObject(rect, $"Stretch {rect.name}");
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = min;
        rect.offsetMax = max;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }
}
