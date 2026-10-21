using System;
using NUnit.Framework;
using UnityEngine;

public class PurificationConveyorPlaybackTests
{
    [Test]
    public void WorldConveyorHasAVisibleSegmentAndPresenterType()
    {
        Assert.That(Find("PurificationConveyorSegment2D"), Is.Not.Null);
        Assert.That(Find("PurificationConveyorPresenter2D"), Is.Not.Null);
        Assert.That(Find("PurificationWorldSelector2D"), Is.Not.Null);
    }

    [Test]
    public void UnselectedBranchesStayFaintWhenFeedChanges()
    {
        var root = new GameObject("Conveyor display test");
        try
        {
            var display = root.AddComponent<PurificationWorldRoute2D>();
            var chosenObject = new GameObject("Cool branch");
            chosenObject.transform.SetParent(root.transform);
            var chosen = chosenObject.AddComponent<PurificationConveyorSegment2D>();
            chosen.Configure(PurificationPortId.SourceOut, PurificationPortId.CoolIn,
                new[] { Vector2.zero, Vector2.right });
            var otherObject = new GameObject("Direct branch");
            otherObject.transform.SetParent(root.transform);
            var other = otherObject.AddComponent<PurificationConveyorSegment2D>();
            other.Configure(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn,
                new[] { Vector2.zero, Vector2.up });
            display.RegisterSegment(chosen);
            display.RegisterSegment(other);
            var route = new PurificationChainRoute(PurificationChainStage.AspirinIsolation);
            route.TryConnect(PurificationPortId.SourceOut, PurificationPortId.CoolIn, out _);
            display.RefreshRoute(route);
            Assert.That(chosen.IsBright, Is.True);
            Assert.That(other.IsBright, Is.False);
            route.TryConnect(PurificationPortId.SourceOut, PurificationPortId.DirectReceiverIn, out _);
            display.RefreshRoute(route);
            Assert.That(chosen.IsBright, Is.False);
            Assert.That(other.IsBright, Is.True);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [Test]
    public void LongPhysicalRouteShowsRepeatedCrossbarsAndTwoRails()
    {
        var root = new GameObject("Physical conveyor route");
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f), 1f);
        try
        {
            var segment = root.AddComponent<PurificationConveyorSegment2D>();
            segment.SetStyle(sprite, null);
            segment.Configure(PurificationPortId.SourceOut, PurificationPortId.CoolIn,
                new[] { Vector2.zero, new Vector2(4f, 0f) });
            var renderers = root.GetComponentsInChildren<SpriteRenderer>();
            Assert.That(renderers.Length, Is.GreaterThanOrEqualTo(6),
                "A four-unit route should read as a track, not a single line.");
            segment.SetBright(true);
            foreach (SpriteRenderer renderer in renderers)
                Assert.That(renderer.color.a, Is.GreaterThan(0.9f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void SelectorCyclesOneChoicePerInteractionAndRemovesStaleRoute()
    {
        var root = new GameObject("Conveyor selector test");
        try
        {
            var progress = root.AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(progress, null);
            var bay = new GameObject("Bay");
            bay.transform.SetParent(root.transform);
            var fake = bay.AddComponent<PurificationBenchFakePresenter>();
            var bench = bay.AddComponent<PurificationBenchController2D>();
            bench.Configure(PurificationChainStage.AspirinIsolation, "room5_level1", fake);
            progress.SetCurrentLocation("room5", "room5_level1");
            var display = bay.AddComponent<PurificationWorldRoute2D>();
            display.Configure(bench, null, null, null);
            var controller = bay.AddComponent<PurificationConveyorController2D>();
            controller.Configure(bench, display);
            var control = new GameObject("Feed switch").AddComponent<PurificationWorldSelector2D>();
            control.transform.SetParent(bay.transform);
            control.Configure(controller, PurificationConveyorControlId.Feed, null);
            control.Interact(null);
            Assert.That(controller.Choices.Feed, Is.EqualTo(AspirinFeedChoice.Cool));
            control.Interact(null);
            Assert.That(controller.Choices.Feed, Is.EqualTo(AspirinFeedChoice.Filter));
            Assert.That(bench.Route.Links.Count, Is.EqualTo(1));
            Assert.That(bench.Route.Links[0].Input, Is.EqualTo(PurificationPortId.FilterIn));
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static Type Find(string name)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type type = assembly.GetType(name);
            if (type != null) return type;
        }
        return null;
    }
}
