#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Attaches Room 2's existing atlas art to the existing puzzle objects.</summary>
public static class Room2AnalyzerArtSetup
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity";
    private const string ArtPath = "Assets/EsterQuest/OwnAssets/RoomDesign/";
    private const string FontPath =
        "Assets/Nytrock/Global Nytrock Font/TMP/GNF.asset";

    private static Dictionary<string, Sprite> sprites;
    private static TMP_FontAsset font;

    [MenuItem("Tools/EsterQuest/Room 2/Apply Analyzer Artwork")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;
        if (openedHere)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException(
                    "Save the open Functional Group Hall scene before applying Room 2 art.");
            ApplyToScene(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save Room 2 analyzer art.");
            Debug.Log("Room 2 standalone analyzers and white pickups saved.");
        }
        finally
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
                EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void ApplyToScene(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            throw new ArgumentException("Open Room 2 before applying art.",
                nameof(scene));
        LoadAssets();

        GameObject first = Find(scene, "Level2-1_GuidedRecognition");
        GameObject second = Find(scene, "Level2-2_GroupComparison");
        GameObject third = Find(scene, "Level2-3_Mastery");

        PutPickup(first, "ethanoic_acid", 2);
        PutPickup(first, "propanone", 3);
        PutPickup(first, "ethanol", 4);

        PutPickup(second, "isopropanol", 7);
        PutPickup(second, "benzoic_acid", 6);
        PutPickup(second, "phenol", 5);
        PutPickup(second, "ethyl_acetate", 9, "CH3COO\nCH2CH3");

        PutPickup(third, "ethyl_acetate", 9, "CH3COO\nCH2CH3");
        PutPickup(third, "methylbenzene", 10);
        PutPickup(third, "propanone", 3);
        PutPickup(third, "isopropanol", 7);
        PutPickup(third, "ethanoic_acid", 2);
        PutPickup(third, "cyclohexane", 9, "C6H12");

        AttachFace(Required<GenericSampleAnalyzer>(first, "AnalyzerTable"),
            1, new[] { Entry("ethanoic_acid", -1, 2, -1),
                       Entry("propanone", -1, -1, 11),
                       Entry("ethanol", -1, -1, 13) });
        AttachFace(Required<GenericSampleAnalyzer>(second,
            "AlcoholAnalyzerTable"), 2,
            new[] { Entry("isopropanol", -1, 3, -1),
                    Entry("benzoic_acid", -1, -1, 7),
                    Entry("phenol", -1, -1, 10),
                    Entry("ethyl_acetate", -1, -1, 14) });
        AttachFace(Required<GenericSampleAnalyzer>(second,
            "CarboxylicAcidAnalyzerTable"), 1,
            new[] { Entry("benzoic_acid", -1, 4, -1),
                    Entry("isopropanol", -1, -1, 6),
                    Entry("phenol", -1, -1, 10),
                    Entry("ethyl_acetate", -1, -1, 14) });

        Room2AnalyzerFace2D.CardEntry[] referenceCards = CombinedCards();
        Room2AnalyzerFace2D arene = AttachFace(
            Required<SampleSubmissionSlot>(third, "AreneSubmissionTable"),
            3, referenceCards);
        Room2AnalyzerFace2D hydroxyl = AttachFace(
            Required<SampleSubmissionSlot>(third, "HydroxylSubmissionTable"),
            5, referenceCards);
        Room2AnalyzerFace2D acid = AttachFace(
            Required<SampleSubmissionSlot>(third,
                "CarboxylicAcidSubmissionTable"), 1, referenceCards);
        CombinedSampleAnalyzer combined = Required<CombinedSampleAnalyzer>(
            third, "SalicylicAcidAnalyzer");
        var (combinedArt, _, _) = PlaceAnalyzerArt(combined, 4);
        RemoveIfPresent(combinedArt, "Status");
        if (combined.TryGetComponent(out Room2AnalyzerFace2D oldFace))
            UnityEngine.Object.DestroyImmediate(oldFace);

        Room2CombinedAnalysisVisual2D state =
            combined.GetComponent<Room2CombinedAnalysisVisual2D>();
        if (state == null)
            state = combined.gameObject.AddComponent<Room2CombinedAnalysisVisual2D>();
        Set(state, "areneSlot", Required<SampleSubmissionSlot>(third,
            "AreneSubmissionTable"));
        Set(state, "hydroxylSlot", Required<SampleSubmissionSlot>(third,
            "HydroxylSubmissionTable"));
        Set(state, "acidSlot", Required<SampleSubmissionSlot>(third,
            "CarboxylicAcidSubmissionTable"));
        Set(state, "areneFace", arene);
        Set(state, "hydroxylFace", hydroxyl);
        Set(state, "acidFace", acid);
        Set(combined, "combinedVisualState", state);
        foreach (SampleSubmissionSlot slot in new[] {
            Required<SampleSubmissionSlot>(third, "AreneSubmissionTable"),
            Required<SampleSubmissionSlot>(third, "HydroxylSubmissionTable"),
            Required<SampleSubmissionSlot>(third,
                "CarboxylicAcidSubmissionTable") })
            Set(slot, "combinedVisualState", state);

        InteractiveTableSceneArt.ApplyAnalyzers(scene);

        ApplyWallHintArt(scene);
    }

    public static void ApplyWallHintArt(Scene scene)
    {
        PutBoard(scene, "ResearchNote_CarboxylicAcid", "ResearchNote_CarboxylicAcid",
            "WallRun_Inner_Wall_Middle5_WestRim", onEastWall: true);
        PutBoard(scene, "ResearchNote_GroupComparison", "ResearchNote_FunctionGroups",
            "WallRun_OuterWestRim");
        PutBoard(scene, "ResearchNote_SalicylicAcid", "ResearchNote_ComplexStructures");
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static Room2AnalyzerFace2D.CardEntry Entry(string id,
        int gray, int green, int red) => new Room2AnalyzerFace2D.CardEntry {
            sampleId = id,
            graySprite = gray < 0 ? null : Get("functionGroupsGray", gray),
            greenSprite = green < 0 ? null : Get("functionGroupsAsset", green),
            redSprite = red < 0 ? null : Get("functionGroupsAsset", red)
        };

    private static Room2AnalyzerFace2D.CardEntry[] CombinedCards()
    {
        Room2AnalyzerFace2D.CardEntry ethanoicAcid =
            Entry("ethanoic_acid", 0, 2, -1);
        ethanoicAcid.redSprite = Get("room2EthanoicAcidRed");
        return new[] {
            ethanoicAcid,
            Entry("propanone", 1, -1, 11),
            Entry("isopropanol", 2, 3, 6),
            Entry("ethyl_acetate", 3, -1, 14),
            Entry("methylbenzene", 4, 9, 12),
            Entry("cyclohexane", 5, -1, 15)
        };
    }

    private static void PutPickup(GameObject bay, string sampleId,
        int spriteIndex, string formula = null)
    {
        MoleculeSample sample = bay.GetComponentsInChildren<MoleculeSample>(true)
            .Single(item => item.SampleId == sampleId);
        Transform art = Child(sample.transform, "Room2PickupArt");
        SetWorldScale(art, 5.5f, 0f);
        SpriteRenderer plaque = Renderer(art, "WhiteFormulaPlaque",
            Get("extraAssets", spriteIndex), 5);
        plaque.color = Color.white;
        if (sample.TryGetComponent(out SpriteRenderer placeholder))
            placeholder.enabled = false;
        Canvas oldLabelCanvas = sample.GetComponentInChildren<Canvas>(true);
        if (oldLabelCanvas != null &&
            oldLabelCanvas.GetComponentsInChildren<TextMeshProUGUI>(true).Length == 1)
            oldLabelCanvas.enabled = false;

        if (!string.IsNullOrEmpty(formula))
            Text(art, "Formula", formula, 0.8f,
                new Vector3(0f, 0f, -0.03f), new Vector2(0.37f, 0.20f),
                new Color(0.13f, 0.12f, 0.15f, 1f), 7);
        else
            RemoveIfPresent(art, "Formula");

        string display = sample.SampleDisplayName;
        if (!string.IsNullOrWhiteSpace(display))
            Text(art, "SampleName", display, 0.75f,
                new Vector3(0f, -0.145f, -0.03f),
                new Vector2(0.65f, 0.10f),
                new Color(0.18f, 0.19f, 0.22f, 1f), 7).enabled = false;
    }

    private static (Transform art, SpriteRenderer frame, SpriteRenderer content)
        PlaceAnalyzerArt(Component station, int nameIndex)
    {
        Transform art = Child(station.transform, "Room2AnalyzerArt");
        SetWorldScale(art, 2.6f / 0.72f, 0f);
        SpriteRenderer frame = Renderer(art, "Frame",
            Get("analyzersTwo", 0), 5);
        SpriteRenderer content = Renderer(art, "Content",
            Get("analyzersTwo", nameIndex), 6);
        content.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        content.transform.localScale = Vector3.one;

        if (station.TryGetComponent(out SpriteRenderer placeholder))
            placeholder.enabled = false;

        return (art, frame, content);
    }

    private static Room2AnalyzerFace2D AttachFace(Component station,
        int nameIndex, Room2AnalyzerFace2D.CardEntry[] cards)
    {
        var (art, frame, content) = PlaceAnalyzerArt(station, nameIndex);
        TMP_Text status = Text(art, "Status", string.Empty, 1.05f,
            new Vector3(0f, 0f, -0.04f), new Vector2(0.64f, 0.40f),
            Color.white, 7);
        Room2AnalyzerFace2D face =
            station.GetComponent<Room2AnalyzerFace2D>();
        if (face == null)
            face = station.gameObject.AddComponent<Room2AnalyzerFace2D>();
        Set(face, "frameRenderer", frame);
        Set(face, "contentRenderer", content);
        Set(face, "statusText", status);
        Set(face, "frameSprite", Get("analyzersTwo", 0));
        Set(face, "nameSprite", Get("analyzersTwo", nameIndex));
        Set(face, "neutralSprite", Get("functionGroupsAsset", 1));
        SetCards(face, cards);
        face.ShowName();

        if (station is GenericSampleAnalyzer analyzer)
            Set(analyzer, "analyzerFace", face);
        if (station is SampleSubmissionSlot slot)
            Set(slot, "analyzerFace", face);
        return face;
    }

    private static void PutBoard(Scene scene, string noteName, string entryId,
        string sideWallName = null, bool onEastWall = false)
    {
        GameObject note = Find(scene, noteName);
        RoomHintBoard2D.ConfigureDiscoveryBoard(note, entryId);
        Transform art = Child(note.transform, "Room2WallBoardArt");
        RemoveIfPresent(art, "WallBracket");
        if (sideWallName == null)
        {
            SetWorldScale(art, 1f, 0f);
            art.position += Vector3.down * 0.55f;
            RoomHintBoard2D.ApplySharedArt(Renderer(art, "Board", null, 5));
        }
        else
        {
            Bounds wall = Find(scene, sideWallName).GetComponent<SpriteRenderer>().bounds;
            Sprite board = AssetDatabase.LoadAssetAtPath<Sprite>(ArtPath + "roomHintWallProfile.png");
            // The side walls are drawn edge-on. Fit the full board inside that visible strip.
            float scale = Mathf.Min(wall.size.x * 0.9f / board.bounds.size.x,
                1.5f / board.bounds.size.y);
            SetWorldScale(art, scale, 0f);
            SpriteRenderer face = Renderer(art, "Board", board, 5);
            face.flipX = onEastWall;
            Vector3 position = art.position;
            position.x = wall.center.x;
            art.position = position;
        }
        if (note.TryGetComponent(out SpriteRenderer placeholder))
            placeholder.enabled = false;
    }

    private static void SetWorldScale(Transform art, float worldScale,
        float zRotation)
    {
        art.position = art.parent.position;
        art.localRotation = Quaternion.Euler(0f, 0f, zRotation);
        Vector3 parent = art.parent.lossyScale;
        bool quarterTurn = Mathf.Abs(Mathf.DeltaAngle(0f, zRotation)) > 45f;
        art.localScale = quarterTurn
            ? new Vector3(worldScale / Mathf.Abs(parent.y),
                worldScale / Mathf.Abs(parent.x), 1f)
            : new Vector3(worldScale / Mathf.Abs(parent.x),
                worldScale / Mathf.Abs(parent.y), 1f);
    }

    private static Transform Child(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        if (child != null) return child;
        GameObject created = new GameObject(name);
        created.transform.SetParent(parent, false);
        return created.transform;
    }

    private static SpriteRenderer Renderer(Transform parent, string name,
        Sprite sprite, int order)
    {
        Transform child = Child(parent, name);
        child.localPosition = Vector3.zero;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        SpriteRenderer renderer = child.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = child.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.sortingOrder = order;
        renderer.enabled = true;
        return renderer;
    }

    private static TMP_Text Text(Transform parent, string name,
        string value, float size, Vector3 position, Vector2 bounds,
        Color color, int order)
    {
        Transform child = Child(parent, name);
        child.localPosition = position;
        child.localRotation = Quaternion.identity;
        child.localScale = Vector3.one;
        TextMeshPro text = child.GetComponent<TextMeshPro>();
        if (text == null) text = child.gameObject.AddComponent<TextMeshPro>();
        text.font = font;
        text.isOrthographic = false;
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.color = color;
        text.rectTransform.sizeDelta = bounds;
        text.GetComponent<MeshRenderer>().sortingOrder = order;
        return text;
    }

    private static void RemoveIfPresent(Transform root, string name)
    {
        Transform child = root.Find(name);
        if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
    }

    private static GameObject Find(Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name.Trim() == name).gameObject;

    private static GameObject Find(GameObject root, string name) =>
        root.GetComponentsInChildren<Transform>(true)
            .Single(item => item.name.Trim() == name).gameObject;

    private static T Required<T>(GameObject root, string name)
        where T : Component
    {
        T component = Find(root, name).GetComponent<T>();
        if (component == null)
            throw new InvalidOperationException(name + " needs " + typeof(T).Name);
        return component;
    }

    private static void Set(Component target, string property,
        UnityEngine.Object reference)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty field = serialized.FindProperty(property);
        if (field == null)
            throw new InvalidOperationException(target.name + " has no " + property);
        field.objectReferenceValue = reference;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetCards(Room2AnalyzerFace2D face,
        Room2AnalyzerFace2D.CardEntry[] cards)
    {
        SerializedObject serialized = new SerializedObject(face);
        SerializedProperty array = serialized.FindProperty("cards");
        array.arraySize = cards.Length;
        for (int index = 0; index < cards.Length; index++)
        {
            SerializedProperty item = array.GetArrayElementAtIndex(index);
            item.FindPropertyRelative("sampleId").stringValue = cards[index].sampleId;
            item.FindPropertyRelative("graySprite").objectReferenceValue =
                cards[index].graySprite;
            item.FindPropertyRelative("greenSprite").objectReferenceValue =
                cards[index].greenSprite;
            item.FindPropertyRelative("redSprite").objectReferenceValue =
                cards[index].redSprite;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void LoadAssets()
    {
        sprites = new Dictionary<string, Sprite>();
        foreach (string sheet in new[] {
            "analyzersTwo", "functionGroupsAsset", "functionGroupsGray",
            "room2EthanoicAcidRed", "extraAssets" })
        {
            string path = ArtPath + sheet + ".png";
            foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<Sprite>())
                sprites.Add(sprite.name, sprite);
        }
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (font == null)
            throw new InvalidOperationException("GNF font asset is missing.");
    }

    private static Sprite Get(string sheet, int index) => Get(sheet + "_" + index);

    private static Sprite Get(string name)
    {
        if (!sprites.TryGetValue(name, out Sprite sprite))
            throw new InvalidOperationException("Missing Room 2 sprite: " + name);
        return sprite;
    }
}
#endif
