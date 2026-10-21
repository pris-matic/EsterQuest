using System.Collections.Generic;
using NUnit.Framework;

public sealed class AspirinCaseRulesTests
{
    private static Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice> Correct()
    {
        return new Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice>
        {
            { AspirinEvidenceStation.Structure, AspirinEvidenceChoice.StructureIsolatedAspirin },
            { AspirinEvidenceStation.Reaction, AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm },
            { AspirinEvidenceStation.Isolation, AspirinEvidenceChoice.IsolationCoolFilterSolid },
            { AspirinEvidenceStation.Application, AspirinEvidenceChoice.ApplicationResearchCandidate }
        };
    }

    [Test]
    public void AllFourAcceptedChoicesPass()
    {
        AspirinCaseReview review = AspirinCaseRules.Evaluate(Correct());
        Assert.That(review.Status, Is.EqualTo(AspirinReviewStatus.Accepted));
    }

    [TestCase(AspirinEvidenceStation.Structure, AspirinEvidenceChoice.StructureCrudeAspirin)]
    [TestCase(AspirinEvidenceStation.Structure, AspirinEvidenceChoice.StructureSalicylicAcid)]
    [TestCase(AspirinEvidenceStation.Structure, AspirinEvidenceChoice.StructureMethylSalicylate)]
    [TestCase(AspirinEvidenceStation.Reaction, AspirinEvidenceChoice.ReactionFischerWater)]
    [TestCase(AspirinEvidenceStation.Reaction, AspirinEvidenceChoice.ReactionWrongDonor)]
    [TestCase(AspirinEvidenceStation.Reaction, AspirinEvidenceChoice.ReactionMissingConditions)]
    [TestCase(AspirinEvidenceStation.Isolation, AspirinEvidenceChoice.IsolationFilterFirst)]
    [TestCase(AspirinEvidenceStation.Isolation, AspirinEvidenceChoice.IsolationFiltrate)]
    [TestCase(AspirinEvidenceStation.Isolation, AspirinEvidenceChoice.IsolationAppearanceMeansPure)]
    [TestCase(AspirinEvidenceStation.Application, AspirinEvidenceChoice.ApplicationSameAsSalicylic)]
    [TestCase(AspirinEvidenceStation.Application, AspirinEvidenceChoice.ApplicationScentProof)]
    [TestCase(AspirinEvidenceStation.Application, AspirinEvidenceChoice.ApplicationReadyForPatients)]
    public void EveryDecoyIdentifiesItsOwnStationAndChoice(
        AspirinEvidenceStation station, AspirinEvidenceChoice choice)
    {
        var selected = Correct();
        selected[station] = choice;
        AspirinCaseReview review = AspirinCaseRules.Evaluate(selected);
        Assert.That(review.Status, Is.EqualTo(AspirinReviewStatus.Wrong));
        Assert.That(review.Station, Is.EqualTo(station));
        Assert.That(review.Choice, Is.EqualTo(choice));
    }

    [Test]
    public void FirstMissingStationIsNamedBeforeWrongChoice()
    {
        var selected = Correct();
        selected[AspirinEvidenceStation.Structure] = AspirinEvidenceChoice.StructureSalicylicAcid;
        selected.Remove(AspirinEvidenceStation.Reaction);
        selected.Remove(AspirinEvidenceStation.Application);
        AspirinCaseReview review = AspirinCaseRules.Evaluate(selected);
        Assert.That(review.Status, Is.EqualTo(AspirinReviewStatus.Incomplete));
        Assert.That(review.Station, Is.EqualTo(AspirinEvidenceStation.Reaction));
        Assert.That(review.Choice, Is.EqualTo(AspirinEvidenceChoice.None));
    }

    [Test]
    public void WrongCompleteCaseUsesStableStationOrder()
    {
        var selected = Correct();
        selected[AspirinEvidenceStation.Reaction] = AspirinEvidenceChoice.ReactionFischerWater;
        selected[AspirinEvidenceStation.Structure] = AspirinEvidenceChoice.StructureCrudeAspirin;
        AspirinCaseReview review = AspirinCaseRules.Evaluate(selected);
        Assert.That(review.Station, Is.EqualTo(AspirinEvidenceStation.Structure));
    }

    [Test]
    public void CrossStationChoiceIsRejected()
    {
        Assert.That(AspirinCaseRules.IsChoiceForStation(
            AspirinEvidenceStation.Structure, AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm), Is.False);
        var selected = Correct();
        selected[AspirinEvidenceStation.Structure] = AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm;
        AspirinCaseReview review = AspirinCaseRules.Evaluate(selected);
        Assert.That(review.Status, Is.EqualTo(AspirinReviewStatus.Wrong));
        Assert.That(review.Station, Is.EqualTo(AspirinEvidenceStation.Structure));
        Assert.That(review.Choice, Is.EqualTo(AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm));
    }

    [Test]
    public void NullOrEmptySelectionsAreIncomplete()
    {
        AspirinCaseReview nullReview = AspirinCaseRules.Evaluate(null);
        AspirinCaseReview emptyReview = AspirinCaseRules.Evaluate(
            new Dictionary<AspirinEvidenceStation, AspirinEvidenceChoice>());
        Assert.That(nullReview.Status, Is.EqualTo(AspirinReviewStatus.Incomplete));
        Assert.That(emptyReview.Status, Is.EqualTo(AspirinReviewStatus.Incomplete));
        Assert.That(nullReview.Station, Is.EqualTo(AspirinEvidenceStation.Structure));
        Assert.That(emptyReview.Station, Is.EqualTo(AspirinEvidenceStation.Structure));
    }
}
