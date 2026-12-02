using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class InteractiveTableSceneArt
{
    private const string Rooms = "Assets/EsterQuest/Scenes/Rooms/";

    [MenuItem("Tools/EsterQuest/Art/Apply Interactive Tables")]
    public static void ApplyToSavedRooms()
    {
        Save("IntroductionHub", ApplyHubTable);
        Save("FunctionalGroupHall", ApplyAnalyzers);
        Save("EsterificationChambers", scene =>
        {
            foreach (ReactionPuzzleController puzzle in Components<ReactionPuzzleController>(scene))
                Room3StationArtSetup.ApplyAssemblyLayout(puzzle);
        });
        Save("ReactionSetupWing", Room4StationArtSetup.Apply);
        Save("PurificationLab", ApplyPurificationTables);
        Save("AspirinApplicationChamber", scene =>
        {
            var trial = Components<AspirinTrialController2D>(scene).Single();
            ApplyAspirinTrial(trial.transform);
        });
    }

    private static void ApplyHubTable(Scene scene)
    {
        SpriteRenderer table = Components<SpriteRenderer>(scene).Single(art => art.name == "ChemicalTableTop");
        Transform stand = table.transform.parent;
        PlaceDisplayProp(stand.Find("EthanolBottle").GetComponent<SpriteRenderer>(), -0.91f, 0.39f, 0.54f);
        PlaceDisplayProp(stand.Find("EthanoicAnhydrideBottle").GetComponent<SpriteRenderer>(), -0.43f, 0.39f, 0.54f);
        PlaceDisplayProp(stand.Find("SalicylicAcidBottle").GetComponent<SpriteRenderer>(), 0.05f, 0.39f, 0.54f);
        PlaceDisplayProp(stand.Find("ReagentTubeRack").GetComponent<SpriteRenderer>(), 0.75f, 0.39f, 0.54f);
    }

    private static void PlaceDisplayProp(SpriteRenderer prop, float x, float y, float height)
    {
        Fit(prop, prop.sprite, height, false);
        prop.transform.localPosition = new Vector3(x, y, prop.transform.localPosition.z);
    }

    internal static void ApplyAnalyzers(Scene scene)
    {
        var stations = Components<GenericSampleAnalyzer>(scene).Cast<Component>()
            .Concat(Components<SampleSubmissionSlot>(scene))
            .Concat(Components<CombinedSampleAnalyzer>(scene));
        foreach (Component station in stations)
        {
            Transform cabinet = station.transform.Find("StationCabinet");
            if (cabinet == null) continue;

            UnityEngine.Object.DestroyImmediate(cabinet.gameObject);
            if (station is CombinedSampleAnalyzer && station.name == "SalicylicAcidAnalyzer")
                station.transform.localPosition = new Vector3(-5.15f, 2.67f, 0f);
        }
    }

    internal static void ApplyAssemblyBench(Transform diagram)
    {
        SpriteRenderer table = Child(diagram, "AssemblyTabletop", null, 1);
        // The water model has a separate placement area below the ester sockets.
        Fit(table, Sprite("AssemblyBench"), 8.9f, true);
        AlignTop(table, diagram.position.x, diagram.position.y + 1.02f);
        Bounds tableArt = table.bounds;
        if (!table.TryGetComponent<FurnitureOccluder2D>(out _))
            table.gameObject.AddComponent<FurnitureOccluder2D>();
        var footprint = table.GetComponent<BoxCollider2D>();
        var baseCenter = new Vector3(tableArt.center.x, tableArt.min.y + 0.51f, tableArt.center.z);
        footprint.offset = table.transform.InverseTransformPoint(baseCenter);
        footprint.size = table.transform.InverseTransformVector(new Vector3(7.85f, 0.8f, 0f));
        foreach (var control in diagram.parent.GetComponentsInChildren<ReactionStructureWorldControl2D>(true))
        {
            if (control.Kind != ReactionStructureControlKind.Socket) continue;
            control.transform.Find("Tile").GetComponent<SpriteRenderer>().enabled = false;
            control.transform.Find("Caption").GetComponent<TMPro.TMP_Text>().enabled = false;
        }
    }

    internal static void ApplyReactionBay(Transform bay)
    {
        Transform shelf = bay.Find("ReagentShelf");
        SetWorktop(shelf.Find("CatalystWorktop"), "ReagentBench", 3.45f, true);
        SetWorktop(shelf.Find("DropperWorktop"), "ReagentBench", 3.55f, true);
        ApplyChemistCDesk(bay);
        SetWorktop(bay.Find("OutputShelf/Shelf/Visual"), "ReagentBench", 4.65f, true);
        Transform output = bay.Find("OutputShelf");
        output.Find("ProductJar/JarArtSlot").localPosition = new Vector3(0.15f, -0.14f);
        output.Find("CoproductJar/JarArtSlot").localPosition = new Vector3(-0.15f, -0.14f);
    }

    internal static void ApplyChemistCDesk(Transform bay)
    {
        Transform table = bay.Find("InspectionTable");
        SetWorktop(table.Find("TableArtSlot"), "ChemistCDeskNarrow", 3.5f);
        table.GetComponent<BoxCollider2D>().size = new Vector2(1.36f, 2.35f);
    }

    private static void SetWorktop(Transform top, string name, float size, bool byWidth = false)
    {
        if (top == null) return;
        SpriteRenderer renderer = top.GetComponent<SpriteRenderer>();
        Vector3 center = renderer.bounds.center;
        BoxCollider2D footprint = top.GetComponent<BoxCollider2D>();
        Vector3 oldScale = top.lossyScale;
        Fit(renderer, Sprite(name), size, byWidth);
        top.position += center - renderer.bounds.center;
        if (footprint != null)
        {
            // The sprite changed size. Keep the previously tested walkable footprint.
            Vector3 newScale = top.lossyScale;
            var correction = new Vector2(oldScale.x / newScale.x, oldScale.y / newScale.y);
            footprint.size *= correction;
            footprint.offset *= correction;
        }
    }

    private static void ApplyPurificationTables(Scene scene)
    {
        foreach (Room5InspectionTable2D table in Components<Room5InspectionTable2D>(scene))
            if (!PurificationLabRuntimeUpgrade2D.EnsureInspectionTableArtwork(table.transform.parent))
                throw new InvalidOperationException("Room 5 checking table artwork could not be applied.");

        var shelf = Components<SpriteRenderer>(scene).Single(renderer =>
            renderer.name == "Bench" && renderer.transform.parent.name == "Off-belt pickup shelf");
        Vector3 anchor = shelf.transform.position;
        Fit(shelf, Sprite("ResultPickupBench"), 3.2f, true);
        AlignTop(shelf, anchor.x, shelf.transform.parent.position.y);
    }

    internal static void ApplyAspirinTrial(Transform trial)
    {
        const string jars = "Assets/EsterQuest/OwnAssets/Static/JARS.png";
        const string props = "Assets/EsterQuest/OwnAssets/RoomDesign/tinyAssets.png";
        Sprite acid = AtlasSprite(jars, "JARS_34");
        Sprite ester = AtlasSprite(jars, "JARS_39");
        Sprite neutral = AtlasSprite(props, "tinyAssets_13");
        Sprite standArt = Sprite("ReagentBench");

        foreach (AspirinTrialStarterRackItem2D item in trial.GetComponentsInChildren<AspirinTrialStarterRackItem2D>(true))
        {
            Transform marker = item.transform;
            SpriteRenderer jar = marker.Find("SampleArtSlot").GetComponent<SpriteRenderer>();
            Sprite sprite = item.Starter switch
            {
                AspirinTrialStarter.MethylSalicylate => ester,
                AspirinTrialStarter.Phenol => neutral,
                _ => acid
            };
            Fit(jar, sprite, 0.88f, false);
            jar.transform.localPosition = Vector3.zero;

            SpriteRenderer stand = Child(marker, "StarterWorktop", jar, 3);
            Fit(stand, standArt, 2.75f, true);
            AlignTop(stand, marker.position.x, marker.position.y + 0.02f);
            jar.transform.position += Vector3.up * (stand.bounds.max.y - 0.32f - jar.bounds.min.y);
            var formula = trial.Find("StarterGroups_" + item.Starter) as RectTransform;
            if (formula != null)
            {
                float y = trial.InverseTransformPoint(stand.bounds.min).y - 0.58f;
                formula.anchoredPosition = new Vector2(formula.anchoredPosition.x, y);
            }
            Transform baseTransform = stand.transform;
            if (!baseTransform.TryGetComponent(out BoxCollider2D footprint))
                footprint = baseTransform.gameObject.AddComponent<BoxCollider2D>();
            footprint.size = new Vector2(standArt.bounds.size.x * 0.88f, standArt.bounds.size.y * 0.24f);
            footprint.offset = Vector2.up * (standArt.bounds.size.y * 0.23f);

            SpriteRenderer focus = marker.Find("FocusArtSlot").GetComponent<SpriteRenderer>();
            focus.sortingOrder = 4;
            item.UseJarArtwork();
        }

        SpriteRenderer desk = trial.Find("MentorCheckingTable/TableArtSlot").GetComponent<SpriteRenderer>();
        const float deskWidth = 5.4f;
        Fit(desk, Sprite("MentorReviewDesk"), deskWidth, true);
        Transform review = desk.transform.parent;
        AlignTop(desk, review.position.x, review.position.y + 0.6f);
        var body = trial.Find("MentorTableObstacle").GetComponent<BoxCollider2D>();
        body.size = new Vector2(deskWidth - 0.12f, 0.78f);
        body.offset = Vector2.down * 0.28f;
        var reach = review.GetComponent<BoxCollider2D>();
        reach.size = new Vector2(deskWidth + 0.8f, reach.size.y);
        SpriteRenderer tableFocus = desk.transform.parent.Find("FocusArtSlot").GetComponent<SpriteRenderer>();
        tableFocus.sortingOrder = desk.sortingOrder - 1;
        Vector3 focusScale = tableFocus.transform.localScale;
        focusScale.x = (deskWidth + 0.28f) / tableFocus.sprite.bounds.size.x;
        tableFocus.transform.localScale = focusScale;
    }

    private static SpriteRenderer Child(Transform parent, string name, SpriteRenderer source, int order)
    {
        Transform child = parent.Find(name);
        if (child == null)
        {
            child = new GameObject(name, typeof(SpriteRenderer)).transform;
            child.SetParent(parent, false);
        }
        var renderer = child.GetComponent<SpriteRenderer>();
        if (source != null)
        {
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
        }
        renderer.sortingOrder = order;
        return renderer;
    }

    private static void Fit(SpriteRenderer renderer, Sprite sprite, float size, bool byWidth)
    {
        Transform art = renderer.transform;
        Vector3 parentScale = art.parent.lossyScale;
        Vector3 spriteSize = sprite.bounds.size;
        float scale = size / (byWidth ? spriteSize.x : spriteSize.y);
        art.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);
        renderer.sprite = sprite;
        renderer.color = Color.white;
        renderer.enabled = true;
    }

    private static void AlignTop(SpriteRenderer renderer, float x, float y)
    {
        Bounds bounds = renderer.bounds;
        renderer.transform.position += new Vector3(x - bounds.center.x, y - bounds.max.y, 0f);
    }

    private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(
        "Assets/EsterQuest/Resources/InteractiveTables/" + name + ".png") ??
        throw new InvalidOperationException("Missing interactive table sprite " + name);

    private static Sprite AtlasSprite(string path, string name) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(sprite => sprite.name == name);

    private static System.Collections.Generic.IEnumerable<T> Components<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

    private static void Save(string name, Action<Scene> apply)
    {
        string path = Rooms + name + ".unity";
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException("Save " + name + " before applying table art.");
            apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save interactive tables in " + name);
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
