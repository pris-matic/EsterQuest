using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public sealed class ReactionStructureDiagramLayoutTests
{
    [TestCase("methanol", null, 1)]
    [TestCase("ethanol", "CH3", 2)]
    [TestCase("propan_1_ol", "CH2", 3)]
    [TestCase("benzyl_alcohol", "C6H5", 2)]
    public void AlcoholFragmentUsesTheDockedSource(string alcohol, string tail, int tileCount)
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.SetAlcohol(alcohol), Is.True);
        ReactionStructureAssemblyTests.PlaceAllCorrectly(model);

        var root = new GameObject("AlcoholDiagram");
        try
        {
            var diagram = root.AddComponent<ReactionStructureDiagram2D>();
            diagram.Refresh(model, 3, null);
            Transform drawing = root.transform.Find("DrawnMolecule");
            Transform first = drawing.Find("Tile_ProductAlcoholSide");
            Transform second = drawing.Find("Tile_ProductAlcoholTail");
            Transform third = drawing.Find("Tile_ProductAlcoholEnd");
            Assert.That(first, Is.Not.Null);
            Assert.That(second != null, Is.EqualTo(tileCount >= 2));
            Assert.That(third != null, Is.EqualTo(tileCount == 3));
            if (second != null)
            {
                Assert.That(second.localPosition.x, Is.GreaterThan(first.localPosition.x));
                Assert.That(second.localPosition.y, Is.LessThan(first.localPosition.y));
                Assert.That(drawing.GetComponentsInChildren<TMP_Text>()
                    .Any(label => label.text == tail && label.transform.position == second.position), Is.True);
                Assert.That(Touches(first.localPosition, second.localPosition,
                    ReactionStructureDiagramLayout.ProductHeight), Is.True);
            }
            else Assert.That(drawing.Find("Formula_CH3"), Is.Not.Null);
            if (third != null)
                Assert.That(Touches(second.localPosition, third.localPosition,
                    ReactionStructureDiagramLayout.ProductHeight), Is.True);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase("benzoic_acid", "C6H5", false)]
    [TestCase("salicylic_acid", "C6H4", true)]
    public void AromaticFormulaKeepsItsInsetLinesAndCorrectAttachments(
        string acid, string formula, bool hasPhenolicOh)
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.SetAcid(acid), Is.True);
        Place(model, ReactionStructurePieceRole.AcidSide, ReactionStructureSocket.ProductAcidSide);
        Place(model, ReactionStructurePieceRole.Carbonyl, ReactionStructureSocket.ProductCarbonyl);
        if (hasPhenolicOh)
            Place(model, ReactionStructurePieceRole.PhenolicOH, ReactionStructureSocket.ProductPhenolicOH);

        var root = new GameObject("AromaticDiagram");
        try
        {
            var diagram = root.AddComponent<ReactionStructureDiagram2D>();
            diagram.Refresh(model, 3, null);
            Transform drawing = root.transform.Find("DrawnMolecule");
            Transform ring = drawing.Find("Tile_ProductAcidSide");
            Assert.That(drawing.Find("Formula_" + formula).localPosition, Is.EqualTo(ring.localPosition));
            Assert.That(drawing.GetComponentsInChildren<LineRenderer>().Count(line => line.name == "RingLine"),
                Is.EqualTo(3));
            Transform carbonyl = drawing.Find("Tile_ProductCarbonyl");
            float height = ReactionStructureDiagramLayout.ProductHeight;
            Assert.That(Touches(ring.localPosition, carbonyl.localPosition, height), Is.True);
            Transform phenolic = drawing.Find("Tile_ProductPhenolicOH");
            Assert.That(phenolic != null, Is.EqualTo(hasPhenolicOh));
            if (hasPhenolicOh)
            {
                Assert.That(Touches(phenolic.localPosition, ring.localPosition, height), Is.True);
                Assert.That(Touches(phenolic.localPosition, carbonyl.localPosition, height), Is.False);
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void GuideAndPlacedPiecesUseTileEdgesAndOnlyInternalStrokes()
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.LoadPair("ethanoic_acid", "propan_1_ol"), Is.True);
        var root = new GameObject("GuidedDiagram");
        try
        {
            var diagram = root.AddComponent<ReactionStructureDiagram2D>();
            diagram.Refresh(model, 2, null);
            Transform drawing = root.transform.Find("DrawnMolecule");
            Transform carbonyl = drawing.Find("Tile_ProductCarbonyl");
            Transform oxygen = drawing.Find("Tile_ProductOxygen");
            Vector3 carbonylCenter = carbonyl.localPosition;
            Assert.That(Touches(carbonylCenter, oxygen.localPosition,
                ReactionStructureDiagramLayout.ProductHeight), Is.True);
            Assert.That(drawing.GetComponentsInChildren<LineRenderer>().Select(line => line.name),
                Is.All.EqualTo("CarbonylDoubleBond"));

            Place(model, ReactionStructurePieceRole.Carbonyl, ReactionStructureSocket.ProductCarbonyl);
            Place(model, ReactionStructurePieceRole.AlcoholOxygen, ReactionStructureSocket.ProductOxygen);
            diagram.Refresh(model, 2, null);
            Assert.That(drawing.Find("Tile_ProductCarbonyl").localPosition, Is.EqualTo(carbonylCenter));
            Assert.That(drawing.GetComponentsInChildren<LineRenderer>().Select(line => line.name),
                Is.All.EqualTo("CarbonylDoubleBond"));
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void WrongGroupRemainsVisibleAndCorrectableBeforeRunning()
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.LoadPair("ethanoic_acid", "ethanol"), Is.True);
        Place(model, ReactionStructurePieceRole.AlcoholOxygen, ReactionStructureSocket.ProductOxygen);
        Place(model, ReactionStructurePieceRole.AcidSide, ReactionStructureSocket.ProductAlcoholSide);

        var root = new GameObject("WrongPlacement");
        try
        {
            var diagram = root.AddComponent<ReactionStructureDiagram2D>();
            ConfigureTileArt(diagram);
            diagram.Refresh(model, 3, null);
            Transform drawing = root.transform.Find("DrawnMolecule");
            Assert.That(drawing.Find("Formula_CH3"), Is.Not.Null);
            Assert.That(drawing.GetComponentsInChildren<LineRenderer>(), Is.Empty);
            var displaced = drawing.Find("Tile_ProductAlcoholSide").GetComponent<SpriteRenderer>();
            var esterOxygen = drawing.Find("Tile_ProductOxygen").GetComponent<SpriteRenderer>();
            Assert.That(displaced.color, Is.Not.EqualTo(Color.white));
            Assert.That(displaced.bounds.min.x - esterOxygen.bounds.max.x, Is.GreaterThan(0.1f));
            Assert.That(model.CanRun(out _), Is.False);
            Assert.That(model.UseSocket(ReactionStructureSocket.ProductAlcoholSide), Is.True);
            diagram.Refresh(model, 3, null);
            Assert.That(drawing.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "CH3"),
                Is.False, "returning the group removes the live formula");
        }
        finally { Object.DestroyImmediate(root); }
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void AuthoredPairsHaveOnlyTheirIntendedHexContacts(int chamber)
    {
        var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<ReactionPuzzleDefinition>(
            $"Assets/EsterQuest/Data/Esterification/Room3Level{chamber}.asset");
        Assert.That(definition, Is.Not.Null);
        foreach (ReactionTransformationDefinition recipe in definition.transformations)
        {
            var model = new ReactionStructureAssembly();
            Assert.That(model.LoadPair(recipe.reactantComponentIds[0], recipe.reactantComponentIds[1]), Is.True);
            var layout = new ReactionStructureDiagramLayout(model);
            ReactionStructureSocket[] product = model.Pieces.Select(piece =>
                ReactionStructureAssemblyTests.SocketFor(piece.Role)).Where(socket =>
                    socket is not (ReactionStructureSocket.WaterH or ReactionStructureSocket.WaterOH)).ToArray();
            var expected = new HashSet<string>
            {
                Contact(ReactionStructureSocket.ProductAcidSide, ReactionStructureSocket.ProductCarbonyl),
                Contact(ReactionStructureSocket.ProductCarbonyl, ReactionStructureSocket.ProductOxygen),
                Contact(ReactionStructureSocket.ProductOxygen, ReactionStructureSocket.ProductAlcoholSide)
            };
            foreach (ReactionStructureSocket socket in product)
            {
                switch (socket)
                {
                    case ReactionStructureSocket.ProductAcidTail:
                    case ReactionStructureSocket.ProductPhenolicOH:
                        expected.Add(Contact(socket, ReactionStructureSocket.ProductAcidSide));
                        break;
                    case ReactionStructureSocket.ProductAlcoholTail:
                        expected.Add(Contact(socket, ReactionStructureSocket.ProductAlcoholSide));
                        break;
                    case ReactionStructureSocket.ProductAlcoholEnd:
                        expected.Add(Contact(socket, ReactionStructureSocket.ProductAlcoholTail));
                        break;
                }
            }

            var actual = new List<string>();
            for (int i = 0; i < product.Length; i++)
                for (int j = i + 1; j < product.Length; j++)
                    if (Touches(layout.CenterAt(product[i]), layout.CenterAt(product[j]),
                        ReactionStructureDiagramLayout.ProductHeight))
                        actual.Add(Contact(product[i], product[j]));
            Assert.That(actual, Is.EquivalentTo(expected), string.Join(" + ", recipe.reactantComponentIds));
            Vector2 water = layout.CenterAt(ReactionStructureSocket.WaterOH);
            Vector2 hydrogen = layout.CenterAt(ReactionStructureSocket.WaterH);
            Assert.That(Touches(water, hydrogen, ReactionStructureDiagramLayout.WaterHeight), Is.True);
            Assert.That(product.All(socket =>
                !Touches(layout.CenterAt(socket), water, ReactionStructureDiagramLayout.ProductHeight) &&
                !Touches(layout.CenterAt(socket), hydrogen, ReactionStructureDiagramLayout.ProductHeight)), Is.True);
        }
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void EveryEditableSocketSeparatesAMisplacedTileFromItsNeighbors(int chamber)
    {
        var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<ReactionPuzzleDefinition>(
            $"Assets/EsterQuest/Data/Esterification/Room3Level{chamber}.asset");
        Assert.That(definition, Is.Not.Null);
        var root = new GameObject("Misplaced tile coverage");
        try
        {
            var diagram = root.AddComponent<ReactionStructureDiagram2D>();
            ConfigureTileArt(diagram);
            foreach (ReactionTransformationDefinition recipe in definition.transformations)
            {
                var model = new ReactionStructureAssembly();
                model.SetGuidanceLevel(chamber);
                Assert.That(model.LoadPair(recipe.reactantComponentIds[0], recipe.reactantComponentIds[1]), Is.True);
                ReactionStructureSocket[] sockets = model.Pieces
                    .Select(piece => ReactionStructureAssemblyTests.SocketFor(piece.Role)).ToArray();
                ReactionStructureSocket[] editable = sockets.Where(socket => !model.IsFixedSocket(socket)).ToArray();
                Assert.That(editable.Length, Is.GreaterThan(1));

                for (int i = 0; i < editable.Length; i++)
                {
                    ReactionStructureSocket socket = editable[i];
                    ReactionStructureSocket wrongSource = editable[(i + 1) % editable.Length];
                    ReactionStructurePieceRole wrongRole = model.Pieces.First(piece =>
                        ReactionStructureAssemblyTests.SocketFor(piece.Role) == wrongSource).Role;
                    Place(model, wrongRole, socket);
                    var layout = diagram.Refresh(model, chamber, null);
                    Transform drawing = root.transform.Find("DrawnMolecule");
                    Bounds wrong = drawing.Find("Tile_" + socket).GetComponent<SpriteRenderer>().bounds;
                    Assert.That(Vector2.Distance(wrong.center, layout.CenterAt(socket)), Is.LessThan(0.001f));
                    foreach (ReactionStructureSocket neighbor in sockets.Where(item => item != socket))
                    {
                        Bounds other = drawing.Find("Tile_" + neighbor).GetComponent<SpriteRenderer>().bounds;
                        float combinedHeight = (wrong.size.y + other.size.y) * 0.5f;
                        Assert.That(Touches(wrong.center, other.center, combinedHeight), Is.False,
                            $"{string.Join(" + ", recipe.reactantComponentIds)}: {wrongRole} in {socket} touches {neighbor}.");
                    }

                    Assert.That(model.UseSocket(socket), Is.True);
                }
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void ConfigureTileArt(ReactionStructureDiagram2D diagram)
    {
        Sprite[] tiles = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
            "Assets/EsterQuest/OwnAssets/Puzzles/hexagons.png").OfType<Sprite>().ToArray();
        diagram.Configure(null, null, tiles.Single(tile => tile.name == "hexagons_0"),
            tiles.Single(tile => tile.name == "hexagons_1"),
            tiles.Single(tile => tile.name == "hexagons_2"));
    }

    private static string Contact(ReactionStructureSocket first, ReactionStructureSocket second) =>
        first < second ? $"{first}/{second}" : $"{second}/{first}";

    private static bool Touches(Vector2 first, Vector2 second, float height)
    {
        Vector2 difference = first - second;
        float pitch = height * ReactionStructureDiagramLayout.VisibleTileFraction;
        float x = Mathf.Abs(difference.x);
        return x <= pitch + 0.02f && Mathf.Abs(difference.y) + x * 0.5f <= pitch + 0.02f;
    }

    private static void Place(ReactionStructureAssembly model,
        ReactionStructurePieceRole role, ReactionStructureSocket socket)
    {
        int index = model.Pieces.ToList().FindIndex(piece => piece.Role == role);
        Assert.That(model.SelectPiece(index), Is.True);
        Assert.That(model.UseSocket(socket), Is.True);
    }
}
