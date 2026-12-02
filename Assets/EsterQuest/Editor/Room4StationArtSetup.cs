using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class Room4StationArtSetup
{
    private const string WingPath = "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";
    private const string Assets = "Assets/EsterQuest/OwnAssets/";
    private static readonly string[] AtlasPaths =
    {
        "Static/extra_furniture (1).png", "Static/JARS.png", "Static/newjars.png",
        "Static/more_jars.png", "Static/eyedropper.png", "Animated/buttons.png",
        "RoomDesign/tinyAssets.png",
        "RoomDesign/analyzersTwo.png", "RoomDesign/functionGroupsAsset.png"
    };

    [MenuItem("Tools/EsterQuest/Room 4/Apply Station Art")]
    public static void ApplyFromCommandLine() => Save(Apply);

    public static void ApplyJarPlacementFromCommandLine() => Save(ApplyJarPlacement);

    internal static void ApplyJarPlacement(Scene scene)
    {
        Transform wing = FindWing(scene);
        BayArt.PlaceJarArtwork(wing.Find("Room4_Level1"), true);
        BayArt.PlaceJarArtwork(wing.Find("Room4_Level2"), false);
    }

    private static void Save(Action<Scene> apply)
    {
        Scene scene = SceneManager.GetSceneByPath(WingPath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(WingPath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException("Save Room 4 before applying station art.");
            apply(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save Room 4 station art.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void Apply(Scene scene)
    {
        var sprites = AtlasPaths.SelectMany(path => AssetDatabase.LoadAllAssetsAtPath(Assets + path))
            .OfType<Sprite>().ToDictionary(sprite => sprite.name, StringComparer.Ordinal);
        sprites.Add("ReagentBench", LoadSprite("Assets/EsterQuest/Resources/InteractiveTables/ReagentBench.png"));
        foreach (string molecule in new[] { "EthylBenzoate", "MethylBenzoate", "Aspirin" })
            sprites.Add("room4" + molecule, LoadSprite(Assets + "RoomDesign/room4" + molecule + ".png"));
        Transform wing = FindWing(scene);
        for (int level = 1; level <= 2; level++)
        {
            Transform bay = wing.Find("Room4_Level" + level);
            var art = new BayArt(bay, sprites);
            art.Apply(level == 1);
            InteractiveTableSceneArt.ApplyReactionBay(bay);
            art.PlaceWorkstations(level == 1);
            BayArt.PlaceJarArtwork(bay, level == 1);
        }
    }

    private static Transform FindWing(Scene scene) =>
        scene.GetRootGameObjects().Single(root => root.name == "ReactionSetupWing").transform;

    private static Sprite LoadSprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path) ??
        throw new InvalidOperationException("Missing Room 4 sprite at " + path);

    private sealed class BayArt
    {
        private const string Rig = "ReactionRig/";
        private const string Dock = Rig + "ApparatusSupport/";
        private const string Bath = Dock + "InstalledBath/";
        private const string Vessel = Dock + "InstalledVessel/";
        private const string Reagents = "ReagentShelf/";
        private const string Stand = Rig + "UsedJarStand/";
        private const string Output = "OutputShelf/";
        private const string Display = Rig + "SetupDisplay/AnalyzerArtSlots/";
        private readonly Transform bay;
        private readonly Dictionary<string, Sprite> sprites;

        public BayArt(Transform root, Dictionary<string, Sprite> assets) { bay = root; sprites = assets; }

        public void Apply(bool guided)
        {
            Fit(Rig + "HeaterCarriage/Visual", "extra_furniture (1)_7", 1.68f, 0, 0.10f, 5);
            Hide(Rig + "HeaterCarriage/BurnerTop");
            Hide(Rig + "HeaterGlow/Visual");
            Hide(Dock + "Visual");
            Fit(Bath + "OuterRim", "extra_furniture (1)_3", 1.86f, 0, -1.66f, 8);
            Hide(Bath + "BathWater");
            Fit(Vessel + "GlassBody", guided ? "extra_furniture (1)_5" : "extra_furniture (1)_6", 1.17f, 0, -0.74f, 9);
            Hide(Vessel + "GlassLip");
            Hide(Vessel + "Contents");
            Point(Vessel + "TransferBeat").localPosition = new Vector3(-0.12f, 0.02f);
            Fit(Dock + "EmptyBathOutline/Outline", "extra_furniture (1)_3", 1.86f, 0, -1.66f, 3);
            Paint(Dock + "EmptyBathOutline/Outline", 0.75f, 0.8f, 0.8f, 0.30f);
            Hide(Dock + "EmptyVesselOutline/Outline");
            Hide(Rig + "BathSocket/SocketMarker");
            Hide(Rig + "SupportedVessel/SocketMarker");
            Fit(Rig + "SupportedVessel/LiftReach/LiftHandleArtSlot", "extra_furniture (1)_17", 0.74f, 0, 0.06f, 5);
            Paint(Rig + "HeaterRail/RailTrack", 0.53f, 0.50f, 0.42f, 1);
            Paint(Rig + "ParkedStop/Visual", 0.60f, 0.56f, 0.43f, 0.31f);
            Paint(Rig + "UnderVesselStop/Visual", 0.44f, 0.58f, 0.49f, 0.34f);
            Hide(Rig + "ResultPanel/Visual");
            Hide(Rig + "BathBubblesLeft/Visual");
            Hide(Rig + "BathBubblesRight/Visual");
            Fit(Reagents + "CatalystDropperTray/DropperTrayArt", "eyedropper_0", 0.69f, 0, 0, 6);
            Fit(Stand + "Visual", "extra_furniture (1)_1", 2.15f, 0, -0.25f, 4);
            Fit(Stand + "StartingJar/Body", "JARS_34", 0.65f, 0, 0.1f, 6);
            Fit(Stand + "SecondJar/Body", "JARS_35", 0.65f, 0, 0.1f, 6);
            Hide(Stand + "StartingJar/Neck");
            Hide(Stand + "StartingJar/Cap");
            Hide(Stand + "SecondJar/Neck");
            Hide(Stand + "SecondJar/Cap");
            Off(Stand + "StartingLabel");
            Off(Stand + "SecondLabel");
            Fit("HeldJarArt/Body", "JARS_35", 0.62f, 0, 0, 16);
            Hide("HeldJarArt/Neck");
            Hide("HeldJarArt/Cap");

            Fit(Rig + "Run/ControlBox", "buttons_1", 1.22f, 0, 0, 5);
            Fit(Rig + "Reset/ControlBox", "buttons_0", 1.22f, 0, 0, 5);
            Fit(Output + "Shelf/Visual", "extra_furniture (1)_19", 1.82f, 0, -0.36f, 4);
            Hide(Output + "OutputProcessFootprint/Visual");
            Fit(Output + "ProductJar/JarArtSlot", "tinyAssets_13", 0.68f, 0, 0.14f, 7);
            Hide(Output + "ProductJar/StructureLabelArtSlot");
            Hide(Output + "ProductJar/CapArtSlot");
            Fit(Output + "CoproductJar/JarArtSlot", guided ? "JARS_36" : "JARS_34", 0.68f, 0, 0.14f, 7);
            Hide(Output + "CoproductJar/StructureLabelArtSlot");
            Hide(Output + "CoproductJar/CapArtSlot");
            foreach (string jar in new[] { "ProductJar", "CoproductJar" })
            {
                Transform sample = Point(Output + jar);
                var serialized = new SerializedObject(sample.GetComponent<Room4OutcomeSample2D>());
                serialized.FindProperty("jarArt").objectReferenceValue =
                    sample.Find("JarArtSlot").GetComponent<SpriteRenderer>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (guided)
            {
                Jar("Ethanol", "JARS_35", "newjars_18");
                Jar("Methanol", "JARS_35", "newjars_17");
                Jar("SulfuricAcid", "JARS_34", "more_jars_0");
                PlacePair("AlcoholWorktop", "Ethanol", "Methanol", 1.5f, -4.6f);
            }
            else
            {
                Jar("SalicylicAcid", "JARS_34", "newjars_15");
                Jar("BenzoicAcid", "JARS_34", "newjars_16");
                Jar("EthanoicAnhydride", "tinyAssets_13", "more_jars_1");
                Jar("EthanoicAcid", "JARS_34", "newjars_13");
                Jar("PhosphoricAcid", "JARS_34", "more_jars_2");
                PlacePair("StarterWorktop", "SalicylicAcid", "BenzoicAcid", 25f, -4.55f);
                PlacePair("DonorWorktop", "EthanoicAnhydride", "EthanoicAcid", 30.5f, -4.55f);
                Fit("LooseApparatus/LooseWarmBath/BathArt/OuterRim", "extra_furniture (1)_3", 1.65f, 0, 0, 5);
                Off("LooseApparatus/LooseWarmBath/BathArt/Water");
                Fit("LooseApparatus/LooseIceBath/BathArt/OuterRim", "extra_furniture (1)_9", 1.29f, 0, 0, 5);
                Off("LooseApparatus/LooseIceBath/BathArt/Water");
                Fit("LooseApparatus/LooseReactionVessel/VesselArt/GlassBody", "extra_furniture (1)_6", 1.17f, 0, 0, 5);
                Off("LooseApparatus/LooseReactionVessel/VesselArt/GlassLip");
            }
            Jar("WaterCatalystDecoy", "JARS_36", "newjars_9");
            Worktop("CatalystWorktop", "extra_furniture (1)_1", 2.1f,
                guided ? 7.5f : 40.5f, guided ? -4.6f : 4f).isTrigger = true;
            Worktop("DropperWorktop", "extra_furniture (1)_1", 2.1f,
                guided ? 13f : 36.7f, guided ? -5f : -3.8f).isTrigger = true;

            Bind<ReactionSetupJarCarry2D>("", "initialUsedJarArt", "JARS_34");
            Bind<ReactionSetupVessel2D>(Rig + "SupportedVessel", "vesselArt", Vessel + "GlassBody");
            Bind<ReactionSetupVessel2D>(Rig + "SupportedVessel", "emptyVesselArt", "extra_furniture (1)_6");
            Bind<ReactionSetupVessel2D>(Rig + "SupportedVessel", "filledVesselArt", "extra_furniture (1)_5");
            Bind<ReactionSetupDropper2D>(Reagents + "CatalystDropperTray", "dropperArt",
                Reagents + "CatalystDropperTray/DropperTrayArt");
            Button("Run", "buttons_1", "buttons_3");
            Button("Reset", "buttons_0", "buttons_2");
            string presenter = Rig + "SetupDisplay";
            Bind<ReactionSetupResultPresenter>(presenter, "heaterArt", Rig + "HeaterCarriage/Visual");
            Bind<ReactionSetupResultPresenter>(presenter, "idleHeaterArt", "extra_furniture (1)_7");
            Bind<ReactionSetupResultPresenter>(presenter, "activeHeaterArt", "extra_furniture (1)_8");
            Bind<ReactionSetupResultPresenter>(presenter, "bathArt", Bath + "OuterRim");
            Bind<ReactionSetupResultPresenter>(presenter, "idleBathArt", "extra_furniture (1)_3");
            Bind<ReactionSetupResultPresenter>(presenter, "activeBathArt", "extra_furniture (1)_4");
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "carriage",
                Point(Rig + "HeaterCarriage").GetComponent<ReactionSetupHeaterCarriage2D>());
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "seatedBath", Point(Bath.TrimEnd('/')));
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "seatedVessel", Point(Vessel.TrimEnd('/')));
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "heaterGlow", null);
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "bubbles", null);
            Assign(Point(presenter).GetComponent<ReactionSetupResultPresenter>(), "bubblesRight", null);
        }

        public void PlaceWorkstations(bool guided)
        {
            float center = guided ? 7f : 32f;
            var heater = Point(Rig + "HeaterCarriage").GetComponent<ReactionSetupHeaterCarriage2D>();
            Point(Rig + "Run").position = heater.DockPosition + Vector2.right * 3.8f;
            Point(Rig + "Reset").position = heater.DockPosition + Vector2.right * 5.6f;
            Point(Rig + "UsedJarStand").position = heater.ParkedPosition + new Vector2(-5.1f, 0.3f);
            foreach (string control in new[] { "Run", "Reset" })
                ((RectTransform)Point(Rig + control + "/ControlLabel")).sizeDelta = new Vector2(1.85f, 0.65f);
            Off(Rig + "StopHeatGuide");

            Vector3 catalyst = Point(Reagents + "CatalystWorktop").localPosition;
            Move(Reagents + (guided ? "SulfuricAcid" : "PhosphoricAcid"), catalyst.x - 0.87f, catalyst.y + 0.44f);
            Move(Reagents + "WaterCatalystDecoy", catalyst.x + 0.87f, catalyst.y + 0.44f);
            PlaceDropperAndDose();

            BoxCollider2D output = Point(Output + "OutputProcessFootprint").GetComponent<BoxCollider2D>();
            output.size = new Vector2(4.4f, 1.15f);
            output.offset = new Vector2(0f, -0.72f);
            LabelBounds(Output + "ShelfLabel", -1.86f, 0.48f);
            if (!guided)
            {
                Fit(Output + "CrudeAspirinVial/VialVisual", "tinyAssets_13", 0.83f, 0, -0.16f, 7);
                Off(Output + "CrudeAspirinVial/VialCap");
                Hide(Output + "CrudeAspirinVial/VialVisual");
            }

            Transform oldBlueprint = Point(Rig + "TargetBlueprint");
            if (oldBlueprint != null) Object.DestroyImmediate(oldBlueprint.gameObject);
            float screenX = center + (guided ? 1.22f : 3.22f);
            MoveWorldLabel(Rig + "BathSocketLabel", guided ? 4.27f : 29.85f, 5.55f);
            MoveWorldLabel(Rig + "VesselSocketLabel", screenX + 3.95f, 5.45f);
            ApplyAnalyzer(screenX, guided);
        }

        public static void PlaceJarArtwork(Transform bay, bool guided)
        {
            if (guided)
                PlaceReagentPairArtwork(bay, "AlcoholWorktop", "Ethanol", "Methanol");
            else
            {
                PlaceReagentPairArtwork(bay, "StarterWorktop", "SalicylicAcid", "BenzoicAcid");
                PlaceReagentPairArtwork(bay, "DonorWorktop", "EthanoicAnhydride", "EthanoicAcid");
            }
            PlaceReagentPairArtwork(bay, "CatalystWorktop",
                guided ? "SulfuricAcid" : "PhosphoricAcid", "WaterCatalystDecoy");
            PlaceOnTabletop(bay, Reagents + "DropperWorktop", Reagents + "CatalystPort/PortBox", 0.19f, 0.62f);

            PlaceOnTabletop(bay, Stand + "Visual", Stand + "StartingJar/Body", -0.23f, 0.65f);
            PlaceOnTabletop(bay, Stand + "Visual", Stand + "SecondJar/Body", 0.23f, 0.65f);
            const string outputTabletop = Output + "Shelf/Visual";
            PlaceOnTabletop(bay, outputTabletop, Output + "ProductJar/JarArtSlot", -0.27f, 0.68f);
            PlaceOnTabletop(bay, outputTabletop, Output + "CoproductJar/JarArtSlot", 0.27f, 0.68f);
            if (!guided)
                PlaceOnTabletop(bay, outputTabletop, Output + "CrudeAspirinVial/VialVisual", 0f, 0.83f);
        }

        private static void PlaceReagentPairArtwork(Transform bay, string worktop, string first, string second)
        {
            PlaceOnTabletop(bay, Reagents + worktop, Reagents + first + "/BottleBox", -0.19f, 0.74f);
            PlaceOnTabletop(bay, Reagents + worktop, Reagents + second + "/BottleBox", 0.19f, 0.74f);
        }

        private static void PlaceOnTabletop(Transform bay, string tabletopPath, string artworkPath,
            float across, float height)
        {
            Bounds tabletop = bay.Find(tabletopPath).GetComponent<SpriteRenderer>().bounds;
            SpriteRenderer artwork = bay.Find(artworkPath).GetComponent<SpriteRenderer>();
            Bounds sprite = artwork.sprite.bounds;
            Transform jar = artwork.transform;
            float scale = height / sprite.size.y;
            jar.localScale = new Vector3(scale, scale, 1f);

            // The tabletop is in the upper half of the sprite, which also includes the rail and legs.
            const float surfaceDepth = 0.23f;
            Vector3 bottleBase = jar.TransformPoint(new Vector3(sprite.center.x, sprite.min.y));
            jar.position += new Vector3(tabletop.center.x + tabletop.size.x * across - bottleBase.x,
                tabletop.center.y + tabletop.size.y * surfaceDepth - bottleBase.y);
        }

        private void PlacePair(string worktop, string first, string second, float x, float y)
        {
            Vector3 benchSize = sprites["ReagentBench"].bounds.size;
            BoxCollider2D body = Worktop(worktop, "ReagentBench", 3.30f * benchSize.y / benchSize.x, x, y);
            Vector3 scale = body.transform.localScale;
            body.isTrigger = false;
            body.size = new Vector2(2.85f / scale.x, 0.48f / scale.y);
            body.offset = Vector2.down * (0.30f / scale.y);
            Move(Reagents + first, x - 0.82f, y + 0.32f);
            Move(Reagents + second, x + 0.82f, y + 0.32f);
        }

        private void PlaceDropperAndDose()
        {
            Vector3 worktop = Point(Reagents + "DropperWorktop").localPosition;
            const string dropper = Reagents + "CatalystDropperTray";
            Move(dropper, worktop.x - 0.78f, worktop.y + 0.44f);
            Fit(dropper + "/DropperTrayArt", "eyedropper_0", 0.59f, 0, 0, 6);
            Point(dropper + "/DropperTrayArt").localRotation = Quaternion.Euler(0, 0, 45);
            LabelBounds(dropper + "/DropperStatus", 1.22f, 0.72f);

            const string port = Reagents + "CatalystPort";
            Move(port, worktop.x + 0.82f, worktop.y + 0.44f);
            Trigger(port);
            Point(port).GetComponent<BoxCollider2D>().size = new Vector2(1.35f, 1.35f);
            Fit(port + "/PortBox", "tinyAssets_14", 0.66f, 0, 0.05f, 6);
            LabelBounds(port + "/PortLabel", -1.74f, 0.72f);
        }

        private void ApplyAnalyzer(float x, bool guided)
        {
            const string station = Rig + "SetupDisplay";
            const float y = 7.4f;
            const float width = 5.6f;
            Move(station + "/AnalyzerArtSlots", x, y);
            Fit(Display + "Housing", "analyzersTwo_0", width * 61f / 72f, 0, 0, 3);
            SetScreen("IdleDisplay", Color.white);
            SetScreen("HeatingDisplay", new Color(1f, 0.35f, 0.14f));
            SetScreen("CorrectDisplay", new Color(0.68f, 1f, 0.52f));
            SetScreen("WrongDisplay", new Color(1f, 0.19f, 0.27f));
            string target = guided ? "room4EthylBenzoate" : "room4Aspirin";
            Fit(Display + "ResultStructure", target, 1.45f, 0f, -0.05f, 6);

            var status = Point(station + "/Status").GetComponent<TextMeshPro>();
            var result = Point(station + "/Result").GetComponent<TextMeshPro>();
            Transform readout = Point(station + "/StructureReadout");
            if (readout == null)
            {
                readout = Object.Instantiate(result.gameObject, Point(station)).transform;
                readout.name = "StructureReadout";
            }
            var structure = readout.GetComponent<TextMeshPro>();
            ScreenLabel(status, x, y + 1.44f, 0.58f, new Color32(241, 216, 146, 255));
            ScreenLabel(structure, x, y + 0.90f, 0.48f, new Color32(235, 251, 225, 255));
            ScreenLabel(result, x, y - 1.12f, 0.96f, new Color32(189, 228, 225, 255));
            BoxCollider2D reach = Point(station).GetComponent<BoxCollider2D>();
            reach.offset = new Vector2(x, y);
            reach.size = new Vector2(width, 4.8f);
            var presenter = Point(station).GetComponent<ReactionSetupResultPresenter>();
            Assign(presenter, "structureReadout", structure);
            Bind<ReactionSetupResultPresenter>(station, "resultStructure", Display + "ResultStructure");
            Bind<ReactionSetupResultPresenter>(station, "targetStructure", target);
            Bind<ReactionSetupResultPresenter>(station, "methylBenzoateStructure", "room4MethylBenzoate");
            presenter.Refresh();
        }

        private void SetScreen(string name, Color tint)
        {
            var screen = Point(Display + name).GetComponent<SpriteRenderer>();
            screen.sprite = sprites["functionGroupsAsset_1"];
            screen.color = tint;
            screen.transform.localPosition = Vector3.up * 0.05f;
            screen.transform.localScale = new Vector3(5.12f / screen.sprite.bounds.size.x,
                3.94f / screen.sprite.bounds.size.y, 1f);
            screen.sortingOrder = 4;
        }

        private static void ScreenLabel(TextMeshPro label, float x, float y, float height, Color color)
        {
            label.rectTransform.anchoredPosition = new Vector2(x, y);
            label.rectTransform.sizeDelta = new Vector2(4.68f, height);
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSize = 3.25f;
            label.fontSizeMin = 2.25f;
            label.fontSizeMax = 3.25f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.GetComponent<MeshRenderer>().sortingOrder = 8;
        }

        private void Jar(string name, string mini, string inspection)
        {
            string path = Reagents + name;
            Fit(path + "/BottleBox", mini, 0.85f, 0, 0, 6);
            Hide(path + "/BottleNeck");
            Hide(path + "/BottleCap");
            Off(path + "/ReagentLabel");
            Trigger(path);
            Bind<ReactionSetupReagent>(path, "tabletopArt", mini);
            Bind<ReactionSetupReagent>(path, "inspectionArt", inspection);
        }

        private void Button(string name, string idle, string pressed)
        {
            string path = Rig + name;
            Bind<ReactionSetupControl>(path, "buttonArt", path + "/ControlBox");
            Bind<ReactionSetupControl>(path, "idleButton", idle);
            Bind<ReactionSetupControl>(path, "pressedButton", pressed);
        }

        private BoxCollider2D Worktop(string name, string sprite, float height, float x, float y)
        {
            Transform parent = Point("ReagentShelf");
            Transform top = parent.Find(name);
            if (top == null)
            {
                top = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D)).transform;
                top.SetParent(parent, false);
            }
            SpriteRenderer renderer = top.GetComponent<SpriteRenderer>();
            Art(renderer, sprites[sprite], height, x, y, 3);
            BoxCollider2D body = top.GetComponent<BoxCollider2D>();
            Bounds bounds = renderer.sprite.bounds;
            body.size = new Vector2(bounds.size.x * 0.83f, bounds.size.y * 0.39f);
            body.offset = (Vector2)bounds.center + Vector2.up * (bounds.size.y * 0.19f);
            return body;
        }

        private Transform Point(string path) => path.Length == 0 ? bay : bay.Find(path);

        private void Move(string path, float x, float y) => Point(path).localPosition = new Vector3(x, y);

        private void MoveWorldLabel(string path, float x, float y) =>
            ((RectTransform)Point(path)).anchoredPosition = new Vector2(x, y);

        private void LabelBounds(string path, float y, float height)
        {
            RectTransform rect = (RectTransform)Point(path);
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
            rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
        }

        private void Trigger(string path) => Point(path).GetComponent<BoxCollider2D>().isTrigger = true;

        private void Fit(string path, string sprite, float height, float x, float y, int order) =>
            Art(Point(path).GetComponent<SpriteRenderer>(), sprites[sprite], height, x, y, order);

        private static void Art(SpriteRenderer renderer, Sprite sprite, float height, float x, float y, int order)
        {
            renderer.sprite = sprite;
            renderer.color = Color.white;
            renderer.sortingOrder = order;
            float scale = height / sprite.bounds.size.y;
            renderer.transform.localScale = new Vector3(scale, scale, 1);
            renderer.transform.localPosition = (Vector3)new Vector2(x, y) - sprite.bounds.center * scale;
        }

        private void Hide(string path) => Point(path).GetComponent<Renderer>().enabled = false;
        private void Off(string path) => Point(path).gameObject.SetActive(false);
        private void Paint(string path, float r, float g, float b, float a) =>
            Point(path).GetComponent<SpriteRenderer>().color = new Color(r, g, b, a);

        private void Bind<T>(string path, string field, string source) where T : Component =>
            Assign(Point(path).GetComponent<T>(), field, sprites.TryGetValue(source, out Sprite sprite)
                ? sprite : Point(source).GetComponent<SpriteRenderer>());

        private static void Assign(Component component, string field, Object value)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
