using NUnit.Framework;
using UnityEngine;

public sealed class PurificationWorldInteractionTests
{
    private GameObject root;
    private LevelProgressionManager progress;
    private PurificationBenchController2D bench;
    private PurificationWorldRoute2D route;
    private Sprite linkSprite;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("Physical Room 5 fixture");
        progress = root.AddComponent<LevelProgressionManager>();
        typeof(LevelProgressionManager).GetMethod("Awake",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Invoke(progress, null);
        var bay = new GameObject("Extraction bay");
        bay.transform.SetParent(root.transform);
        var presenter = bay.AddComponent<PurificationBenchFakePresenter>();
        bench = bay.AddComponent<PurificationBenchController2D>();
        bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
        progress.SetCurrentLocation("room5", "room5_level2");
        route = bay.AddComponent<PurificationWorldRoute2D>();
        route.Configure(bench, null, null, null);
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null) Object.DestroyImmediate(root);
        if (linkSprite != null) Object.DestroyImmediate(linkSprite);
    }

    [Test]
    public void WalkingFromOutletToJarConnectsOnlyThatFraction()
    {
        var outlet = Port(PurificationPortId.Extraction1AqueousOut, true);
        var jar = Port(PurificationPortId.BenzoateJarIn, false);
        outlet.Interact(null);
        Assert.That(route.SelectedOutput, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
        jar.Interact(null);
        Assert.That(route.SelectedOutput, Is.Null);
        Assert.That(bench.Route.Links, Has.Some.Matches<PurificationLink>(link =>
            link.Output == PurificationPortId.Extraction1AqueousOut &&
            link.Input == PurificationPortId.BenzoateJarIn));
    }

    [Test]
    public void InvalidWorldInputKeepsOutletSelectedForCorrection()
    {
        Port(PurificationPortId.Extraction1AqueousOut, true).Interact(null);
        bool connected = route.Choose(PurificationPortId.CoolIn, false, out string feedback);
        Assert.That(connected, Is.False);
        Assert.That(feedback, Does.Contain("WrongStage"));
        Assert.That(route.SelectedOutput, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
    }

    [Test]
    public void FixedExtractionFeedCanBeInspectedWithoutStartingAnImpossibleLink()
    {
        PurificationWorldPort2D feed = Port(PurificationPortId.SourceOut, true);
        Port(PurificationPortId.Extraction1AqueousOut, true).Interact(null);
        Assert.That(route.SelectedOutput, Is.EqualTo(PurificationPortId.Extraction1AqueousOut));
        Assert.That(feed.PromptText, Does.Contain("inspect"));
        bool inspected = route.Choose(PurificationPortId.SourceOut, true, out string feedback);
        Assert.That(inspected, Is.True);
        Assert.That(feedback, Does.Contain("already feeds wash 1"));
        Assert.That(route.SelectedOutput, Is.Null);
    }

    [Test]
    public void ConnectedWorldPortsDrawLineAboveBenchSurface()
    {
        linkSprite = Sprite.Create(Texture2D.whiteTexture,
            new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
            new Vector2(0.5f, 0.5f), 1f);
        route.Configure(bench, linkSprite, null, null);
        PurificationWorldPort2D outlet = Port(PurificationPortId.Extraction1AqueousOut, true);
        PurificationWorldPort2D jar = Port(PurificationPortId.BenzoateJarIn, false);
        outlet.transform.position = new Vector2(0f, 0f);
        jar.transform.position = new Vector2(4f, 5f);
        outlet.Interact(null);
        jar.Interact(null);
        Transform lines = route.transform.Find("RouteLinks");
        Assert.That(lines, Is.Not.Null);
        Assert.That(lines.childCount, Is.EqualTo(1));
        var renderer = lines.GetChild(0).GetComponent<SpriteRenderer>();
        Assert.That(renderer.sprite, Is.EqualTo(linkSprite));
        Assert.That(renderer.sortingOrder, Is.GreaterThan(3));
    }

    [Test]
    public void TwoPhysicalWashDialsChangeTheirOwnPasses()
    {
        var first = new GameObject("Wash one");
        var second = new GameObject("Wash two");
        first.transform.SetParent(root.transform);
        second.transform.SetParent(root.transform);
        var wash1 = first.AddComponent<PurificationWorldWash2D>();
        var wash2 = second.AddComponent<PurificationWorldWash2D>();
        wash1.Configure(bench, 1, null);
        wash2.Configure(bench, 2, null);
        wash1.Interact(null);
        wash2.Interact(null);
        wash2.Interact(null);
        Assert.That(bench.Route.FirstWash, Is.EqualTo(PurificationWash.Bicarbonate));
        Assert.That(bench.Route.SecondWash, Is.EqualTo(PurificationWash.Hydroxide));
    }

    private PurificationWorldPort2D Port(PurificationPortId id, bool output)
    {
        var item = new GameObject(id.ToString());
        item.transform.SetParent(root.transform);
        var port = item.AddComponent<PurificationWorldPort2D>();
        port.Configure(route, id, output, id.ToString(), null);
        return port;
    }
}
