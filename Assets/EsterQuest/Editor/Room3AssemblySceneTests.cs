using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Room3AssemblySceneTests
{
    private const string Path =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";

    [TestCase("Level3-1_ReactantProductSort")]
    [TestCase("Level3-2_EsterModel")]
    [TestCase("Level3-3_SalicylateBridge")]
    public void EveryEsterFitsInsideTheAssemblyWorkSurface(string chamber)
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene, chamber).Find("StructureAssemblyBench");
            var bench = root.GetComponent<ReactionStructureBench2D>();
            var puzzle = root.parent.GetComponentInChildren<ReactionPuzzleController>(true);
            Bounds table = root.Find("MoleculeDiagram/AssemblyTabletop").GetComponent<SpriteRenderer>().bounds;
            var drawing = root.Find("MoleculeDiagram/DrawnMolecule");
            foreach (var recipe in puzzle.Definition.transformations)
            {
                Assert.That(bench.Model.LoadPair(recipe.reactantComponentIds[0], recipe.reactantComponentIds[1]), Is.True);
                bench.Report("Checking tabletop clearance.");
                var tiles = drawing.GetComponentsInChildren<SpriteRenderer>()
                    .Where(face => face.name.StartsWith("Tile_Product", System.StringComparison.Ordinal)).ToArray();
                Assert.That(tiles.Length, Is.GreaterThanOrEqualTo(4), chamber);
                foreach (SpriteRenderer tile in tiles)
                {
                    Assert.That(tile.bounds.min.x, Is.GreaterThan(table.min.x + 0.65f), tile.name);
                    Assert.That(tile.bounds.max.x, Is.LessThan(table.max.x - 0.65f), tile.name);
                    Assert.That(tile.bounds.max.y, Is.LessThan(table.max.y - 0.34f), tile.name);
                    Assert.That(tile.bounds.min.y, Is.GreaterThan(table.max.y - table.size.y * 0.68f), tile.name);
                }
            }
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void DockedPropylModelShowsSeparateCarbonSlotsAndAnEdgeToEdgeEsterLink()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene, "Level3-2_EsterModel")
                .Find("StructureAssemblyBench");
            var bench = root.GetComponent<ReactionStructureBench2D>();
            Assert.That(bench.Model.LoadPair("ethanoic_acid", "propan_1_ol"), Is.True);
            bench.Report("Both carts docked.");

            Transform drawing = root.Find("MoleculeDiagram/DrawnMolecule");
            Assert.That(drawing.Find("TargetGuide"), Is.Null,
                "The docked pair should share its guide with its playable slots.");
            Assert.That(drawing.Find("Tile_ProductAlcoholTail"), Is.Not.Null);
            Assert.That(drawing.Find("Tile_ProductAlcoholEnd"), Is.Not.Null);
            Assert.That(drawing.Find("Bond_ProductCarbonyl_to_ProductOxygen"), Is.Null);
            Assert.That(drawing.GetComponentsInChildren<LineRenderer>()
                .Count(line => line.name == "CarbonylDoubleBond"), Is.EqualTo(2));
            Assert.That(root.Find("Socket_ProductAlcoholEnd").position,
                Is.EqualTo(drawing.Find("Tile_ProductAlcoholEnd").position));
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void SecondChamberUsesTargetAsPreviewAndThenDrawsTheDockedPairInTheWorkingSlots()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene, "Level3-2_EsterModel")
                .Find("StructureAssemblyBench");
            var bench = root.GetComponent<ReactionStructureBench2D>();
            bench.Report("Ready.");

            Transform diagram = root.Find("MoleculeDiagram/DrawnMolecule");
            SpriteRenderer[] guides = diagram.GetComponentsInChildren<SpriteRenderer>();
            Assert.That(guides.Length, Is.EqualTo(6), "the propyl ethanoate guide tiles");
            Assert.That(guides.All(tile => tile.sprite != null && tile.sprite.name == "hexagons_0"),
                Is.True, "the target should use the artist's neutral hexagon");
            Assert.That(bench.Model.PlacedCount, Is.Zero, "the target is a reference");

            Assert.That(bench.Model.LoadPair("propanoic_acid", "ethanol"), Is.True);
            int acidSide = bench.Model.Pieces.ToList().FindIndex(
                piece => piece.Role == ReactionStructurePieceRole.AcidSide);
            Assert.That(bench.Model.SelectPiece(acidSide), Is.True);
            Assert.That(bench.Model.UseSocket(ReactionStructureSocket.ProductAcidSide), Is.True);
            bench.Report("Alternate acid side placed.");

            Assert.That(diagram.Find("TargetGuide"), Is.Null);
            Assert.That(diagram.Find("Tile_ProductAlcoholEnd"), Is.Null,
                "The ethanol cart has no third carbon.");
            Assert.That(diagram.Find("Tile_ProductAcidTail"), Is.Not.Null,
                "The propanoic acid cart adds a terminal carbon on the acid side.");
            Assert.That(diagram.Find("Tile_ProductAcidSide").position,
                Is.EqualTo(root.Find("Socket_ProductAcidSide").position));
            Assert.That(bench.Model.GetPieceAt(ReactionStructureSocket.WaterOH), Is.EqualTo(-1));
            Assert.That(bench.Model.GetPieceAt(ReactionStructureSocket.WaterH), Is.EqualTo(-1));
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void FirstChamberDrawsFixedBackboneAndSeparateWaterGroupAsCartsArrive()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene, "Level3-1_ReactantProductSort")
                .Find("StructureAssemblyBench");
            var bench = root.GetComponent<ReactionStructureBench2D>();
            bench.Model.SetGuidanceLevel(1);
            Assert.That(bench.Model.SetAcid("ethanoic_acid"), Is.True);
            bench.Report("Acid docked.");

            Transform drawing = root.Find("MoleculeDiagram/DrawnMolecule");
            Assert.That(drawing.Find("Tile_ProductCarbonyl").GetComponent<SpriteRenderer>().sprite.name,
                Is.EqualTo("hexagons_1"));
            Assert.That(drawing.Find("Bond_WaterOH_to_WaterH"), Is.Null);
            Assert.That(drawing.Find("Tile_WaterH"), Is.Null);

            Assert.That(bench.Model.SetAlcohol("ethanol"), Is.True);
            bench.Report("Both carts docked.");
            foreach (var socket in new[] { ReactionStructureSocket.ProductCarbonyl,
                         ReactionStructureSocket.ProductOxygen, ReactionStructureSocket.WaterOH,
                         ReactionStructureSocket.WaterH })
            {
                var control = root.Find("Socket_" + socket).GetComponent<ReactionStructureWorldControl2D>();
                Assert.That(control.PromptText, Does.Contain("fixed"));
                var face = drawing.Find("Tile_" + socket).GetComponent<SpriteRenderer>();
                Assert.That(face.sprite.name, Is.Not.EqualTo("hexagons_0"));
                Assert.That(Vector2.Distance(control.transform.position, face.bounds.center), Is.LessThan(0.001f));
            }
            var waterOh = drawing.Find("Tile_WaterOH").GetComponent<SpriteRenderer>();
            var waterH = drawing.Find("Tile_WaterH").GetComponent<SpriteRenderer>();
            float waterPitch = ReactionStructureDiagramLayout.WaterHeight *
                ReactionStructureDiagramLayout.VisibleTileFraction;
            Assert.That(waterH.bounds.center.x - waterOh.bounds.center.x,
                Is.EqualTo(waterPitch).Within(0.001f));
            Assert.That(drawing.Find("Bond_WaterOH_to_WaterH"), Is.Null);
            Transform used = root.Find("LooseGroup_CarboxylOH");
            Assert.That(used.Find("Tile").GetComponent<SpriteRenderer>().sprite.name, Is.EqualTo("hexagons_0"));
            Assert.That(used.Find("Caption").GetComponent<TMP_Text>().text, Does.Not.Contain("PLACED"));
            Assert.That(bench.Model.PlacedCount, Is.EqualTo(4));
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void ThreeChambersUseIndependentTraysAndCentralDiagram()
    {
        Scene scene = Open(out bool opened);
        try
        {
            foreach (string name in new[] {
                "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
                "Level3-3_SalicylateBridge" })
            {
                Transform chamber = FindChamber(scene, name);
                Transform benchRoot = chamber.Find("StructureAssemblyBench");
                Assert.That(benchRoot, Is.Not.Null, name);
                ReactionStructureBench2D bench =
                    benchRoot.GetComponent<ReactionStructureBench2D>();
                Assert.That(bench, Is.Not.Null, name);
                Assert.That(chamber.GetComponentInChildren<ReactionPuzzleController>(true)
                    .StructureBench, Is.SameAs(bench), name);
                Assert.That(benchRoot.Find("AcidTrayHeading"), Is.Not.Null, name);
                Assert.That(benchRoot.Find("AlcoholTrayHeading"), Is.Not.Null, name);
                Assert.That(benchRoot.Find("MoleculeDiagram")
                    .GetComponent<ReactionStructureDiagram2D>(), Is.Not.Null, name);
                ReactionStructureWorldControl2D[] controls = benchRoot
                    .GetComponentsInChildren<ReactionStructureWorldControl2D>(true);
                Assert.That(controls.Any(item =>
                    item.Kind == ReactionStructureControlKind.SplitAcid ||
                    item.Kind == ReactionStructureControlKind.SplitAlcohol),
                    Is.False, name);
                Assert.That(controls.Count(item =>
                    item.Kind == ReactionStructureControlKind.Piece),
                    Is.EqualTo(7), name);
                Assert.That(controls.Count(item =>
                    item.Kind == ReactionStructureControlKind.Socket),
                    Is.EqualTo(name == "Level3-3_SalicylateBridge" ? 7 : 6), name);
                Assert.That(controls.All(item =>
                    item.GetComponent<BoxCollider2D>().isTrigger), Is.True,
                    name + " E controls");
                Assert.That(chamber.Find("RunReactionModel/HeaterStateLabel"),
                    Is.Null, name);
                Assert.That(chamber.Find("RunReactionModel/ActionLabel")
                    .GetComponent<TMP_Text>().text, Is.EqualTo("RUN MODEL"), name);
            }
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void BondPointsOccupyMolecularPositionsInsteadOfOneAnswerRow()
    {
        Scene scene = Open(out bool opened);
        try
        {
            foreach (string name in new[] {
                "Level3-1_ReactantProductSort", "Level3-2_EsterModel",
                "Level3-3_SalicylateBridge" })
            {
                Transform root = FindChamber(scene, name)
                    .Find("StructureAssemblyBench");
                root.GetComponent<ReactionStructureBench2D>().Report("Ready.");
                Vector3 carbonyl = root.Find("Socket_ProductCarbonyl").position;
                Vector3 oxygen = root.Find("Socket_ProductOxygen").position;
                Vector3 acid = root.Find("Socket_ProductAcidSide").position;
                Vector3 alcohol = root.Find("Socket_ProductAlcoholSide").position;
                Assert.That(carbonyl.y, Is.EqualTo(oxygen.y).Within(0.001f), name);
                Assert.That(acid.y, Is.LessThan(carbonyl.y), name);
                Assert.That(acid.x, Is.LessThan(carbonyl.x), name);
                Assert.That(alcohol.x, Is.GreaterThan(oxygen.x), name);
                Assert.That(root.Find("Socket_WaterOH").position.y,
                    Is.LessThan(oxygen.y), name);
                Assert.That(root.Find("Socket_WaterH").position.y,
                    Is.LessThan(oxygen.y), name);
                Assert.That(root.Find("MoleculeDiagram").position.x,
                    Is.InRange(acid.x, alcohol.x), name);
            }
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void EachDockRevealsOnlyItsOwnPartsWithoutWaitingForTheOther()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene,
                "Level3-1_ReactantProductSort")
                .Find("StructureAssemblyBench");
            ReactionStructureBench2D bench =
                root.GetComponent<ReactionStructureBench2D>();
            Assert.That(bench.Model.SetAcid("ethanoic_acid"), Is.True);
            bench.Report("Acid docked.");
            Assert.That(root.Find("LooseGroup_AcidSide/Caption")
                .GetComponent<TMP_Text>().text, Does.Contain("CH3"));
            Assert.That(root.Find("LooseGroup_AlcoholSide").gameObject.activeSelf,
                Is.False, "a missing source must leave a blank tray position");
            Assert.That(bench.Model.SelectPiece(0), Is.True);
            Assert.That(bench.Model.SetAlcohol("ethanol"), Is.True);
            bench.Report("Alcohol docked.");
            Assert.That(root.Find("LooseGroup_AlcoholSide").gameObject.activeSelf,
                Is.True);
            Assert.That(root.Find("LooseGroup_AlcoholSide/Caption")
                .GetComponent<TMP_Text>().text, Is.EqualTo("CH2"));
            Assert.That(root.Find("LooseGroup_AlcoholTail/Caption")
                .GetComponent<TMP_Text>().text, Is.EqualTo("CH3"));
            Assert.That(root.Find("LooseGroup_PhenolicOH").gameObject.activeSelf,
                Is.False, "ethanoic acid has no phenolic OH piece");
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void ThirdChamberAllowsAnyRevealedPieceToBePlacedFirst()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene,
                "Level3-3_SalicylateBridge").Find("StructureAssemblyBench");
            ReactionStructureBench2D bench = root.GetComponent<ReactionStructureBench2D>();
            Assert.That(bench.Model.LoadPair("salicylic_acid", "methanol"), Is.True);
            bench.Report("Both sources docked.");
            ReactionStructureWorldControl2D oxygen = root
                .Find("Socket_ProductOxygen")
                .GetComponent<ReactionStructureWorldControl2D>();
            ReactionStructureWorldControl2D water = root
                .Find("Socket_WaterH")
                .GetComponent<ReactionStructureWorldControl2D>();
            Assert.That(oxygen.PromptText,
                Is.EqualTo("Press E to attach or remove a group at this bond point"));
            Assert.That(water.PromptText,
                Is.EqualTo("Press E to attach or remove a group at this bond point"));
            Assert.That(bench.Model.GetPieceAt(
                ReactionStructureSocket.ProductCarbonyl), Is.EqualTo(-1));
            Assert.That(bench.Model.SetAcid("benzoic_acid"), Is.True);
            bench.Report("Changed acid source.");
            Assert.That(root.Find("LooseGroup_PhenolicOH").gameObject.activeSelf,
                Is.False);
            Assert.That(root.Find("Socket_ProductPhenolicOH").gameObject.activeSelf,
                Is.False, "the unused ring position must also go blank");
        }
        finally { Close(scene, opened); }
    }

    [Test]
    public void ChangingDocksShrinksTheWorkingLayoutAndReturnsPiecesFromRemovedSockets()
    {
        Scene scene = Open(out bool opened);
        try
        {
            Transform root = FindChamber(scene, "Level3-3_SalicylateBridge")
                .Find("StructureAssemblyBench");
            var bench = root.GetComponent<ReactionStructureBench2D>();
            ReactionStructureAssembly model = bench.Model;
            Assert.That(model.LoadPair("salicylic_acid", "benzyl_alcohol"), Is.True);
            bench.Report("Both carts docked.");

            Transform drawing = root.Find("MoleculeDiagram/DrawnMolecule");
            Transform alcohol = root.Find("Socket_ProductAlcoholSide");
            float firstCarbonTrigger = alcohol.GetComponent<BoxCollider2D>().size.x;
            Assert.That(ProductTileCount(drawing), Is.EqualTo(6));
            Assert.That(drawing.Find("Tile_ProductAlcoholTail"), Is.Not.Null);
            Assert.That(root.Find("Socket_ProductAlcoholTail").position,
                Is.EqualTo(drawing.Find("Tile_ProductAlcoholTail").position));
            int fragment = model.Pieces.ToList().FindIndex(piece =>
                piece.Role == ReactionStructurePieceRole.AlcoholSide);
            Assert.That(model.SelectPiece(fragment), Is.True);
            Assert.That(model.UseSocket(ReactionStructureSocket.ProductPhenolicOH), Is.True);

            Assert.That(model.SetAcid("benzoic_acid"), Is.True);
            bench.Report("Acid changed.");
            Assert.That(ProductTileCount(drawing), Is.EqualTo(5),
                "even an occupied ring OH socket must disappear for benzoic acid");
            Assert.That(root.Find("Socket_ProductPhenolicOH").gameObject.activeSelf, Is.False);
            Assert.That(model.SelectPiece(model.Pieces.ToList().FindIndex(piece =>
                piece.Role == ReactionStructurePieceRole.AlcoholSide)), Is.True,
                "the fragment should be available when its previous socket disappears");

            Assert.That(model.SetAlcohol("methanol"), Is.True);
            bench.Report("Alcohol changed.");
            Assert.That(ProductTileCount(drawing), Is.EqualTo(4));
            Assert.That(drawing.Find("Tile_ProductAlcoholTail"), Is.Null);
            Assert.That(root.Find("Socket_ProductAlcoholTail").gameObject.activeSelf, Is.False);
            Assert.That(alcohol.position.y, Is.LessThan(root.Find("Socket_ProductOxygen").position.y));
            Assert.That(alcohol.GetComponent<BoxCollider2D>().size.x, Is.EqualTo(firstCarbonTrigger));
            Assert.That(drawing.Find("Tile_WaterOH"), Is.Not.Null);
            Assert.That(drawing.Find("Tile_WaterH"), Is.Not.Null);
        }
        finally { Close(scene, opened); }
    }

    private static int ProductTileCount(Transform drawing) =>
        drawing.Cast<Transform>().Count(item => item.name.StartsWith("Tile_Product"));

    private static Scene Open(out bool opened)
    {
        Scene scene = SceneManager.GetSceneByPath(Path);
        opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(Path,
            OpenSceneMode.Additive);
        return scene;
    }

    private static Transform FindChamber(Scene scene, string name) =>
        scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == name);

    private static void Close(Scene scene, bool opened)
    {
        if (opened && scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }
}
