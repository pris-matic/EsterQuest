#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EsterQuest.Editor.Tests
{
    public sealed class RoomDecorationSceneTests
    {
        private const string SceneDirectory = "Assets/EsterQuest/Scenes/Rooms/";
        private const string FurnitureSheet = "Assets/EsterQuest/OwnAssets/Static/moreFurniture.png";

        [Test]
        public void PurificationSupplyBenchEndsWithCabinetDoorsFacingTheAisle()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + "PurificationLab.unity",
                OpenSceneMode.Additive);
            try
            {
                Transform decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor").transform;
                SpriteRenderer cabinet = decor.Find("Bay2NorthReferenceShelf").GetComponentInChildren<SpriteRenderer>();
                Assert.That(cabinet.sprite.name, Is.EqualTo("moreFurniture_6"));
                SpriteRenderer bench = decor.Find("Bay2NorthwestSupplyBench").GetComponentInChildren<SpriteRenderer>();
                Assert.That(cabinet.bounds.min.x - bench.bounds.max.x, Is.InRange(0.1f, 0.5f));
                Assert.That(cabinet.bounds.center.y, Is.EqualTo(bench.bounds.center.y).Within(0.05f));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void FunctionalGroupReferenceBenchLeavesAnAisleBehindTheAnalyzers()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + "FunctionalGroupHall.unity",
                OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Transform bench = roots.Single(root => root.name == "RoomDecor")
                    .transform.Find("Bay2CenterReferenceBench");
                Physics2D.SyncTransforms();
                Bounds footprint = bench.GetComponent<BoxCollider2D>().bounds;
                BoxCollider2D[] analyzers = roots.SelectMany(root => root.GetComponentsInChildren<BoxCollider2D>())
                    .Where(box => box.enabled && !box.isTrigger &&
                        box.name is "AlcoholAnalyzerTable" or "CarboxylicAcidAnalyzerTable").ToArray();
                Assert.That(analyzers, Has.Length.EqualTo(2));
                foreach (BoxCollider2D analyzer in analyzers)
                    Assert.That(footprint.min.y - analyzer.bounds.max.y, Is.GreaterThan(1f), analyzer.name);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void SavedRoomsUseEverySpriteFromMoreFurniture()
        {
            Sprite[] available = AssetDatabase.LoadAllAssetsAtPath(FurnitureSheet).OfType<Sprite>().ToArray();
            var used = new HashSet<Sprite>();
            foreach (var room in new[] { "IntroductionHub", "FunctionalGroupHall", "EsterificationChambers",
                         "ReactionSetupWing", "PurificationLab", "AspirinApplicationChamber" })
            {
                Scene scene = EditorSceneManager.OpenScene(SceneDirectory + room + ".unity", OpenSceneMode.Additive);
                try
                {
                    GameObject decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor");
                    foreach (SpriteRenderer item in decor.GetComponentsInChildren<SpriteRenderer>())
                        if (item.enabled && available.Contains(item.sprite))
                            used.Add(item.sprite);
                }
                finally { EditorSceneManager.CloseScene(scene, true); }
            }
            Assert.That(available, Is.Not.Empty);
            Assert.That(available.Where(sprite => !used.Contains(sprite)).Select(sprite => sprite.name), Is.Empty);
        }

        [TestCase("IntroductionHub", 19, 15)]
        [TestCase("FunctionalGroupHall", 29, 22)]
        [TestCase("EsterificationChambers", 36, 31)]
        [TestCase("ReactionSetupWing", 22, 18)]
        [TestCase("PurificationLab", 35, 30)]
        [TestCase("AspirinApplicationChamber", 26, 21)]
        public void SavedRoomHasDecorationAndSolidFurniture(string sceneName,
            int expectedGroups, int expectedHitboxes)
        {
            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + sceneName + ".unity", OpenSceneMode.Additive);
            try
            {
                GameObject decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor");
                Assert.That(decor.transform.childCount, Is.EqualTo(expectedGroups));
                Assert.That(decor.GetComponentsInChildren<SpriteRenderer>(true).Length,
                    Is.GreaterThan(expectedGroups));
                Assert.That(decor.GetComponentsInChildren<MonoBehaviour>(true)
                    .Where(behaviour => !(sceneName == "FunctionalGroupHall" &&
                        behaviour is Room2DemoAnalyzer2D && behaviour.name == "EntryDemonstrationAnalyzer")), Is.Empty);
                Collider2D[] colliders = decor.GetComponentsInChildren<Collider2D>(true)
                    .Where(collider => !collider.isTrigger).ToArray();
                Assert.That(colliders.Length, Is.EqualTo(expectedHitboxes));
                if (sceneName == "IntroductionHub")
                {
                    Assert.That(decor.transform.Find("TeachingIsland"), Is.Null,
                        "The full-storage layout keeps the sample route open.");
                    Transform spawn = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<Transform>())
                        .Single(item => item.CompareTag("PlayerSpawn"));
                    Assert.That(colliders.Any(box => box.OverlapPoint(spawn.position)), Is.False,
                        "The player starts clear of solid furniture.");

                    Physics2D.SyncTransforms();
                    BoxCollider2D[] northWalls = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<BoxCollider2D>())
                        .Where(wall => wall.name.StartsWith("Wall_North", StringComparison.Ordinal))
                        .ToArray();
                    foreach (string name in new[]
                        { "TeachingStorage", "NorthSupplyShelf", "NorthReferenceShelf", "WallRecords" })
                    {
                        Bounds shelf = decor.transform.Find(name).GetComponent<BoxCollider2D>().bounds;
                        Bounds wall = northWalls.Single(box =>
                            shelf.center.x >= box.bounds.min.x && shelf.center.x <= box.bounds.max.x).bounds;
                        Assert.That(wall.min.y - shelf.max.y, Is.GreaterThan(1.25f),
                            name + " should leave a walkable aisle behind it.");
                    }
                }
                bool hasWallFurniture = false;
                bool hasFloorFurniture = false;
                foreach (SpriteRenderer renderer in decor.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Assert.That(renderer.sprite, Is.Not.Null, renderer.name);
                    string path = AssetDatabase.GetAssetPath(renderer.sprite);
                    bool newFurniture = path == FurnitureSheet;
                    Assert.That(newFurniture || (path.StartsWith("Assets/EsterQuest/OwnAssets/RoomDesign/") &&
                        (path.EndsWith("Assets.png") || renderer.sprite.name is "room1ExtendedBench" or "roomTeachingIsland" ||
                         (sceneName == "FunctionalGroupHall" && path.EndsWith("/analyzersTwo.png")))), Is.True,
                        renderer.name + " uses art outside the approved room assets");
                    Assert.That(renderer.sortingOrder, Is.LessThan(0),
                        renderer.name + " should sit behind puzzle actors and prompts.");
                    Vector3 scale = renderer.transform.lossyScale;
                    Assert.That(Mathf.Abs(scale.x), Is.EqualTo(Mathf.Abs(scale.y)).Within(0.001f),
                        renderer.name + " should retain the source sprite's proportions.");
                    Assert.That(renderer.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point),
                        renderer.name + " should keep crisp pixel art at gameplay zoom.");
                    float maximumWidth = renderer.sprite.name switch
                    {
                        "roomTeachingIsland" when sceneName is "EsterificationChambers" or "ReactionSetupWing" => 10.2f,
                        "roomTeachingIsland" => 8.5f,
                        "room1ExtendedBench" => 6f,
                        _ => 4f
                    };
                    Assert.That(renderer.bounds.size.x, Is.LessThan(maximumWidth),
                        renderer.name + " is too wide for a decorative prop.");
                    Assert.That(renderer.bounds.size.y, Is.LessThan(3f),
                        renderer.name + " is too tall for a decorative prop.");
                    if (newFurniture && renderer.sprite.name is
                        "moreFurniture_0" or "moreFurniture_1" or "moreFurniture_2" or "moreFurniture_3" or
                        "moreFurniture_4" or "moreFurniture_10" or "moreFurniture_16" or "moreFurniture_18" or
                        "moreFurniture_19")
                    {
                        hasWallFurniture = true;
                        Assert.That(renderer.transform.parent.GetComponent<BoxCollider2D>(), Is.Null);
                    }
                    if (newFurniture && renderer.sprite.name is
                        "moreFurniture_5" or "moreFurniture_6" or "moreFurniture_7" or "moreFurniture_8" or
                        "moreFurniture_9" or "moreFurniture_11" or "moreFurniture_12" or "moreFurniture_20" or
                        "moreFurniture_21" or "moreFurniture_22" or "moreFurniture_23")
                    {
                        hasFloorFurniture = true;
                        var baseBox = renderer.transform.parent.GetComponent<BoxCollider2D>();
                        Assert.That(baseBox, Is.Not.Null);
                        Assert.That(baseBox.isTrigger, Is.False);
                        Assert.That(baseBox.bounds.size.y, Is.LessThan(renderer.bounds.size.y * 0.5f));
                    }
                    if (renderer.sprite.name is "backgroundAssets_1" or "backgroundAssets_2" or
                        "room1ExtendedBench" or "roomTeachingIsland" or "varietyAssets_0" or "varietyAssets_2" or "varietyAssets_5")
                    {
                        Bounds art = renderer.bounds;
                        float depthFraction = renderer.sprite.name switch
                        {
                            "backgroundAssets_1" => 0.72f,
                            "varietyAssets_0" or "varietyAssets_2" or "varietyAssets_5" => 0.56f,
                            _ => 0.54f
                        };
                        float expectedDepth = art.size.y * depthFraction;
                        float expectedFront = art.min.y + 0.24f;
                        BoxCollider2D[] matching = renderer.transform.parent.GetComponents<BoxCollider2D>()
                            .Where(box => box.enabled && !box.isTrigger &&
                                Mathf.Abs(box.bounds.center.x - art.center.x) < 0.002f &&
                                Mathf.Abs(box.bounds.size.x - art.size.x) < 0.002f &&
                                Mathf.Abs(box.bounds.min.y - expectedFront) < 0.002f &&
                                Mathf.Abs(box.bounds.size.y - expectedDepth) < 0.002f)
                            .ToArray();
                        Assert.That(matching.Length, Is.EqualTo(1),
                            renderer.transform.parent.name + " needs a solid hitbox fitted to its base.");
                    }
                }
                Assert.That(hasWallFurniture && hasFloorFurniture, Is.True, sceneName);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void EntryBayShowsAnInspectableDemonstrationAnalyzer()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + "FunctionalGroupHall.unity",
                OpenSceneMode.Additive);
            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                Transform analyzer = roots.Single(root => root.name == "RoomDecor")
                    .transform.Find("EntryDemonstrationAnalyzer");
                Assert.That(analyzer, Is.Not.Null);
                Assert.That(analyzer.GetComponentsInChildren<SpriteRenderer>().Select(renderer => renderer.sprite.name),
                    Is.EquivalentTo(new[] { "analyzersTwo_0", "analyzersTwo_1" }));
                BoxCollider2D[] colliders = analyzer.GetComponents<BoxCollider2D>();
                Assert.That(colliders.Count(collider => !collider.isTrigger), Is.EqualTo(1));
                Assert.That(colliders.Count(collider => collider.isTrigger), Is.EqualTo(1));
                Assert.That(analyzer.GetComponent<InteractableObject>()?.PromptText, Is.EqualTo("Press E to inspect"));
                Assert.That(analyzer.GetComponent<GenericSampleAnalyzer>(), Is.Null);
                Bounds entry = roots.SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>())
                    .Single(zone => zone.ZoneId == "room2_0").VisibleWallBounds.bounds;
                Assert.That(entry.Contains(analyzer.position), Is.True);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ReactionSetupStorageRowsUseTheSouthWallArea()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + "ReactionSetupWing.unity",
                OpenSceneMode.Additive);
            try
            {
                Transform decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor").transform;
                foreach (string name in new[] { "Bay1SouthGlassware", "Bay1SouthGlasswareBench",
                    "Bay2SouthBookBench", "Bay2SouthGlasswareBench", "Bay2SouthSupplyCabinet", "Bay2SouthRecords" })
                {
                    BoxCollider2D footprint = decor.Find(name).GetComponent<BoxCollider2D>();
                    Assert.That(footprint.bounds.center.y, Is.InRange(-14.4f, -13f), name);
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void Room5AddedFurnitureClearsTheProcessAndChemistAisle()
        {
            Scene scene = EditorSceneManager.OpenScene(
                SceneDirectory + "PurificationLab.unity", OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Transform decor = roots.Single(root => root.name == "RoomDecor").transform;
                var all = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                var first = all.Single(item => item.name == "Room5_Level1");
                var second = all.Single(item => item.name == "Room5_Level2");
                PurificationLabRuntimeUpgrade2D.EnsureProcessBoundaries(first, false);
                PurificationLabRuntimeUpgrade2D.EnsureProcessBoundaries(second, true);
                Physics2D.SyncTransforms();
                BoxCollider2D[] guards = new[] { first, second }
                    .SelectMany(bay => new[] { bay.Find("ProcessGuardCore"), bay.Find("ProcessGuardResultSide") })
                    .Select(guard => guard.GetComponent<BoxCollider2D>()).ToArray();
                var aisle = new Bounds(new Vector3(33.55f, -13.7f, 0f),
                    new Vector3(22f, 1.4f, 1f));
                foreach (string name in new[]
                {
                    "Bay1NorthFiltrationShelf", "Bay1NortheastSupplyShelf", "Bay1SouthPrepCounter",
                    "Bay2NorthwestGlassShelf", "Bay2NorthReferenceShelf", "Bay2SouthSupplyCounter",
                    "Bay1NorthGlasswareBench", "Bay2NorthwestSupplyBench", "Bay2NortheastSupplyBench",
                    "Bay1SouthRecords", "IsolationBin", "Bay1NorthDryGlassRack", "Bay1SouthQualityBench",
                    "Bay1SouthQualityCabinet", "Bay2NorthRecordsBench", "Bay2SouthPrepBench",
                    "Bay2SouthPrepCabinet"
                })
                {
                    Transform item = decor.Find(name);
                    Assert.That(item, Is.Not.Null, name);
                    var footprint = item.GetComponent<BoxCollider2D>().bounds;
                    Assert.That(guards.Any(guard => guard.bounds.Intersects(footprint)), Is.False, name);
                    Assert.That(aisle.Intersects(footprint), Is.False, name);
                    Assert.That(item.GetComponentsInChildren<InteractableObject>(true), Is.Empty, name);
                }

                BoxCollider2D[] belts = new[] { first, second }
                    .SelectMany(bay => bay.GetComponentsInChildren<PurificationConveyorSegment2D>())
                    .SelectMany(segment => segment.GetComponentsInChildren<BoxCollider2D>())
                    .Where(box => box.enabled && !box.isTrigger).ToArray();
                Assert.That(belts, Is.Not.Empty);
                foreach (string name in new[]
                {
                    "Bay1ServiceIslandBench", "Bay1ServiceIslandCabinet",
                    "Bay2ServiceIslandBench", "Bay2ServiceIslandCabinet"
                })
                {
                    Transform item = decor.Find(name);
                    Assert.That(item, Is.Not.Null, name);
                    Bounds footprint = item.GetComponent<BoxCollider2D>().bounds;
                    Assert.That(guards.Any(guard => guard.bounds.Intersects(footprint)), Is.False, name);
                    Assert.That(aisle.Intersects(footprint), Is.False, name);
                    Assert.That(belts.Any(belt => belt.bounds.Intersects(footprint)), Is.False, name);
                    Assert.That(item.GetComponentsInChildren<InteractableObject>(true), Is.Empty, name);
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("IntroductionHub", "SouthBalanceBench", "DemonstrationBench", "SouthBalanceStool")]
        [TestCase("EsterificationChambers", "Bay1SouthBench", "Bay1SouthGlasswareBench", "Bay1SouthWorktableChair")]
        public void SouthWorkstationsLineUpWithTheirNeighbors(string sceneName, string deskName,
            string neighboringBench, string seatName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                SceneDirectory + sceneName + ".unity", OpenSceneMode.Additive);
            try
            {
                Transform decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor").transform;
                Transform desk = decor.Find(deskName);
                Transform bench = decor.Find(neighboringBench);
                Transform seat = decor.Find(seatName);
                Physics2D.SyncTransforms();
                Bounds deskBody = desk.GetComponent<BoxCollider2D>().bounds;
                Bounds benchBody = bench.GetComponent<BoxCollider2D>().bounds;
                Bounds seatBody = seat.GetComponent<BoxCollider2D>().bounds;
                Assert.That(desk.position.y, Is.EqualTo(bench.position.y).Within(0.05f));
                Assert.That(deskBody.Intersects(benchBody), Is.False);
                Assert.That(seatBody.max.y, Is.LessThan(deskBody.min.y));
                Assert.That(seat.position.x, Is.InRange(deskBody.min.x, deskBody.max.x));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void Room2ComparisonExtinguisherSitsAgainstTheWestWall()
        {
            Scene scene = EditorSceneManager.OpenScene(
                SceneDirectory + "FunctionalGroupHall.unity", OpenSceneMode.Additive);
            try
            {
                Transform decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor").transform;
                Transform extinguisher = decor.Find("Bay2WestSafety");
                Bounds art = extinguisher.GetComponentInChildren<SpriteRenderer>().bounds;
                SpriteRenderer rim = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>())
                    .Single(renderer => renderer.name == "WallRun_OuterWestRim");
                Assert.That(art.min.x, Is.LessThanOrEqualTo(rim.bounds.max.x));
                Assert.That(art.center.x, Is.GreaterThan(rim.bounds.center.x));
                Assert.That(extinguisher.GetComponent<BoxCollider2D>(), Is.Null);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ReapplyingDecorLeavesNonDecorationRootsIntact()
        {
            Type applier = Type.GetType("RoomDecorationApply, Assembly-CSharp-Editor");
            Assert.That(applier, Is.Not.Null);
            var apply = applier.GetMethod("ApplyToScene",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static);
            Assert.That(apply, Is.Not.Null);

            Scene scene = EditorSceneManager.OpenScene(SceneDirectory + "IntroductionHub.unity", OpenSceneMode.Additive);
            try
            {
                GameObject[] original = scene.GetRootGameObjects()
                    .Where(root => root.name != "RoomDecor").ToArray();
                apply.Invoke(null, new object[] { scene, 1 });
                int firstCount = scene.GetRootGameObjects()
                    .Single(root => root.name == "RoomDecor").transform.childCount;
                apply.Invoke(null, new object[] { scene, 1 });
                GameObject decor = scene.GetRootGameObjects().Single(root => root.name == "RoomDecor");
                Assert.That(decor.transform.childCount, Is.EqualTo(firstCount));
                Assert.That(decor.GetComponentsInChildren<Collider2D>(true).Length, Is.EqualTo(15));
                Assert.That(scene.GetRootGameObjects().Where(root => root.name != "RoomDecor"),
                    Is.EquivalentTo(original));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void Station5FurnitureStaysOutsideTheCrudeReturnBelt()
        {
            Scene scene = EditorSceneManager.OpenScene(
                SceneDirectory + "AspirinApplicationChamber.unity", OpenSceneMode.Additive);
            try
            {
                Transform decor = scene.GetRootGameObjects()
                    .Single(root => root.name == "RoomDecor").transform;
                AspirinTrialHandoffBelt2D belt = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<AspirinTrialHandoffBelt2D>(true))
                    .Single(item => item.name == "CrudeToWorkupBelt");
                BoxCollider2D[] footprint = belt.GetComponentsInChildren<BoxCollider2D>(true)
                    .Where(item => item.name.StartsWith("SolidTrackSegment_"))
                    .ToArray();
                Assert.That(footprint, Is.Not.Empty);

                foreach (Transform group in decor)
                {
                    if (!group.name.StartsWith("Station5")) continue;
                    foreach (SpriteRenderer art in group.GetComponentsInChildren<SpriteRenderer>(true))
                        foreach (BoxCollider2D segment in footprint)
                            Assert.That(art.bounds.Intersects(segment.bounds), Is.False,
                                group.name + " overlaps " + segment.name);
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void ApplyMenuRefusesAnUnsavedTargetScene()
        {
            Scene scene = EditorSceneManager.OpenScene(
                SceneDirectory + "IntroductionHub.unity", OpenSceneMode.Additive);
            GameObject marker = new GameObject("UnrelatedUnsavedMarker");
            SceneManager.MoveGameObjectToScene(marker, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            try
            {
                Assert.Throws<InvalidOperationException>(RoomDecorationApply.ApplyAllScenes);
                Assert.That(scene.isDirty, Is.True);
                Assert.That(marker, Is.Not.Null);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(marker);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
#endif
