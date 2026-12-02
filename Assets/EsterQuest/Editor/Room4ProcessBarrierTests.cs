using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room4ProcessBarrierTests
{
    private const string ScenePath =
        "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity";
    private Scene scene;
    private Transform wing;

    [SetUp]
    public void SetUp()
    {
        scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        wing = scene.GetRootGameObjects().Single(item =>
            item.name == "ReactionSetupWing").transform;
        RebuildInMemory();
    }

    [TearDown]
    public void TearDown()
    {
        if (scene.IsValid() && scene.isLoaded)
            EditorSceneManager.CloseScene(scene, true);
    }

    [Test]
    public void OutputFootprintRemainsSolidWithoutTheTallProcessGuard()
    {
        foreach (string bayName in new[] { "Room4_Level1", "Room4_Level2" })
        {
            Transform bay = wing.Find(bayName);
            BoxCollider2D plate = bay.Find("OutputShelf/OutputProcessFootprint")
                ?.GetComponent<BoxCollider2D>();
            Assert.That(bay.Find("OutputShelf/ProcessGuard"), Is.Null,
                bayName + " must not have the extra tall guard");
            Assert.That(plate, Is.Not.Null, bayName + " needs a solid output footprint");
            Assert.That(plate.isTrigger, Is.False);

            Transform shelf = bay.Find("OutputShelf");
            BoxCollider2D jar = shelf.Find("ProductJar")
                .GetComponent<BoxCollider2D>();
            Assert.That(jar.isTrigger, Is.True);
            // Result jars are inactive until RUN; Collider2D.bounds is empty
            // for an inactive collider, so inspect its configured reach.
            float jarReachBottom = jar.transform.position.y + jar.offset.y -
                jar.size.y * 0.5f;
            Assert.That(jarReachBottom,
                Is.LessThan(plate.bounds.min.y - 0.2f),
                "The jar must be reachable from the safe front side of the shelf.");

            foreach (float actorRadius in new[] { 0.35f, 0.45f, 0.5f })
            {
                Vector2 direct = new Vector2(plate.bounds.min.x - 2f,
                    plate.bounds.center.y);
                Assert.That(Physics2D.CircleCastAll(direct, actorRadius,
                    Vector2.right, 4f).Any(hit => hit.collider == plate),
                    Is.True, bayName + " body crossed the output footprint");
                Vector2 jarFront = new Vector2(shelf.position.x, 6.5f);
                AssertClear(new Vector2(shelf.position.x, 3f),
                    jarFront, actorRadius, bayName);
                Assert.That(Mathf.Max(0f, jarReachBottom - jarFront.y),
                    Is.LessThanOrEqualTo(1.0f),
                    bayName + " jar must be usable without entering the output");
            }
        }
    }

    [Test]
    public void RebuildKeepsNoTallGuardAndOneOutputFootprintPerBay()
    {
        RebuildInMemory();
        foreach (string bayName in new[] { "Room4_Level1", "Room4_Level2" })
        {
            Transform bay = wing.Find(bayName);
            Assert.That(bay.GetComponentsInChildren<BoxCollider2D>(true)
                .Count(item => item.name == "ProcessGuard"), Is.Zero);
            Assert.That(bay.GetComponentsInChildren<BoxCollider2D>(true)
                .Count(item => item.name == "OutputProcessFootprint"), Is.EqualTo(1));
        }
    }

    [Test]
    public void BayDividerAndNormalDoorRemainInPlace()
    {
        Assert.That(wing.Find("Environment/Divider_North"), Is.Not.Null);
        Assert.That(wing.Find("Environment/Divider_South"), Is.Not.Null);
        Transform gate = wing.Find("GateToLevel2");
        Assert.That(gate, Is.Not.Null);
        BoxCollider2D barrier = gate.GetComponent<BoxCollider2D>();
        Assert.That(barrier, Is.Not.Null);
        Assert.That(barrier.isTrigger, Is.False);
        Assert.That(gate.position, Is.EqualTo(new Vector3(18f, 0f, 0f)));
        Assert.That(barrier.size, Is.EqualTo(new Vector2(1f, 2f)));
    }

    [Test]
    public void AspirinBayStartsAndResetsWithAnEmptyVessel()
    {
        Transform bay = wing.Find("Room4_Level2");
        ReactionSetupController controller = bay.GetComponentInChildren<
            ReactionSetupController>(true);
        Assert.That(controller, Is.Not.Null);
        Assert.That(bay.Find("ReagentShelf/StartingMaterialPort"), Is.Null);
        Assert.That(controller.Definition.initialStartingMaterialId, Is.Empty);
        Assert.That(controller.Configuration.startingMaterialId, Is.Empty);
        Assert.That(bay.Find("ReactionRig/UsedJarStand/StartingLabel")
            .GetComponent<TMPro.TextMeshPro>().text, Is.EqualTo("EMPTY"));
        Assert.That(controller.SetStartingMaterial("salicylic_acid"), Is.True);
        controller.ResetAttempt();
        Assert.That(controller.Configuration.startingMaterialId, Is.Empty);
        Assert.That(bay.Find("ReactionRig/UsedJarStand/StartingLabel")
            .GetComponent<TMPro.TextMeshPro>().text, Is.EqualTo("EMPTY"));
    }

    [Test]
    public void BathFootprintBlocksActorsWithoutBlockingLooseApparatus()
    {
        foreach (string bayName in new[] { "Room4_Level1", "Room4_Level2" })
        {
            Transform bay = wing.Find(bayName);
            BoxCollider2D support = bay.Find("ReactionRig/ApparatusSupport")
                .GetComponent<BoxCollider2D>();
            Assert.That(support.isTrigger, Is.False,
                bayName + " bath artwork must be a solid obstacle for actors");
            Vector2 start = support.bounds.center + Vector3.left * 3f;
            Assert.That(Physics2D.CircleCastAll(start, 0.35f, Vector2.right, 6f)
                .Any(hit => hit.collider == support), Is.True,
                bayName + " actor can walk through the bath");
            BoxCollider2D liftReach = bay.Find("ReactionRig/SupportedVessel/LiftReach")
                ?.GetComponent<BoxCollider2D>();
            Assert.That(liftReach, Is.Not.Null,
                "The vessel still needs a reachable lift control outside the solid bath");
            Assert.That(liftReach.isTrigger, Is.True);
            Assert.That(liftReach.bounds.max.y, Is.LessThan(support.bounds.min.y),
                "The lift control should be on the clear front side of the bath");
            if (bayName == "Room4_Level1") continue;
            foreach (string piece in new[] { "LooseWarmBath", "LooseReactionVessel" })
            {
                Collider2D movable = bay.Find("LooseApparatus/" + piece)
                    .GetComponent<Collider2D>();
                Assert.That(Physics2D.GetIgnoreCollision(support, movable),
                    Is.True, piece + " must still be able to dock at the support");
            }
        }
    }

    [Test]
    public void BothVesselsHaveClearFrontInteractionApproaches()
    {
        foreach (string bayName in new[] { "Room4_Level1", "Room4_Level2" })
        {
            Transform bay = wing.Find(bayName);
            Collider2D vessel = bay.Find("ReactionRig/SupportedVessel")
                .GetComponent<Collider2D>();
            Assert.That(vessel.isTrigger, Is.True);
            Vector2 front = new Vector2(vessel.bounds.center.x,
                vessel.bounds.min.y - 0.08f);
            AssertClear(front + Vector2.down * 1.5f, front,
                0.35f, bayName);
            Assert.That(Vector2.Distance(front,
                vessel.ClosestPoint(front)), Is.LessThan(0.5f),
                bayName + " vessel E target cannot be reached from the front");
        }
    }

    [Test]
    public void ChemistRouteToSecondTableAvoidsTheReagentShelf()
    {
        Transform chemist = wing.Find("Entrance/SeniorChemistC");
        var mover = chemist.GetComponent<Room4ChemistCPlacement2D>();
        MethodInfo routeMethod = typeof(Room4ChemistCPlacement2D).GetMethod(
            "RouteFromFirstToSecond", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(routeMethod, Is.Not.Null);
        Vector3[] route = (Vector3[])routeMethod.Invoke(mover, null);
        Vector2 from = wing.Find("Room4_Level1/InspectionTable/ChemistStand").position;
        foreach (Vector3 point in route)
        {
            Vector2 delta = (Vector2)point - from;
            if (delta.sqrMagnitude > 0.0001f)
                foreach (RaycastHit2D hit in Physics2D.BoxCastAll(from,
                    Vector2.one * 1.24f, 0f, delta.normalized, delta.magnitude))
                {
                    Collider2D obstacle = hit.collider;
                    if (obstacle == null || obstacle.isTrigger || !obstacle.enabled ||
                        obstacle.gameObject.scene.handle != scene.handle ||
                        obstacle.transform.IsChildOf(chemist) ||
                        obstacle.name == "GateToLevel2") continue;
                    Assert.Fail("C's route to 4-2 crosses " + obstacle.name +
                        " between " + from + " and " + (Vector2)point);
                }
            from = point;
        }
    }

    private void RebuildInMemory()
    {
        SpriteRenderer source = wing.Find("Environment/Floor/Visual")
            ?.GetComponent<SpriteRenderer>();
        Assert.That(source?.sprite, Is.Not.Null,
            "The saved Room 4 floor should supply its placeholder square.");
        Type setup = typeof(ReactionSetupWingSceneSetup);
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        setup.GetField("square", flags).SetValue(null, source.sprite);
        setup.GetField("material", flags).SetValue(null, source.sharedMaterial);
        ReactionSetupDefinition first = AssetDatabase.LoadAssetAtPath<
            ReactionSetupDefinition>("Assets/EsterQuest/Data/ReactionSetup/Room4Level1.asset");
        ReactionSetupDefinition second = AssetDatabase.LoadAssetAtPath<
            ReactionSetupDefinition>("Assets/EsterQuest/Data/ReactionSetup/Room4Level2.asset");
        Assert.That(first && second, Is.True);
        setup.GetMethod("BuildWing", flags).Invoke(null, new object[] { scene, first, second });
        Physics2D.SyncTransforms();
    }

    private void AssertClear(Vector2 start, Vector2 end, float radius,
        string bayName)
    {
        Vector2 delta = end - start;
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(start, radius,
                     delta.normalized, delta.magnitude))
        {
            Collider2D collider = hit.collider;
            if (collider == null || collider.isTrigger || !collider.enabled ||
                collider.gameObject.scene.handle != scene.handle) continue;
            Assert.Fail($"{bayName} lacks a clear walking route for radius {radius}: " +
                $"{collider.name} blocks {start} to {end}.");
        }
    }
}
