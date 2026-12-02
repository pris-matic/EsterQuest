using System;
using NUnit.Framework;
using UnityEngine;

public class PurificationConveyorPlaybackTests
{
    [Test]
    public void WashTapIsEmptyWhileTheSideOutletHasItsOwnTray()
    {
        var bay = new GameObject("Workup handoff");
        try
        {
            new GameObject("WorkupFunnel").transform.SetParent(bay.transform, false);
            var art = Resources.Load<PurificationAnimationArt>("PurificationAnimationArt");
            var playbackType = Find("PurificationStationPlayback");
            var playback = Activator.CreateInstance(playbackType,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic,
                null, new object[] { bay.transform, art, null, true }, null);
            var takeOutlet = playbackType.GetMethod("TakeOutlet",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.That(bay.transform.Find("WorkupFunnel/WorkupOrganicOut receiving tray"), Is.Null);
            Assert.That(takeOutlet.Invoke(playback, new object[] { PurificationPortId.WorkupOrganicOut }), Is.Null);

            Transform tray = bay.transform.Find("WorkupFunnel/WorkupAqueousOut receiving tray");
            Assert.That(tray, Is.Not.Null);
            Assert.That(tray.gameObject.activeInHierarchy, Is.True);
            Assert.That(tray.GetComponentsInChildren<SpriteRenderer>().Length, Is.GreaterThanOrEqualTo(2));
            Assert.That(takeOutlet.Invoke(playback, new object[] { PurificationPortId.WorkupAqueousOut }),
                Is.SameAs(tray.gameObject));
        }
        finally { UnityEngine.Object.DestroyImmediate(bay); }
    }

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
    public void EsterWashShowsPendingFunnelRoutesUntilOutletIsChosen()
    {
        var root = new GameObject("Ester preview fixture");
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f), 1f);
        try
        {
            var progress = root.AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(progress, null);
            var presenter = root.AddComponent<PurificationBenchFakePresenter>();
            var bench = root.AddComponent<PurificationBenchController2D>();
            bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
            progress.SetCurrentLocation("room5", "room5_level2");
            var display = root.AddComponent<PurificationWorldRoute2D>();
            display.Configure(bench, null, null, null);
            var source = Segment(PurificationPortId.SourceOut,
                PurificationPortId.WorkupPreFilterIn);
            var through = Segment(PurificationPortId.WorkupPreFilterOut,
                PurificationPortId.WorkupWashIn);
            var bypass = Segment(PurificationPortId.WorkupPreFilterBypassOut,
                PurificationPortId.WorkupWashIn);
            var organicProduct = Segment(PurificationPortId.WorkupOrganicOut,
                PurificationPortId.WorkupDryerIn);
            var aqueousWaste = Segment(PurificationPortId.WorkupAqueousOut,
                PurificationPortId.WorkupWasteIn);
            var aqueousProduct = Segment(PurificationPortId.WorkupAqueousOut,
                PurificationPortId.WorkupDryerIn);
            var organicWaste = Segment(PurificationPortId.WorkupOrganicOut,
                PurificationPortId.WorkupWasteIn);
            organicProduct.SetStyle(sprite, null);
            var rail = organicProduct.transform.Find("Rail_Left_0")
                .GetComponent<SpriteRenderer>();
            Color dim = rail.color;
            bench.WorkupChoices.SetPreFilter(WorkupUseChoice.Use);
            bench.WorkupChoices.SetWash(WorkupWashChoice.Bicarbonate);
            display.RefreshRoute();
            Assert.That(source.IsBright, Is.True);
            Assert.That(through.IsBright, Is.True);
            Assert.That(bypass.IsBright, Is.False);
            Assert.That(organicProduct.IsPreviewPending, Is.True);
            Assert.That(aqueousWaste.IsPreviewPending, Is.True);
            Assert.That(aqueousProduct.IsPreviewPending, Is.True);
            Assert.That(organicWaste.IsPreviewPending, Is.True);
            Color pending = rail.color;
            Assert.That(pending.a, Is.GreaterThan(dim.a));
            Assert.That(pending.r, Is.GreaterThan(pending.b));

            bench.WorkupChoices.SetOutlet(WorkupOutletChoice.Organic);
            display.RefreshRoute();
            Assert.That(organicProduct.IsBright, Is.True);
            Assert.That(aqueousWaste.IsBright, Is.True);
            Assert.That(aqueousProduct.IsBright, Is.False);
            Assert.That(organicWaste.IsBright, Is.False);
            Assert.That(organicProduct.IsPreviewPending, Is.False);
            Assert.That(rail.color.b, Is.GreaterThan(rail.color.r));

            PurificationConveyorSegment2D Segment(PurificationPortId output,
                PurificationPortId input)
            {
                var go = new GameObject(output + "_to_" + input);
                go.transform.SetParent(root.transform);
                var segment = go.AddComponent<PurificationConveyorSegment2D>();
                segment.Configure(output, input, new[] { Vector2.zero, Vector2.right });
                display.RegisterSegment(segment);
                return segment;
            }
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(sprite);
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void WashThenPreFilterExplainsPendingOutletPreviewWhenItAppears()
    {
        var root = new GameObject("Workup controls preview fixture");
        try
        {
            var progress = root.AddComponent<LevelProgressionManager>();
            typeof(LevelProgressionManager).GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(progress, null);
            var presenter = root.AddComponent<PurificationBenchFakePresenter>();
            var bench = root.AddComponent<PurificationBenchController2D>();
            bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
            progress.SetCurrentLocation("room5", "room5_level2");
            var status = new GameObject("Status").AddComponent<TMPro.TextMeshPro>();
            status.transform.SetParent(root.transform);
            var display = root.AddComponent<PurificationWorldRoute2D>();
            display.Configure(bench, null, null, status);
            var track = new GameObject("Organic product track")
                .AddComponent<PurificationConveyorSegment2D>();
            track.transform.SetParent(root.transform);
            track.Configure(PurificationPortId.WorkupOrganicOut,
                PurificationPortId.WorkupDryerIn,
                new[] { Vector2.zero, Vector2.right });
            display.RegisterSegment(track);
            var wash = new GameObject("Wash lever")
                .AddComponent<PurificationEsterWorkupControl2D>();
            wash.transform.SetParent(root.transform);
            wash.Configure(bench, display, PurificationEsterControlId.Wash, null);
            wash.Interact(null); // NONE
            wash.Interact(null); // WATER
            wash.Interact(null); // BICARBONATE
            Assert.That(track.IsPreviewPending, Is.False);
            Assert.That(display.StatusText, Does.Not.Contain("Amber"));

            var preFilter = new GameObject("Pre-filter lever")
                .AddComponent<PurificationEsterWorkupControl2D>();
            preFilter.transform.SetParent(root.transform);
            preFilter.Configure(bench, display, PurificationEsterControlId.PreFilter, null);
            preFilter.Interact(null); // BYPASS
            preFilter.Interact(null); // USE
            Assert.That(track.IsPreviewPending, Is.True);
            Assert.That(display.StatusText, Does.Contain("Amber"));
            Assert.That(display.StatusText, Does.Contain("funnel outlet"));

            var outlet = new GameObject("Outlet lever")
                .AddComponent<PurificationEsterWorkupControl2D>();
            outlet.transform.SetParent(root.transform);
            outlet.Configure(bench, display, PurificationEsterControlId.Outlet, null);
            outlet.Interact(null); // ORGANIC
            Assert.That(track.IsBright, Is.True);
            Assert.That(track.IsPreviewPending, Is.False);
            Assert.That(display.StatusText, Does.Not.Contain("Amber"));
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
