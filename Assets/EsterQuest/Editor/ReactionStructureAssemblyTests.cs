using System.Linq;
using NUnit.Framework;
using UnityEditor;

public class ReactionStructureAssemblyTests
{
    [TestCase("ethanoic_acid", 3)]
    [TestCase("propanoic_acid", 4)]
    [TestCase("benzoic_acid", 3)]
    [TestCase("salicylic_acid", 4)]
    public void DockingAnAcidAloneRevealsItsMeaningfulGroups(string acid, int expected)
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.SetAcid(acid), Is.True);
        Assert.That(model.AlcoholId, Is.Empty);
        Assert.That(model.Pieces.Count(piece => piece.SourceId == acid),
            Is.EqualTo(expected));
        Assert.That(model.SelectPiece(0), Is.True,
            "The acid tray can be used before an alcohol is docked.");
    }

    [TestCase("methanol", "–CH3", 3)]
    [TestCase("ethanol", "CH2", 4)]
    [TestCase("propan_1_ol", "CH2", 5)]
    [TestCase("benzyl_alcohol", "CH2", 4)]
    public void DockingAnAlcoholAloneRevealsHydrogenOxygenAndCarbonSide(
        string alcohol, string expectedSide, int expectedGroups)
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.SetAlcohol(alcohol), Is.True);
        Assert.That(model.AcidId, Is.Empty);
        Assert.That(model.Pieces.Count(piece => piece.SourceId == alcohol),
            Is.EqualTo(expectedGroups));
        Assert.That(model.Pieces.Any(piece => piece.Label == expectedSide),
            Is.True);
    }

    [Test]
    public void BothReactantsAndEveryCorrectConnectionAreNeededBeforeRun()
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.SetAcid("ethanoic_acid"), Is.True);
        Assert.That(model.SelectPiece(0), Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.ProductAcidSide), Is.True);
        Assert.That(model.CanRun(out _), Is.False,
            "The acid drawing can begin before the alcohol arrives, but cannot run alone.");
        Assert.That(model.SetAlcohol("ethanol"), Is.True);
        PlaceAllCorrectly(model);
        Assert.That(model.CanRun(out _), Is.True);
    }

    [Test]
    public void WrongWaterProvenanceCannotProduceAnEster()
    {
        var model = new ReactionStructureAssembly();
        model.LoadPair("salicylic_acid", "methanol");
        PlaceAllCorrectly(model);
        Assert.That(model.CanRun(out _), Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.WaterOH), Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.ProductPhenolicOH), Is.True);
        Assert.That(model.SelectPiece(model.Pieces.ToList().FindIndex(piece =>
            piece.Role == ReactionStructurePieceRole.PhenolicOH)),
            Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.WaterOH), Is.True);
        Assert.That(model.SelectPiece(model.Pieces.ToList().FindIndex(piece =>
            piece.Role == ReactionStructurePieceRole.CarboxylOH)),
            Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.ProductPhenolicOH),
            Is.True);
        Assert.That(model.CanRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("carboxyl"));
    }

    [Test]
    public void ChangingOneDockKeepsOnlyTheOtherSidesPlacements()
    {
        var model = new ReactionStructureAssembly();
        model.LoadPair("ethanoic_acid", "ethanol");
        PlaceAllCorrectly(model);
        Assert.That(model.SetAcid("propanoic_acid"), Is.True);
        Assert.That(model.AcidId, Is.EqualTo("propanoic_acid"));
        Assert.That(model.AlcoholId, Is.EqualTo("ethanol"));
        Assert.That(model.PlacedCount, Is.EqualTo(4));
        Assert.That(model.GetPieceAt(ReactionStructureSocket.ProductOxygen),
            Is.GreaterThanOrEqualTo(0));
        Assert.That(model.GetPieceAt(ReactionStructureSocket.ProductAcidSide),
            Is.EqualTo(-1));
        Assert.That(model.CanRun(out _), Is.False);
    }

    [Test]
    public void ChangingOneDockRetainsOnlyAnUnchangedSidesCarriedPiece()
    {
        var model = new ReactionStructureAssembly();
        model.LoadPair("ethanoic_acid", "ethanol");
        int alcoholH = model.Pieces.ToList().FindIndex(piece =>
            piece.Role == ReactionStructurePieceRole.AlcoholH);
        Assert.That(model.SelectPiece(alcoholH), Is.True);
        Assert.That(model.SetAcid("propanoic_acid"), Is.True);
        Assert.That(model.SelectedPieceIndex, Is.GreaterThanOrEqualTo(0));
        Assert.That(model.Pieces[model.SelectedPieceIndex].Role,
            Is.EqualTo(ReactionStructurePieceRole.AlcoholH));

        Assert.That(model.SelectPiece(model.SelectedPieceIndex), Is.True);
        int acidSide = model.Pieces.ToList().FindIndex(piece =>
            piece.Role == ReactionStructurePieceRole.AcidSide);
        Assert.That(model.SelectPiece(acidSide), Is.True);
        Assert.That(model.SetAcid("ethanoic_acid"), Is.True);
        Assert.That(model.SelectedPieceIndex, Is.EqualTo(-1),
            "a fragment from a replaced cart must not remain carried");
    }

    [Test]
    public void RemovingAPlacedGroupAllowsAnEditableCorrection()
    {
        var model = new ReactionStructureAssembly();
        model.LoadPair("ethanoic_acid", "ethanol");
        PlaceAllCorrectly(model);
        int oxygen = model.GetPieceAt(ReactionStructureSocket.ProductOxygen);
        Assert.That(model.UseSocket(ReactionStructureSocket.ProductOxygen), Is.True);
        Assert.That(model.CanRun(out _), Is.False);
        Assert.That(model.SelectPiece(oxygen), Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.WaterH), Is.False,
            "An occupied socket must not silently discard a group.");
        Assert.That(model.UseSocket(ReactionStructureSocket.ProductOxygen), Is.True);
        Assert.That(model.CanRun(out _), Is.True);
    }

    [Test]
    public void GuidedLevelLocksItsPlacedBackboneAndAutomaticallyShowsWater()
    {
        var model = new ReactionStructureAssembly();
        model.SetGuidanceLevel(1);
        Assert.That(model.SetAcid("ethanoic_acid"), Is.True);
        Assert.That(model.SetAlcohol("ethanol"), Is.True);
        Assert.That(model.CanRun(out string missingReason), Is.False);
        Assert.That(missingReason, Does.Not.Contain("water"));
        foreach (ReactionStructureSocket socket in new[] {
            ReactionStructureSocket.ProductCarbonyl,
            ReactionStructureSocket.ProductOxygen,
            ReactionStructureSocket.WaterOH,
            ReactionStructureSocket.WaterH })
        {
            Assert.That(model.GetPieceAt(socket), Is.GreaterThanOrEqualTo(0),
                socket.ToString());
            Assert.That(model.IsFixedSocket(socket), Is.True, socket.ToString());
            Assert.That(model.UseSocket(socket), Is.False,
                "a preplaced group must not detach: " + socket);
        }
        PlaceAllCorrectly(model);
        Assert.That(model.CanRun(out _), Is.True);
    }

    [TestCase(2)]
    [TestCase(3)]
    public void LaterLevelsRequireManualWaterButAllowCorrections(int level)
    {
        var model = new ReactionStructureAssembly();
        model.SetGuidanceLevel(level);
        Assert.That(model.LoadPair("ethanoic_acid", "ethanol"), Is.True);
        Assert.That(model.GetPieceAt(ReactionStructureSocket.WaterOH), Is.EqualTo(-1));
        Assert.That(model.GetPieceAt(ReactionStructureSocket.WaterH), Is.EqualTo(-1));
        int index = model.Pieces.ToList().FindIndex(piece =>
            piece.Role == ReactionStructurePieceRole.CarboxylOH);
        Assert.That(model.SelectPiece(index), Is.True);
        Assert.That(model.UseSocket(ReactionStructureSocket.WaterOH), Is.True);
        Assert.That(model.IsFixedSocket(ReactionStructureSocket.WaterOH), Is.False);
        Assert.That(model.UseSocket(ReactionStructureSocket.WaterOH), Is.True);
    }

    [TestCase(1, 2)]
    [TestCase(2, 4)]
    [TestCase(3, 6)]
    public void EveryAuthoredPairCanMakeItsOwnConnectedProduct(int bay, int recipeCount)
    {
        var definition = AssetDatabase.LoadAssetAtPath<ReactionPuzzleDefinition>(
            $"Assets/EsterQuest/Data/Esterification/Room3Level{bay}.asset");
        Assert.That(definition.transformations.Length, Is.EqualTo(recipeCount));
        foreach (var recipe in definition.transformations)
        {
            var model = new ReactionStructureAssembly();
            model.SetGuidanceLevel(bay);
            Assert.That(model.LoadPair(recipe.reactantComponentIds[0], recipe.reactantComponentIds[1]), Is.True);
            PlaceAllCorrectly(model);
            Assert.That(model.CanRun(out string reason), Is.True,
                $"{recipe.productComponentIds[0]}: {reason}");
        }
    }

    [Test]
    public void SwappedOxygenAndCarbonylBlockACompleteAssembly()
    {
        var model = new ReactionStructureAssembly();
        Assert.That(model.LoadPair("ethanoic_acid", "ethanol"), Is.True);
        for (int i = 0; i < model.Pieces.Count; i++)
        {
            var role = model.Pieces[i].Role;
            var socket = role switch
            {
                ReactionStructurePieceRole.Carbonyl => ReactionStructureSocket.ProductOxygen,
                ReactionStructurePieceRole.AlcoholOxygen => ReactionStructureSocket.ProductCarbonyl,
                _ => SocketFor(role)
            };
            Assert.That(model.SelectPiece(i), Is.True);
            Assert.That(model.UseSocket(socket), Is.True);
        }
        Assert.That(model.HasCompleteAttempt, Is.True);
        Assert.That(model.CanRun(out string reason), Is.False);
        Assert.That(reason, Does.Contain("carbonyl"));
    }

    internal static void PlaceAllCorrectly(ReactionStructureAssembly model)
    {
        for (int index = 0; index < model.Pieces.Count; index++)
        {
            if (model.IsPlaced(index)) continue;
            Assert.That(model.SelectPiece(index), Is.True);
            Assert.That(model.UseSocket(SocketFor(model.Pieces[index].Role)), Is.True);
        }
    }

    internal static ReactionStructureSocket SocketFor(ReactionStructurePieceRole role)
    {
        switch (role)
        {
            case ReactionStructurePieceRole.AcidSide:
                return ReactionStructureSocket.ProductAcidSide;
            case ReactionStructurePieceRole.Carbonyl:
                return ReactionStructureSocket.ProductCarbonyl;
            case ReactionStructurePieceRole.CarboxylOH:
                return ReactionStructureSocket.WaterOH;
            case ReactionStructurePieceRole.PhenolicOH:
                return ReactionStructureSocket.ProductPhenolicOH;
            case ReactionStructurePieceRole.AlcoholH:
                return ReactionStructureSocket.WaterH;
            case ReactionStructurePieceRole.AlcoholOxygen:
                return ReactionStructureSocket.ProductOxygen;
            case ReactionStructurePieceRole.AcidTail:
                return ReactionStructureSocket.ProductAcidTail;
            case ReactionStructurePieceRole.AlcoholTail:
                return ReactionStructureSocket.ProductAlcoholTail;
            case ReactionStructurePieceRole.AlcoholEnd:
                return ReactionStructureSocket.ProductAlcoholEnd;
            default:
                return ReactionStructureSocket.ProductAlcoholSide;
        }
    }
}
