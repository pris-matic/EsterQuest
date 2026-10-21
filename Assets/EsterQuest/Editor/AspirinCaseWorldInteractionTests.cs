using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;

public sealed class AspirinCaseWorldInteractionTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private AspirinCaseController2D controller;
    private TextMeshPro[] slots;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Room 6 case fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            BindingFlags.Instance | BindingFlags.NonPublic).Invoke(progress, null);
        progress.SetCurrentLocation("room6", "room6_level1");
        controller = Child("Case").AddComponent<AspirinCaseController2D>();
        slots = new TextMeshPro[4];
        for (int i = 0; i < slots.Length; i++)
            slots[i] = Child("Slot " + i).AddComponent<TextMeshPro>();
        controller.Configure(slots);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
    }

    [Test]
    public void SelectingAndReplacingOneCardPreservesOtherTableSlots()
    {
        Assert.That(controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.StructureIsolatedAspirin), Is.True);
        Assert.That(controller.TrySelect(AspirinEvidenceStation.Reaction,
            AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm), Is.True);
        string reactionSlot = slots[1].text;
        Assert.That(controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.StructureCrudeAspirin), Is.True);
        Assert.That(controller.GetSelection(AspirinEvidenceStation.Structure),
            Is.EqualTo(AspirinEvidenceChoice.StructureCrudeAspirin));
        Assert.That(slots[0].text, Does.Contain("CRUDE"));
        Assert.That(slots[1].text, Is.EqualTo(reactionSlot));
        Assert.That(slots[2].text, Does.Contain("CHOOSE"));
    }

    [Test]
    public void InvalidChoiceAndStaleRoomCannotChangeState()
    {
        Assert.That(controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm), Is.False);
        Assert.That(controller.GetSelection(AspirinEvidenceStation.Structure),
            Is.EqualTo(AspirinEvidenceChoice.None));
        progress.SetCurrentLocation("room5", "room5_level2");
        Assert.That(controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.StructureIsolatedAspirin), Is.False);
        Assert.That(controller.GetSelection(AspirinEvidenceStation.Structure),
            Is.EqualTo(AspirinEvidenceChoice.None));
    }

    [Test]
    public void ReviewDoesNotCompleteLevelAndAcceptedReviewEmitsOnce()
    {
        int acceptedEvents = 0;
        controller.Reviewed += review =>
        {
            if (review.Status == AspirinReviewStatus.Accepted) acceptedEvents++;
        };
        Assert.That(controller.Review().Status, Is.EqualTo(AspirinReviewStatus.Incomplete));
        controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.StructureSalicylicAcid);
        controller.TrySelect(AspirinEvidenceStation.Reaction,
            AspirinEvidenceChoice.ReactionAnhydrideCatalystWarm);
        controller.TrySelect(AspirinEvidenceStation.Isolation,
            AspirinEvidenceChoice.IsolationCoolFilterSolid);
        controller.TrySelect(AspirinEvidenceStation.Application,
            AspirinEvidenceChoice.ApplicationResearchCandidate);
        Assert.That(controller.Review().Status, Is.EqualTo(AspirinReviewStatus.Wrong));
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False);
        controller.TrySelect(AspirinEvidenceStation.Structure,
            AspirinEvidenceChoice.StructureIsolatedAspirin);
        Assert.That(controller.Review().Status, Is.EqualTo(AspirinReviewStatus.Accepted));
        controller.Review();
        Assert.That(acceptedEvents, Is.EqualTo(1));
        Assert.That(progress.IsLevelCleared("room6_level1"), Is.False,
            "Only Mentor's review narrative can clear the capstone.");
    }

    [Test]
    public void OnlyFocusedCardHighlightsAndSelectionPersistsAfterFocusLeaves()
    {
        var first = Card(AspirinEvidenceChoice.StructureIsolatedAspirin);
        var second = Card(AspirinEvidenceChoice.StructureCrudeAspirin);
        first.Card.SetInteractionFocus(true);
        Assert.That(first.Focus.enabled, Is.True);
        Assert.That(second.Focus.enabled, Is.False);
        first.Card.Interact(null);
        first.Card.SetInteractionFocus(false);
        Assert.That(first.Focus.enabled, Is.False);
        Assert.That(first.Selected.enabled, Is.True);
        Assert.That(second.Selected.enabled, Is.False);
    }

    private (AspirinEvidenceCard2D Card, SpriteRenderer Focus,
        SpriteRenderer Selected) Card(AspirinEvidenceChoice choice)
    {
        var item = Child(choice.ToString());
        var focus = Child("Focus", item.transform).AddComponent<SpriteRenderer>();
        var selected = Child("Selected", item.transform).AddComponent<SpriteRenderer>();
        var card = item.AddComponent<AspirinEvidenceCard2D>();
        card.Configure(controller, AspirinEvidenceStation.Structure, choice,
            choice.ToString(), "Inspect this evidence.", focus, selected);
        return (card, focus, selected);
    }

    private GameObject Child(string name, Transform parent = null)
    {
        var child = new GameObject(name);
        child.transform.SetParent(parent ?? root.transform);
        return child;
    }
}
