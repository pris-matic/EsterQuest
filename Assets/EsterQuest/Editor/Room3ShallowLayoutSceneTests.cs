using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Room3ShallowLayoutSceneTests
{
    private const string Path =
        "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private static readonly string[] Chambers = {
        "Level3-1_ReactantProductSort",
        "Level3-2_EsterModel",
        "Level3-3_SalicylateBridge"
    };
    private Scene scene;
    private bool opened;

    [SetUp]
    public void OpenRoom()
    {
        scene = SceneManager.GetSceneByPath(Path);
        opened = !scene.IsValid() || !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive);
        Physics2D.SyncTransforms();
    }

    [TearDown]
    public void CloseRoom()
    {
        if (opened && scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void ThreeChambersAreShallowAndConnectWestToEast()
    {
        Bounds floor = Find("Floor/Visual").GetComponent<SpriteRenderer>().bounds;
        Assert.That(floor.min.x, Is.EqualTo(0f).Within(0.05f));
        Assert.That(floor.max.x, Is.EqualTo(132f).Within(0.05f));
        Assert.That(floor.min.y, Is.EqualTo(-21.5f).Within(0.05f));
        Assert.That(floor.max.y, Is.EqualTo(5f).Within(0.05f));
        Assert.That(Find("GateToLevel2").position.x, Is.EqualTo(48f).Within(0.05f));
        Assert.That(Find("GateToLevel3").position.x, Is.EqualTo(90f).Within(0.05f));
        Assert.That(Find("ExitDoorToReactionSetupWing").position.x,
            Is.EqualTo(132f).Within(0.05f));
    }

    [Test]
    public void AcidAndAlcoholDocksFlankTheAssemblyBench()
    {
        foreach (string name in Chambers)
        {
            Transform chamber = Find(name);
            Transform diagram = chamber.Find("StructureAssemblyBench/MoleculeDiagram");
            SpriteRenderer tabletop = diagram.Find("AssemblyTabletop").GetComponent<SpriteRenderer>();
            Assert.That(tabletop.sprite.name, Is.EqualTo("AssemblyBench"), name);
            Assert.That(tabletop.bounds.size.x, Is.InRange(8.8f, 9f), name);
            Assert.That(tabletop.bounds.Contains(diagram.position), Is.True, name);
            Assert.That(diagram.position.y, Is.EqualTo(-8.2f).Within(0.05f), name);
            var footprint = tabletop.GetComponent<BoxCollider2D>();
            Assert.That(footprint, Is.Not.Null, name);
            Assert.That(footprint.isTrigger, Is.False, name);
            Assert.That(footprint.bounds.size.y, Is.LessThan(tabletop.bounds.size.y * 0.25f), name);
            float center = chamber.Find("StructureAssemblyBench/BenchTitle").position.x;
            float acid = chamber.Find("ReactionInputZone/AcidDock").position.x;
            float alcohol = chamber.Find("ReactionInputZone/AlcoholDock").position.x;
            Assert.That(acid, Is.LessThan(center - 8f), name);
            Assert.That(alcohol, Is.GreaterThan(center + 8f), name);
            Assert.That(chamber.Find("StructureAssemblyBench/AcidTrayHeading").position.x,
                Is.LessThan(center), name);
            Assert.That(chamber.Find("StructureAssemblyBench/AlcoholTrayHeading").position.x,
                Is.GreaterThan(center), name);
        }
    }

    [Test]
    public void DockedSourceLabelsAndAssemblyControlsStaySeparate()
    {
        foreach (string name in Chambers)
        {
            Transform chamber = Find(name);
            Transform bench = chamber.Find("StructureAssemblyBench");
            RectTransform title = bench.Find("BenchTitle")
                .GetComponent<RectTransform>();
            RectTransform esterHeading = bench.Find("EsterHeading")
                .GetComponent<RectTransform>();
            foreach (string side in new[] { "Acid", "Alcohol" })
            {
                RectTransform whole = bench.Find("Whole" + side)
                    .GetComponent<RectTransform>();
                RectTransform trayHeading = bench.Find(side + "TrayHeading")
                    .GetComponent<RectTransform>();
                Assert.That(Clear(whole, trayHeading), Is.True,
                    name + " " + side + " whole display / parts heading");
                Transform dock = chamber.Find("ReactionInputZone/" + side + "Dock");
                foreach (ReactionPushToken cart in chamber
                             .GetComponentsInChildren<ReactionPushToken>(true))
                {
                    RectTransform caption = cart.transform.Find("NameLabel")
                        .GetComponent<RectTransform>();
                    Vector2 captionAtDock = (Vector2)dock.position +
                        (Vector2)(caption.position - cart.transform.position);
                    Assert.That(Clear(title, captionAtDock,
                        caption.sizeDelta), Is.True,
                        name + " title / " + side + " docked " + cart.name);
                }
            }
            foreach (ReactionStructureWorldControl2D control in bench
                         .GetComponentsInChildren<ReactionStructureWorldControl2D>(true)
                         .Where(item => item.Kind == ReactionStructureControlKind.Piece))
            {
                RectTransform caption = control.transform.Find("Caption")
                    .GetComponent<RectTransform>();
                Assert.That(Clear(esterHeading, caption), Is.True,
                    name + " ester heading / " + control.name);
            }
        }
    }

    [Test]
    public void CartsAndStructureControlsHaveSeparateReachableFootprints()
    {
        int[] expectedCarts = { 3, 4, 5 };
        for (int level = 0; level < Chambers.Length; level++)
        {
            Transform chamber = Find(Chambers[level]);
            float left = 6f + level * 42f;
            float right = left + 42f;
            BoxCollider2D[] carts = chamber
                .GetComponentsInChildren<ReactionPushToken>(true)
                .Select(token => token.GetComponent<BoxCollider2D>()).ToArray();
            Assert.That(carts.Length, Is.EqualTo(expectedCarts[level]), Chambers[level]);
            foreach (BoxCollider2D cart in carts)
            {
                Assert.That(cart.bounds.min.x, Is.GreaterThan(left + 0.5f));
                Assert.That(cart.bounds.max.x, Is.LessThan(right - 0.5f));
                Assert.That(cart.bounds.min.y, Is.GreaterThan(-21f));
                Assert.That(cart.bounds.max.y, Is.LessThan(4.5f));
            }
            AssertPairwiseClear(carts, Chambers[level] + " carts");

            BoxCollider2D[] controls = chamber
                .GetComponentsInChildren<ReactionStructureWorldControl2D>(true)
                .Select(control => control.GetComponent<BoxCollider2D>()).ToArray();
            Assert.That(controls.Length, Is.EqualTo(level == 2 ? 14 : 13),
                Chambers[level] + " group/bond controls");
            AssertPairwiseClear(controls, Chambers[level] + " E controls");
            foreach (BoxCollider2D control in controls)
            {
                Assert.That(control.bounds.min.x, Is.GreaterThan(left + 0.5f));
                Assert.That(control.bounds.max.x, Is.LessThan(right - 0.5f));
                Assert.That(HasWalkableApproach(control, left, right), Is.True,
                    Chambers[level] + " " + control.name);
            }
        }
    }

    [Test]
    public void ResultShelfIsNearChemistBAndEastGate()
    {
        for (int level = 0; level < Chambers.Length; level++)
        {
            Transform chamber = Find(Chambers[level]);
            Transform shelf = chamber.Find("OutputShelf/Shelf");
            Transform table = chamber.Find("SeniorChemistB_CheckTable");
            float gateX = 48f + level * 42f;
            float rightmostSocket = chamber
                .GetComponentsInChildren<ReactionStructureWorldControl2D>(true)
                .Where(control => control.Kind == ReactionStructureControlKind.Socket)
                .Max(control => control.transform.position.x);
            Assert.That(shelf.position.x, Is.GreaterThan(rightmostSocket),
                Chambers[level]);
            Assert.That(Vector2.Distance(shelf.position, table.position),
                Is.LessThan(15.5f), Chambers[level]);
            Assert.That(gateX - table.position.x, Is.InRange(2f, 12f),
                Chambers[level]);
        }
    }

    [Test]
    public void CheckingTableIsClearOfAssemblyInteractionTargets()
    {
        foreach (string name in Chambers)
        {
            Transform chamber = Find(name);
            Transform table = chamber.Find("SeniorChemistB_CheckTable");
            Bounds reach = table.GetComponent<BoxCollider2D>().bounds;
            Bounds label = new Bounds(
                table.Find("TableLabel").position, new Vector3(5f, 1f, 0f));
            foreach (ReactionStructureWorldControl2D control in chamber
                         .GetComponentsInChildren<ReactionStructureWorldControl2D>(true))
            {
                Bounds target = control.GetComponent<BoxCollider2D>().bounds;
                Assert.That(reach.Intersects(target), Is.False,
                    name + " table / " + control.name);
                Bounds tile = control.transform.Find("Tile")
                    .GetComponent<SpriteRenderer>().bounds;
                Assert.That(label.Intersects(tile), Is.False,
                    name + " ESTER CHECK label / " + control.name);
            }
        }
    }

    [Test]
    public void CameraZonesMatchNewPhysicalBayBounds()
    {
        float[] minX = { -0.5f, 48f, 90f };
        float[] maxX = { 48f, 90f, 132.5f };
        for (int level = 0; level < 3; level++)
        {
            RoomCameraZone2D zone = Find("CameraZone_room3_" + (level + 1))
                .GetComponent<RoomCameraZone2D>();
            Bounds bounds = zone.VisibleWallBounds.bounds;
            Assert.That(bounds.min.x, Is.EqualTo(minX[level]).Within(0.05f));
            Assert.That(bounds.max.x, Is.EqualTo(maxX[level]).Within(0.05f));
            Assert.That(bounds.min.y, Is.EqualTo(-22f).Within(0.05f));
            Assert.That(bounds.max.y, Is.EqualTo(5.5f).Within(0.05f));
        }
    }

    [Test]
    public void ChemistBWaypointsClearSolidPuzzleObjects()
    {
        Transform paths = Find("Room3_ChemistTravelPaths");
        foreach (Transform path in paths)
        {
            if (!path.name.StartsWith("ToTable", StringComparison.Ordinal))
                continue;
            Transform[] points = path.Cast<Transform>().ToArray();
            for (int index = 0; index < points.Length; index++)
            {
                Vector2 point = points[index].position;
                Assert.That(point.x, Is.InRange(1f, 143f), path.name);
                Assert.That(point.y, Is.InRange(-20.5f, 4f), path.name);
                if (index == 0) continue;
                Vector2 previous = points[index - 1].position;
                int steps = Mathf.CeilToInt(Vector2.Distance(previous, point) * 2f);
                for (int step = 0; step <= steps; step++)
                {
                    Vector2 sample = Vector2.Lerp(previous, point,
                        steps == 0 ? 0f : (float)step / steps);
                    Assert.That(BlocksChemist(sample), Is.False,
                        path.name + " segment " + index + " at " + sample +
                        " blocked by " + string.Join(", ", Physics2D.OverlapCircleAll(sample, 0.45f)
                            .Where(hit => hit.gameObject.scene == scene && !hit.isTrigger &&
                                hit.GetComponentInParent<Room3ChemistBDirector>() == null)
                            .Select(hit => hit.name)));
                }
            }
        }
    }

    [Test]
    public void LabmateRoamsInAnOpenSouthLane()
    {
        for (int level = 1; level <= 3; level++)
        {
            Transform route = Find("Route_room3_level" + level);
            Transform entry = route.Find("CompanionEntry");
            Transform bounds = route.Find("RoamingBounds");
            Assert.That(entry.position.y, Is.InRange(-19f, -17.5f));
            Assert.That(bounds.position.y, Is.InRange(-19f, -17.5f));
            foreach (string waypoint in new[] { "Waypoint_1", "Waypoint_2" })
            {
                Vector2 position = route.Find(waypoint).position;
                Assert.That(position.y, Is.InRange(-19f, -17.5f));
                Assert.That(BlocksChemist(position), Is.False,
                    route.name + " " + waypoint);
            }
        }
    }

    private Transform Find(string path)
    {
        string[] parts = path.Split('/');
        Transform root = scene.GetRootGameObjects()
            .SelectMany(item => item.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == parts[0]);
        if (parts.Length == 1) return root;
        Transform child = root.Find(string.Join("/", parts.Skip(1)));
        Assert.That(child, Is.Not.Null, path);
        return child;
    }

    private static void AssertPairwiseClear(BoxCollider2D[] colliders, string label)
    {
        for (int first = 0; first < colliders.Length; first++)
            for (int second = first + 1; second < colliders.Length; second++)
                Assert.That(colliders[first].bounds.Intersects(colliders[second].bounds),
                    Is.False, label + ": " + colliders[first].name + " / " +
                    colliders[second].name);
    }

    private static bool Clear(RectTransform first, RectTransform second) =>
        Clear(first, second.position, second.sizeDelta);

    private static bool Clear(RectTransform first, Vector2 secondCenter,
        Vector2 secondSize)
    {
        const float margin = 0.18f;
        Vector2 firstCenter = first.position;
        Vector2 firstSize = first.sizeDelta;
        float horizontal = Mathf.Abs(firstCenter.x - secondCenter.x) -
            (firstSize.x + secondSize.x) * 0.5f;
        float vertical = Mathf.Abs(firstCenter.y - secondCenter.y) -
            (firstSize.y + secondSize.y) * 0.5f;
        return horizontal >= margin || vertical >= margin;
    }

    private bool HasWalkableApproach(BoxCollider2D control, float left, float right)
    {
        Bounds bounds = control.bounds;
        Vector2 center = bounds.center;
        Vector2[] points = {
            center + Vector2.left * (bounds.extents.x + 0.85f),
            center + Vector2.right * (bounds.extents.x + 0.85f),
            center + Vector2.up * (bounds.extents.y + 0.85f),
            center + Vector2.down * (bounds.extents.y + 0.85f)
        };
        return points.Any(point => point.x > left + 1f && point.x < right - 1f &&
            point.y > -20.5f && point.y < 4f &&
            !Physics2D.OverlapCircleAll(point, 0.45f)
                .Any(hit => hit.gameObject.scene == scene && !hit.isTrigger));
    }

    private bool BlocksChemist(Vector2 point)
    {
        return Physics2D.OverlapCircleAll(point, 0.45f).Any(hit =>
            hit.gameObject.scene == scene && !hit.isTrigger &&
            hit.GetComponentInParent<Room3ChemistBDirector>() == null &&
            !hit.name.StartsWith("GateToLevel", StringComparison.Ordinal) &&
            hit.name != "ExitDoorToReactionSetupWing");
    }
}
