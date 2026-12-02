using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room3StationArtTests
{
    private const string ScenePath = "Assets/EsterQuest/Scenes/Rooms/EsterificationChambers.unity";
    private const string JarArtPath = "Assets/EsterQuest/OwnAssets/Static/";
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Dictionary<string, int> ReagentCloseUpFrames = new()
    {
        ["ethanoic_acid"] = 13,
        ["propanoic_acid"] = 14,
        ["salicylic_acid"] = 15,
        ["benzoic_acid"] = 16,
        ["methanol"] = 17,
        ["ethanol"] = 18,
        ["propan_1_ol"] = 19,
        ["benzyl_alcohol"] = 20
    };

    [Test]
    public void EveryBayUsesArtistButtonsAndACheckDeskWithAFittedFootprint()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var puzzles = FindAll<ReactionPuzzleController>(scene);
            Assert.That(puzzles.Length, Is.EqualTo(3));
            foreach (var puzzle in puzzles)
            {
                Transform bay = puzzle.transform.parent;
                var stations = bay.GetComponentsInChildren<ReactionPuzzleActionStation>(true);
                Assert.That(stations.Select(station => station.Action), Is.EquivalentTo(
                    new[] { ReactionStationAction.RunModel, ReactionStationAction.Reset }));
                foreach (var station in stations)
                {
                    bool run = station.Action == ReactionStationAction.RunModel;
                    var art = station.transform.Find("Box").GetComponent<SpriteRenderer>();
                    Assert.That(art.sprite.name, Is.EqualTo(run ? "buttons_1" : "buttons_0"), bay.name);
                    Assert.That(art.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), station.name);
                    Assert.That(station.transform.Find("ActionLabel").position.y,
                        Is.GreaterThan(art.bounds.max.y), station.name);
                    var footprint = station.GetComponent<BoxCollider2D>();
                    Assert.That(footprint.isTrigger, Is.False, station.name);
                    Assert.That(footprint.bounds.size.y, Is.LessThan(art.bounds.size.y * 0.5f), station.name);
                    var serialized = new SerializedObject(station);
                    var pressed = (Sprite)serialized.FindProperty("pressedButtonSprite").objectReferenceValue;
                    Assert.That(pressed.name, Is.EqualTo(run ? "buttons_3" : "buttons_2"), station.name);
                }

                Transform check = bay.Find("SeniorChemistB_CheckTable");
                Transform body = check.Find("SolidTable");
                var desk = body.Find("Visual").GetComponent<SpriteRenderer>();
                Assert.That(desk.sprite.name, Is.EqualTo("extra_furniture (1)_0"), bay.name);
                Assert.That(body.GetComponent<FurnitureOccluder2D>(), Is.Not.Null, bay.name);
                var deskHitbox = body.GetComponent<BoxCollider2D>();
                Assert.That(deskHitbox.isTrigger, Is.False, bay.name);
                Assert.That(deskHitbox.bounds.size.y, Is.LessThan(desk.bounds.size.y), bay.name);
                Assert.That(desk.bounds.Contains(check.Find("SampleSnapPoint").position), Is.True, bay.name);
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void AllBaysUseArtistCartsAndDocksAndTheSmallerEmptyOutputBench()
    {
        var miniatures = AssetDatabase.LoadAllAssetsAtPath(JarArtPath + "JARS.png")
            .OfType<Sprite>().ToDictionary(sprite => sprite.name);
        var closeUps = AssetDatabase.LoadAllAssetsAtPath(JarArtPath + "newjars.png")
            .OfType<Sprite>().ToDictionary(sprite => sprite.name);
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var puzzles = FindAll<ReactionPuzzleController>(scene);
            Assert.That(puzzles.Length, Is.EqualTo(3));
            foreach (var puzzle in puzzles)
            {
                Transform bay = puzzle.transform.parent;
                var shelf = bay.Find("OutputShelf/Shelf");
                var bench = shelf.Find("Visual").GetComponent<SpriteRenderer>();
                Assert.That(bench.sprite.name, Is.EqualTo("extra_furniture (1)_19"), bay.name);
                Assert.That(bench.bounds.size.x, Is.InRange(3.4f, 3.7f), bay.name);
                Assert.That(shelf.GetComponent<BoxCollider2D>().bounds.size.x,
                    Is.EqualTo(bench.bounds.size.x).Within(0.15f), bay.name);

                var carts = bay.GetComponentsInChildren<ReactionPushToken>(true);
                Assert.That(carts.Select(cart => cart.ComponentId), Is.EquivalentTo(
                    puzzle.Definition.transformations.SelectMany(recipe => recipe.reactantComponentIds)
                        .Distinct()), bay.name);
                foreach (var cart in carts)
                {
                    Assert.That(cart.transform.Find("Box").GetComponent<SpriteRenderer>().sprite.name,
                        Is.EqualTo("extra_furniture (1)_2"), cart.name);
                    string miniature = cart.ComponentId.EndsWith("_acid") ? "JARS_34" : "JARS_35";
                    Assert.That(cart.transform.Find("Jar").GetComponent<SpriteRenderer>().sprite,
                        Is.SameAs(miniatures[miniature]), cart.name);

                    var inspection = cart.GetComponentInChildren<ReactionReagentInspection>();
                    Assert.That(inspection, Is.Not.Null, cart.name);
                    var closeUp = (Sprite)new SerializedObject(inspection)
                        .FindProperty("closeUp").objectReferenceValue;
                    Assert.That(closeUp, Is.SameAs(closeUps[$"newjars_{ReagentCloseUpFrames[cart.ComponentId]}"]),
                        cart.name);
                }
                foreach (var dock in bay.GetComponentsInChildren<ReactionInputDock2D>())
                {
                    var visual = dock.transform.Find("DockVisual").GetComponent<SpriteRenderer>();
                    Assert.That(visual.sprite.name,
                        Is.EqualTo(dock.SlotId == "acid" ? "extra_furniture (1)_10" : "extra_furniture (1)_15"));
                    var pad = dock.GetComponent<BoxCollider2D>();
                    Assert.That(pad.isTrigger, Is.True);
                    var roleLabel = dock.transform.Find("RoleLabel").GetComponent<RectTransform>();
                    Assert.That(roleLabel.position.y, Is.LessThan(visual.bounds.min.y), dock.name);
                    Assert.That(carts.All(cart => pad.bounds.size.x > cart.GetComponent<BoxCollider2D>().bounds.size.x &&
                        pad.bounds.size.y > cart.GetComponent<BoxCollider2D>().bounds.size.y));
                }
                Assert.That(bay.GetComponentsInChildren<ProducedEsterSample>(), Is.Empty);
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void AllRoomThreeInspectionsUseTheFullSizeArtistJarSheet()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (var inspection in FindAll<ReactionReagentInspection>(scene))
            {
                var closeUp = (Sprite)new SerializedObject(inspection).FindProperty("closeUp").objectReferenceValue;
                AssertFullSize(closeUp);
            }

            foreach (var presenter in FindAll<ReactionTransformationPresenter>(scene))
            {
                SerializedProperty jars = new SerializedObject(presenter).FindProperty("productJarArt");
                Assert.That(jars.arraySize, Is.GreaterThan(0));
                for (int index = 0; index < jars.arraySize; index++)
                {
                    SerializedProperty entry = jars.GetArrayElementAtIndex(index);
                    string id = entry.FindPropertyRelative("componentId").stringValue;
                    var miniature = (Sprite)entry.FindPropertyRelative("miniature").objectReferenceValue;
                    var closeUp = (Sprite)entry.FindPropertyRelative("closeUp").objectReferenceValue;
                    Assert.That(miniature.name, Does.StartWith("JARS_"), id);
                    AssertFullSize(closeUp, id == "propyl_propanoate" ? "JARS_" : "newjars_");
                    if (id == "propyl_propanoate")
                        Assert.That(closeUp.name, Is.EqualTo("JARS_5"));
                    if (id == "water")
                        Assert.That(closeUp.name, Is.EqualTo("newjars_9"), id);
                    if (id == "propyl_ethanoate")
                        Assert.That(closeUp.name, Is.EqualTo("newjars_6"), id);
                }
            }
        }
        finally { EditorSceneManager.CloseScene(scene, true); }

        static void AssertFullSize(Sprite sprite, string atlas = "newjars_")
        {
            Assert.That(sprite, Is.Not.Null);
            Assert.That(sprite.name, Does.StartWith(atlas));
            Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(64f, 92f)), sprite.name);
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), sprite.name);
        }
    }

    [Test]
    public void SlidingWithinTheDockRegistersOnlyWhileFullyCentered()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            var puzzle = FindAll<ReactionPuzzleController>(scene)
                .Single(item => item.Definition.levelId == "room3_level2");
            var zone = puzzle.transform.parent.GetComponentInChildren<ReactionCombinationZone>();
            var dock = zone.GetComponentsInChildren<ReactionInputDock2D>()
                .Single(item => item.SlotId == "acid");
            var cart = puzzle.transform.parent.GetComponentsInChildren<ReactionPushToken>()
                .Single(item => item.ComponentId == "ethanoic_acid");
            var body = cart.GetComponent<BoxCollider2D>();
            var pad = dock.GetComponent<BoxCollider2D>();
            var art = dock.transform.Find("DockVisual").GetComponent<SpriteRenderer>();

            MoveCart(0.6f);
            Assert.That(pad.bounds.Intersects(body.bounds), Is.True);
            Send("OnTriggerEnter2D");
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _), Is.False,
                "Overlapping the pad without centering cannot reveal any acid pieces.");

            MoveCart(0f);
            Send("OnTriggerStay2D");
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out string id), Is.True);
            Assert.That(id, Is.EqualTo("ethanoic_acid"));
            Assert.That(art.sprite.name, Is.EqualTo("extra_furniture (1)_11"));

            MoveCart(-0.6f);
            Send("OnTriggerStay2D");
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _), Is.False);
            Assert.That(art.sprite.name, Is.EqualTo("extra_furniture (1)_10"));

            MoveCart(0f);
            Send("OnTriggerStay2D");
            zone.ResetZone();
            Assert.That(zone.TryGetSingleAcceptedDockComponent("acid", out _), Is.False);
            Assert.That(art.sprite.name, Is.EqualTo("extra_furniture (1)_10"));

            void MoveCart(float x)
            {
                cart.transform.position += pad.bounds.center - body.bounds.center + Vector3.right * x;
                Physics2D.SyncTransforms();
            }

            void Send(string method) => typeof(ReactionInputDock2D).GetMethod(method, Private)
                .Invoke(dock, new object[] { body });
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    private static T[] FindAll<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
}
