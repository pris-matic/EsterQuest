using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Room3StationArtSetup
{
    internal const float AssemblyY = -8.2f;
    private const string ScenePath = "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private const string ArtDirectory = "Assets/EsterQuest/OwnAssets/";
    private const float CartHeight = 1.49f;
    private const float DockWidth = 2.8f;
    private const float BenchWidth = 3.55f;
    private const float JarHeight = 0.79f;
    private const float ButtonHeight = 1.46f;
    private const float CheckDeskWidth = 2.75f;
    private static readonly HashSet<string> PlaceholderNames = new()
    {
        "AcidFragmentLabel", "AcidTrayHeading", "AlcoholFragmentLabel",
        "AlcoholTrayHeading", "AssemblyStatus", "CarriedPiece", "CueLabel",
        "EsterHeading", "NameLabel", "NPC_Label", "RetainedGroupLabel",
        "RoleLabel", "RunStatus", "ShelfLabel", "StatusLabel", "TableLabel",
        "WaterHeading"
    };

    private static readonly Dictionary<string, (int Mini, int CloseUp, string Thought)> Reagents = new()
    {
        ["ethanoic_acid"] = (34, 13, "Ethanoic acid. I can see the COOH group on the label."),
        ["propanoic_acid"] = (34, 14, "This is propanoic acid. There are two carbons beside the COOH."),
        ["salicylic_acid"] = (34, 15, "Salicylic acid. There’s a COOH here and another OH on the ring."),
        ["benzoic_acid"] = (34, 16, "Benzoic acid. The label shows a COOH attached to the ring."),
        ["methanol"] = (35, 17, "Methanol. One carbon and an OH group."),
        ["ethanol"] = (35, 18, "This is ethanol. It’s an alcohol with two carbons."),
        ["propan_1_ol"] = (35, 19, "This is propan-1-ol, an alcohol. The OH is at the end of the chain."),
        ["benzyl_alcohol"] = (35, 20, "Benzyl alcohol. The OH is on the part sticking out from the ring.")
    };

    private static readonly Dictionary<string, (int Mini, int CloseUp)> Products = new()
    {
        ["ethyl_benzoate"] = (41, 0),
        ["ethyl_salicylate"] = (39, 1),
        ["ethyl_propanoate"] = (37, 2),
        ["benzyl_benzoate"] = (40, 3),
        ["ethyl_ethanoate"] = (38, 4),
        ["propyl_propanoate"] = (44, 5),
        ["propyl_ethanoate"] = (42, 6),
        ["methyl_benzoate"] = (41, 7),
        ["methyl_ethanoate"] = (38, 8),
        ["methyl_salicylate"] = (39, 10),
        ["benzyl_salicylate"] = (43, 11),
        ["water"] = (36, 9)
    };

    [MenuItem("Tools/EsterQuest/Room 3/Apply Station Art")]
    public static void ApplyToSavedScene()
    {
        Scene room = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !room.isLoaded;
        if (openedHere) room = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (room.isDirty) throw new InvalidOperationException("Save Room 3 before applying its station art.");
            Apply(room);
            if (!EditorSceneManager.SaveScene(room))
                throw new InvalidOperationException("Could not save the Room 3 station art.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(room, true);
        }
    }

    internal static void Apply(Scene room)
    {
        Sprite[] furniture = LoadAtlas("extra_furniture (1)");
        Sprite[] jars = LoadAtlas("JARS");
        Sprite[] closeUps = LoadAtlas("newjars");
        Sprite[] buttons = LoadAtlas("buttons", "Animated");
        var puzzles = room.GetRootGameObjects().SelectMany(root =>
            root.GetComponentsInChildren<ReactionPuzzleController>(true)).ToArray();
        if (puzzles.Length != 3) throw new InvalidOperationException("Room 3 must have three reaction models.");

        var chemistLabel = puzzles[0].transform.parent.parent
            .Find("Room3_ChemistB/NPC_Label").GetComponent<RectTransform>();
        chemistLabel.anchoredPosition = Vector2.up * 1.82f;
        foreach (var puzzle in puzzles)
        {
            Transform bay = puzzle.transform.parent;
            foreach (var cart in bay.GetComponentsInChildren<ReactionPushToken>(true))
                ApplyCart(cart, furniture[2], jars, closeUps);
            foreach (var dock in bay.GetComponentsInChildren<ReactionInputDock2D>(true))
                ApplyDock(dock, furniture);
            foreach (var station in bay.GetComponentsInChildren<ReactionPuzzleActionStation>(true))
                ApplyButton(station, buttons);
            ApplyCheckDesk(bay.Find("SeniorChemistB_CheckTable"), furniture[0]);
            ApplyOutputBench(bay, puzzle.Definition, furniture[19], jars, closeUps);
            ApplyAssemblyLayout(puzzle);
        }
        foreach (GameObject root in room.GetRootGameObjects())
        {
            foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
                if (PlaceholderNames.Contains(label.name) ||
                    label.text.StartsWith("Push one acid", StringComparison.Ordinal))
                    label.enabled = false;
            foreach (SpriteRenderer marker in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (marker.name == "ZoneVisual") marker.enabled = false;
        }
        EditorSceneManager.MarkSceneDirty(room);
    }

    internal static void ApplyAssemblyLayout(ReactionPuzzleController puzzle)
    {
        ReactionStructureBench2D bench = puzzle.StructureBench;
        Transform root = bench.transform;
        Transform diagram = root.Find("MoleculeDiagram");
        Vector3 center = diagram.position;
        center.y = AssemblyY;
        diagram.position = center;
        root.Find("EsterHeading").position = center + Vector3.up * 2.4f;
        root.Find("WaterHeading").position = center + Vector3.down * 6.35f;

        int level = int.Parse(puzzle.Definition.levelId[^1].ToString());
        var layout = diagram.GetComponent<ReactionStructureDiagram2D>()
            .Refresh(bench.Model, level, puzzle.Definition.TargetRecipe);
        foreach (var socket in root.GetComponentsInChildren<ReactionStructureWorldControl2D>(true))
        {
            if (socket.Kind != ReactionStructureControlKind.Socket) continue;
            var slot = (ReactionStructureSocket)socket.Index;
            socket.ShowSocket(diagram.TransformPoint(layout.CenterAt(slot)),
                ReactionStructureDiagramLayout.ProductHeight, false, null);
        }

        InteractiveTableSceneArt.ApplyAssemblyBench(diagram);
    }

    private static void ApplyCart(ReactionPushToken cart, Sprite trolley, Sprite[] jars, Sprite[] closeUps)
    {
        Transform root = cart.transform;
        float cartWidth = WidthAtHeight(trolley, CartHeight);
        var baseArt = root.Find("Box").GetComponent<SpriteRenderer>();
        Fit(baseArt, trolley, cartWidth, root.position + Vector3.down * 0.75f);
        var footprint = cart.GetComponent<BoxCollider2D>();
        footprint.size = new Vector2(cartWidth - 0.08f, 0.82f);
        footprint.offset = new Vector2(0f, -0.30f);

        var reagent = Reagents[cart.ComponentId];
        var jarArt = GetOrAdd<SpriteRenderer>(Child(root, "Jar"));
        jarArt.sharedMaterial = baseArt.sharedMaterial;
        jarArt.sortingLayerID = baseArt.sortingLayerID;
        jarArt.sortingOrder = baseArt.sortingOrder + 1;
        Sprite mini = jars[reagent.Mini];
        Fit(jarArt, mini, WidthAtHeight(mini, 0.86f),
            root.position + Vector3.up * (CartHeight * 0.70f - 0.75f));

        Transform reach = Child(root, "InspectionReach");
        var trigger = GetOrAdd<BoxCollider2D>(reach);
        trigger.size = new Vector2(2.25f, 2.10f);
        trigger.offset = footprint.offset;
        trigger.isTrigger = true;
        GetOrAdd<ReactionReagentInspection>(reach).Configure(closeUps[reagent.CloseUp], reagent.Thought);
    }

    private static void ApplyDock(ReactionInputDock2D dock, Sprite[] furniture)
    {
        int index = dock.SlotId == "acid" ? 10 : 15;
        Sprite empty = furniture[index];
        float height = DockWidth * empty.bounds.size.y / empty.bounds.size.x;
        var art = dock.transform.Find("DockVisual").GetComponent<SpriteRenderer>();
        Fit(art, empty, DockWidth, dock.transform.position + Vector3.down * (height * 0.57f));
        var roleLabel = dock.transform.Find("RoleLabel").GetComponent<RectTransform>();
        roleLabel.anchoredPosition = Vector2.down * (height * 0.57f + 0.26f);
        var pad = dock.GetComponent<BoxCollider2D>();
        pad.size = new Vector2(DockWidth, height);
        dock.ConfigureArt(art, empty, furniture[index + 1]);
    }

    private static void ApplyOutputBench(Transform bay, ReactionPuzzleDefinition definition,
        Sprite bench, Sprite[] jars, Sprite[] closeUps)
    {
        Transform output = bay.Find("OutputShelf");
        Transform shelf = output.Find("Shelf");
        Transform presentation = output.Find("Transformation");
        var shelfArt = shelf.Find("Visual").GetComponent<SpriteRenderer>();
        float height = BenchWidth * bench.bounds.size.y / bench.bounds.size.x;
        Vector3 tabletop = shelf.position + Vector3.up * 0.22f;
        Vector3 feet = tabletop - Vector3.up * (height * 0.65f);
        Fit(shelfArt, bench, BenchWidth, feet);

        var footprint = shelf.GetComponent<BoxCollider2D>();
        footprint.size = new Vector2(BenchWidth - 0.08f, height * 0.54f);
        footprint.offset = (Vector2)(feet - shelf.position) + Vector2.up * (0.18f + footprint.size.y * 0.5f);
        GetOrAdd<FurnitureOccluder2D>(shelf);

        Transform leftovers = presentation.Find("LeftoverReactantCues");
        foreach (string oldCue in new[] { "AcidSilhouette", "AlcoholSilhouette" })
        {
            Transform placeholder = leftovers.Find(oldCue);
            if (placeholder != null) Object.DestroyImmediate(placeholder.gameObject);
        }
        leftovers.Find("CueLabel").GetComponent<TMP_Text>().text = "SOME ACID AND ALCOHOL MAY REMAIN";

        PlaceOutput(presentation.Find("EsterSampleTemplate"),
            tabletop - Vector3.right * (BenchWidth * 0.28f),
            jars[Products[definition.TargetRecipe.productComponentIds[0]].Mini]);
        PlaceOutput(presentation.Find("WaterOutput"),
            tabletop + Vector3.right * (BenchWidth * 0.28f), jars[36]);

        var jarArt = definition.transformations.SelectMany(recipe => recipe.productComponentIds)
            .Distinct().Select(id =>
            {
                var item = Products[id];
                Sprite[] inspectionAtlas = id == "propyl_propanoate" ? jars : closeUps;
                return new ReactionTransformationPresenter.JarArt(
                    id, jars[item.Mini], inspectionAtlas[item.CloseUp]);
            }).ToArray();
        presentation.GetComponent<ReactionTransformationPresenter>().ConfigureJarArt(shelfArt, jarArt);
    }

    private static void ApplyButton(ReactionPuzzleActionStation station, Sprite[] buttons)
    {
        int restIndex = station.Action == ReactionStationAction.RunModel ? 1 : 0;
        Sprite rest = buttons[restIndex];
        Transform root = station.transform;
        float width = WidthAtHeight(rest, ButtonHeight);
        Fit(root.Find("Box").GetComponent<SpriteRenderer>(), rest, width,
            root.position + Vector3.down * 0.72f);
        root.Find("ActionLabel").GetComponent<RectTransform>().anchoredPosition = Vector2.up * 1.09f;

        var footprint = root.GetComponent<BoxCollider2D>();
        footprint.size = new Vector2(width, 0.57f);
        footprint.offset = Vector2.down * 0.33f;
        station.ConfigureButtonArt(rest, buttons[restIndex + 2]);
    }

    private static void ApplyCheckDesk(Transform table, Sprite sprite)
    {
        Transform body = table.Find("SolidTable");
        float height = CheckDeskWidth * sprite.bounds.size.y / sprite.bounds.size.x;
        var art = body.Find("Visual").GetComponent<SpriteRenderer>();
        art.sortingOrder = 8;
        Fit(art, sprite, CheckDeskWidth,
            body.position + Vector3.down * 0.76f);
        table.Find("TableLabel").GetComponent<RectTransform>().anchoredPosition = Vector2.down * 1.01f;

        var footprint = body.GetComponent<BoxCollider2D>();
        footprint.size = new Vector2(CheckDeskWidth - 0.08f, height * 0.52f);
        footprint.offset = new Vector2(0f, footprint.size.y * 0.5f - 0.58f);
        GetOrAdd<FurnitureOccluder2D>(body);
        table.Find("SampleSnapPoint").localPosition = new Vector3(-0.78f, 0.59f, 0f);
    }

    private static void PlaceOutput(Transform model, Vector3 position, Sprite sprite)
    {
        model.position = position;
        float width = WidthAtHeight(sprite, JarHeight);
        Fit(model.Find("Box").GetComponent<SpriteRenderer>(), sprite, width, position);
        var body = model.Find("SolidBody").GetComponent<BoxCollider2D>();
        body.size = new Vector2(width - 0.05f, 0.27f);
        body.offset = Vector2.up * 0.135f;
        var trigger = GetOrAdd<BoxCollider2D>(model);
        trigger.size = new Vector2(1.65f, 2.2f);
        trigger.offset = Vector2.down * 0.43f;
        trigger.isTrigger = true;
        model.Find("NameLabel").gameObject.SetActive(false);
    }

    private static void Fit(SpriteRenderer renderer, Sprite sprite, float width, Vector3 bottomCenter)
    {
        renderer.sprite = sprite;
        renderer.color = Color.white;
        float scale = width / sprite.bounds.size.x;
        Transform child = renderer.transform;
        Vector3 parentScale = child.parent.lossyScale;
        child.rotation = Quaternion.identity;
        child.localScale = new Vector3(scale / Mathf.Abs(parentScale.x),
            scale / Mathf.Abs(parentScale.y), 1f);
        child.position = bottomCenter - new Vector3(sprite.bounds.center.x, sprite.bounds.min.y, 0f) * scale;
    }

    private static float WidthAtHeight(Sprite sprite, float height) =>
        height * sprite.bounds.size.x / sprite.bounds.size.y;

    private static Sprite[] LoadAtlas(string name, string folder = "Static")
    {
        var sprites = AssetDatabase.LoadAllAssetsAtPath(ArtDirectory + folder + "/" + name + ".png")
            .OfType<Sprite>().ToArray();
        var byIndex = new Sprite[sprites.Length];
        foreach (Sprite sprite in sprites)
            byIndex[int.Parse(sprite.name.Substring(name.Length + 1))] = sprite;
        return byIndex;
    }

    private static Transform Child(Transform parent, string name)
    {
        Transform found = parent.Find(name);
        if (found != null) return found;
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static T GetOrAdd<T>(Transform item) where T : Component =>
        item.TryGetComponent(out T component) ? component : item.gameObject.AddComponent<T>();
}
