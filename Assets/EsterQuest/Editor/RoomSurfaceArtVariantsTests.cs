#if UNITY_EDITOR
using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EsterQuest.Editor.Tests
{
    public sealed class RoomSurfaceArtVariantsTests
    {
        private const string ClosedDoorAtlas = "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets (3).png";

        [TestCase("FunctionalGroupHall", 221, 232, 236)]
        [TestCase("EsterificationChambers", 213, 218, 230)]
        [TestCase("ReactionSetupWing", 231, 218, 217)]
        [TestCase("PurificationLab", 228, 228, 238)]
        [TestCase("AspirinApplicationChamber", 223, 230, 212)]
        public void JoinedWallPiecesUseTheirNumberedAtlasColor(
            string sceneName, byte red, byte green, byte blue)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform surface = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "RoomSurfaceArt");
                Color32 expected = new Color32(red, green, blue, 255);
                SpriteRenderer[] faces = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(item => item.name.StartsWith("WallRun_", StringComparison.Ordinal))
                    .ToArray();
                Assert.That(faces.Length, Is.GreaterThanOrEqualTo(3));
                foreach (SpriteRenderer face in faces)
                {
                    Color32 actual = face.color;
                    Assert.That(actual, Is.EqualTo(expected),
                        $"{sceneName}/{face.name} must use the same tint as the joined wall.");
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall")]
        [TestCase("EsterificationChambers")]
        [TestCase("ReactionSetupWing")]
        [TestCase("PurificationLab")]
        [TestCase("AspirinApplicationChamber")]
        public void NorthWallLampBackingsMatchTheWallFace(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform surface = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "RoomSurfaceArt");
                SpriteRenderer[] renderers = surface.GetComponentsInChildren<SpriteRenderer>(true);
                Color32 wallTint = renderers.Single(item =>
                    item.name == "WallRun_OuterNorthFace").color;
                SpriteRenderer[] lamps = renderers.Where(item =>
                    item.name.StartsWith("WallLamp_", StringComparison.Ordinal) &&
                    item.name.Contains("North") && item.enabled).ToArray();
                Assert.That(lamps.Length, Is.GreaterThan(0), sceneName + " needs north wall lamps.");
                foreach (SpriteRenderer lamp in lamps)
                    Assert.That((Color32)lamp.color, Is.EqualTo(wallTint),
                        sceneName + "/" + lamp.name + " has a visible opaque backing when its tint differs from the wall.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall", 2)]
        [TestCase("EsterificationChambers", 3)]
        [TestCase("ReactionSetupWing", 4)]
        [TestCase("PurificationLab", 5)]
        [TestCase("AspirinApplicationChamber", 6)]
        public void ApplyingTheFrameAgainRepairsExistingPieces(string sceneName, int wallNumber)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform surface = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "RoomSurfaceArt");
                SpriteRenderer floor = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "Floor_Tiled" || item.name == "FloorPattern");
                SpriteRenderer corner = surface.Find("WallRun_Corner_NW")
                    .GetComponent<SpriteRenderer>();
                SpriteRenderer rim = surface.Find("WallRun_OuterNorthRim")
                    .GetComponent<SpriteRenderer>();
                var sprites = AssetDatabase.LoadAllAssetsAtPath(
                        "Assets/EsterQuest/OwnAssets/RoomDesign/floors_walls.png")
                    .OfType<Sprite>().ToDictionary(sprite => sprite.name, sprite => sprite);

                corner.transform.position += new Vector3(1f, -1f);
                rim.transform.position += new Vector3(-1f, -1f);
                RoomSurfaceArtApply.RefreshExistingOuterFrame(surface, wallNumber, sprites);

                Assert.That(corner.bounds.min.x,
                    Is.EqualTo(floor.bounds.min.x - 0.1875f).Within(0.02f));
                Assert.That(corner.bounds.max.y,
                    Is.EqualTo(rim.bounds.max.y).Within(0.02f));
                Vector3 repairedCorner = corner.transform.position;
                Vector3 repairedRim = rim.transform.position;
                RoomSurfaceArtApply.RefreshExistingOuterFrame(surface, wallNumber, sprites);
                Assert.That(corner.transform.position, Is.EqualTo(repairedCorner));
                Assert.That(rim.transform.position, Is.EqualTo(repairedRim));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall", 2, "floor_2_thin")]
        [TestCase("EsterificationChambers", 3, "floor_3_thin")]
        [TestCase("ReactionSetupWing", 4, "floor_4_thin")]
        [TestCase("PurificationLab", 5, "floor_5_thin")]
        [TestCase("AspirinApplicationChamber", 6, "floor_6_thin")]
        public void RoomUsesItsAssignedFloorAndJoinedOuterWall(
            string sceneName, int wallNumber, string floorName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                GameObject surface = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "RoomSurfaceArt").gameObject;
                SpriteRenderer[] renderers = surface.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(renderers.Any(item => item.name.StartsWith("RoomCorner_", StringComparison.Ordinal)),
                    Is.False, "Old full-size corner stamps must not overlap the joined corner art.");
                SpriteRenderer floor = renderers.Single(item =>
                    item.name == "FloorPattern" || item.name == "Floor_Tiled");
                Assert.That(floor.sprite.name, Is.EqualTo(floorName));
                Assert.That(floor.sprite.rect.width, Is.EqualTo(32f));
                Assert.That(floor.sprite.pixelsPerUnit, Is.EqualTo(200f));

                SpriteRenderer Find(string name) => renderers.Single(item => item.name == name);
                SpriteRenderer northwest = Find("WallRun_Corner_NW");
                SpriteRenderer northeast = Find("WallRun_Corner_NE");
                SpriteRenderer southwest = Find("WallRun_Corner_SW");
                SpriteRenderer southeast = Find("WallRun_Corner_SE");
                SpriteRenderer northRim = Find("WallRun_OuterNorthRim");
                SpriteRenderer southRim = Find("WallRun_OuterSouthRim");
                SpriteRenderer northFace = Find("WallRun_OuterNorthFace");
                SpriteRenderer westRim = Find("WallRun_OuterWestRim");
                SpriteRenderer eastRim = Find("WallRun_OuterEastRim");

                Assert.That(northwest.sprite.name, Is.EqualTo($"wall_{wallNumber}_corner_nw"));
                Assert.That(northeast.sprite.name, Is.EqualTo($"wall_{wallNumber}_corner_ne"));
                Assert.That(southwest.sprite.name, Is.EqualTo($"wall_{wallNumber}_corner_sw"));
                Assert.That(southeast.sprite.name, Is.EqualTo($"wall_{wallNumber}_corner_se"));
                Assert.That(northRim.sprite.name, Is.EqualTo($"wall_{wallNumber}_north_rim"));
                Assert.That(westRim.sprite.name, Is.EqualTo($"wall_{wallNumber}_west_rim"));
                Assert.That(eastRim.sprite.name, Is.EqualTo($"wall_{wallNumber}_east_rim"));
                Assert.That(northFace.sprite.name, Is.EqualTo($"wall_{wallNumber}_face_fill"));
                Assert.That(northwest.bounds.min.x, Is.EqualTo(westRim.bounds.min.x).Within(0.02f));
                Assert.That(northeast.bounds.max.x, Is.EqualTo(eastRim.bounds.max.x).Within(0.02f));
                Assert.That(northwest.bounds.max.y, Is.EqualTo(northRim.bounds.max.y).Within(0.02f));
                Assert.That(northeast.bounds.max.y, Is.EqualTo(northRim.bounds.max.y).Within(0.02f));
                Assert.That(southRim.bounds.min.x,
                    Is.EqualTo(southwest.bounds.max.x).Within(0.02f),
                    "The lower trim must start at the inside edge of the southwest corner.");
                Assert.That(southRim.bounds.max.x,
                    Is.EqualTo(southeast.bounds.min.x).Within(0.02f),
                    "The lower trim must end at the inside edge of the southeast corner.");
                Assert.That(northRim.bounds.min.x, Is.LessThanOrEqualTo(northwest.bounds.max.x + 0.02f));
                Assert.That(northRim.bounds.max.x, Is.GreaterThanOrEqualTo(northeast.bounds.min.x - 0.02f));
                Assert.That(northFace.bounds.min.y, Is.LessThanOrEqualTo(floor.bounds.max.y + 0.5f));
                Assert.That(northFace.bounds.center.x, Is.EqualTo(floor.bounds.center.x).Within(0.02f),
                    "The wall must frame this room's floor, even when the scene root is offset.");
                Assert.That(northwest.bounds.min.x,
                    Is.EqualTo(floor.bounds.min.x - 0.1875f).Within(0.02f));
                Assert.That(northeast.bounds.max.x,
                    Is.EqualTo(floor.bounds.max.x + 0.1875f).Within(0.02f));
                Assert.That(floor.sortingOrder, Is.LessThan(northFace.sortingOrder));
                Assert.That(northFace.sortingOrder, Is.LessThan(northRim.sortingOrder));
                foreach (SpriteRenderer lamp in renderers.Where(item =>
                             item.name.StartsWith("WallLamp_", StringComparison.Ordinal)))
                {
                    if (lamp.name.Contains("South"))
                        Assert.That(lamp.enabled, Is.False,
                            "This top-down wall style lights the north wall, not the floor edge.");
                    if (lamp.name.Contains("North"))
                    {
                        Assert.That(lamp.enabled, Is.True);
                        Assert.That(lamp.bounds.center.y, Is.GreaterThan(northFace.bounds.min.y));
                        Assert.That(lamp.bounds.center.y, Is.LessThan(northFace.bounds.max.y));
                    }
                }

                SpriteRenderer lowerWest = renderers.SingleOrDefault(item =>
                    item.name == "WallRun_OuterWestRimLower1");
                SpriteRenderer lowerEast = renderers.SingleOrDefault(item =>
                    item.name == "WallRun_OuterEastRimLower1");
                if (sceneName == "EsterificationChambers" || sceneName == "ReactionSetupWing")
                    Assert.That(westRim.bounds.min.y - lowerWest.bounds.max.y,
                        Is.GreaterThan(1f), "The west doorway must remain open.");
                if (sceneName != "AspirinApplicationChamber")
                    Assert.That(eastRim.bounds.min.y - lowerEast.bounds.max.y,
                        Is.GreaterThan(1f), "The east doorway must remain open.");

                foreach (SpriteRenderer art in renderers.Where(item =>
                             item.name.StartsWith("WallRun_", StringComparison.Ordinal)))
                    Assert.That(art.GetComponent<Collider2D>(), Is.Null,
                        $"Decorative wall {art.name} must not alter gameplay collision.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall", 2, "Wall_Middle", false)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle2", true)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle3", false)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle4", true)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle5", false)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle6", true)]
        [TestCase("FunctionalGroupHall", 2, "Wall_Middle7", false)]
        [TestCase("EsterificationChambers", 3, "Divider_48_North", false)]
        [TestCase("EsterificationChambers", 3, "Divider_48_South", false)]
        [TestCase("EsterificationChambers", 3, "Divider_90_North", false)]
        [TestCase("EsterificationChambers", 3, "Divider_90_South", false)]
        [TestCase("ReactionSetupWing", 4, "Divider_North", false)]
        [TestCase("ReactionSetupWing", 4, "Divider_South", false)]
        [TestCase("PurificationLab", 5, "DividerUpper", false)]
        [TestCase("PurificationLab", 5, "DividerLower", false)]
        [TestCase("AspirinApplicationChamber", 6, "Room6GuideWall", true)]
        public void EachSharedDividerHasMatchingWallFacesAndEdges(
            string sceneName, int wallNumber, string dividerName, bool horizontal)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform[] all = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                Transform surface = all.Single(item => item.name == "RoomSurfaceArt");
                Transform divider = all.Single(item => item.name == dividerName &&
                    item.GetComponent<Collider2D>() != null);
                Bounds physical = divider.GetComponent<Collider2D>().bounds;
                string prefix = "WallRun_Inner_" + dividerName + "_";
                SpriteRenderer Face(string suffix) => surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == prefix + suffix);
                SpriteRenderer face = Face("Face");
                Assert.That(face.sprite.name, Is.EqualTo($"wall_{wallNumber}_face_fill"));
                Assert.That(face.GetComponent<Collider2D>(), Is.Null);
                if (horizontal)
                {
                    SpriteRenderer north = Face("NorthRim");
                    SpriteRenderer south = Face("SouthRim");
                    Assert.That(north.sprite.name, Is.EqualTo($"wall_{wallNumber}_north_rim"));
                    Assert.That(south.sprite.name, Is.EqualTo($"wall_{wallNumber}_north_rim"));
                    Assert.That(north.bounds.max.y, Is.GreaterThan(south.bounds.min.y));
                    Assert.That(face.bounds.min.x, Is.LessThanOrEqualTo(physical.min.x + 0.02f));
                    Assert.That(face.bounds.max.x, Is.GreaterThanOrEqualTo(physical.max.x - 0.02f));
                    if (sceneName == "FunctionalGroupHall")
                    {
                        SpriteRenderer wallBase = Face("Base");
                        Assert.That(physical.size.y, Is.GreaterThanOrEqualTo(2.8f));
                        Assert.That(face.bounds.min.y, Is.LessThanOrEqualTo(physical.min.y + 0.02f));
                        Assert.That(face.bounds.max.y, Is.GreaterThanOrEqualTo(physical.max.y - 0.02f));
                        Assert.That(wallBase.sprite.name, Is.EqualTo("wall_2_wall_base"));
                        Assert.That(wallBase.bounds.min.y,
                            Is.LessThanOrEqualTo(physical.min.y + 0.55f));
                        Assert.That(south.enabled, Is.False,
                            "The old underside rim would double the shared wall base.");
                    }
                }
                else
                {
                    SpriteRenderer west = Face("WestRim");
                    SpriteRenderer east = Face("EastRim");
                    Assert.That(west.sprite.name, Is.EqualTo($"wall_{wallNumber}_west_rim"));
                    Assert.That(east.sprite.name, Is.EqualTo($"wall_{wallNumber}_east_rim"));
                    Assert.That(west.bounds.min.x, Is.LessThanOrEqualTo(physical.min.x + 0.02f));
                    Assert.That(east.bounds.max.x, Is.GreaterThanOrEqualTo(physical.max.x - 0.02f));
                    if (sceneName == "FunctionalGroupHall" && dividerName == "Wall_Middle7")
                    {
                        SpriteRenderer sharedTop = surface.GetComponentsInChildren<SpriteRenderer>(true)
                            .Single(item => item.name == "WallRun_Inner_Wall_Middle4_NorthRim");
                        Assert.That(Mathf.Abs(face.bounds.min.y - sharedTop.bounds.max.y),
                            Is.LessThan(0.3f), "The upper divider art must stop at the shared wall top.");
                    }
                    else
                        Assert.That(face.bounds.min.y, Is.LessThanOrEqualTo(physical.min.y + 0.02f));
                    float beamBottom = surface.Find("WallRun_OuterNorthBase")
                        .GetComponent<SpriteRenderer>().bounds.min.y;
                    if (physical.min.y < beamBottom && physical.max.y > beamBottom)
                    {
                        foreach (SpriteRenderer part in new[] { face, west, east })
                            Assert.That(part.bounds.max.y, Is.EqualTo(beamBottom).Within(0.02f),
                                part.name + " meets the underside of the north beam.");
                    }
                    else
                        Assert.That(face.bounds.max.y, Is.GreaterThanOrEqualTo(physical.max.y - 0.02f));
                }
                Assert.That(surface.GetComponentsInChildren<SpriteRenderer>(true).Any(item =>
                    item.name == "WallRun_" + dividerName), Is.False,
                    "The old flat divider must not cover the new wall.");
                SpriteRenderer placeholder = divider.GetComponent<SpriteRenderer>();
                if (placeholder != null)
                    Assert.That(placeholder.enabled, Is.False,
                        "The physical wall's white square must not cover the colored face.");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall", "ExitDoorToEsterification")]
        [TestCase("EsterificationChambers", "ExitDoorToReactionSetupWing")]
        [TestCase("ReactionSetupWing", "ExitDoorToPurificationLab")]
        [TestCase("PurificationLab", "ExitDoorToFinalChamber")]
        public void EastPassageUsesArtistSideDoorInItsWallOpening(string sceneName, string doorName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform door = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == doorName);
                SpriteRenderer wood = door.GetComponentsInChildren<SpriteRenderer>(true).Single(renderer =>
                    renderer.enabled && renderer.sprite != null && renderer.sprite.name == "door_east_closed");
                AssertArtistClosedDoor(wood.sprite);
                Transform surface = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == "RoomSurfaceArt");
                SpriteRenderer upper = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "WallRun_OuterEastRim");
                SpriteRenderer lower = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "WallRun_OuterEastRimLower1");
                float openingY = (upper.bounds.min.y + lower.bounds.max.y) * 0.5f;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, wood.transform.eulerAngles.z)),
                    Is.LessThan(1f), "The closed side artwork is already in the correct orientation.");
                Assert.That(wood.bounds.size.x / wood.bounds.size.y,
                    Is.EqualTo(5f / 32f).Within(0.01f), "The art must scale uniformly.");
                float openingHeight = upper.bounds.min.y - lower.bounds.max.y;
                Assert.That(wood.bounds.size.y, Is.EqualTo(openingHeight).Within(0.02f));
                Assert.That(wood.bounds.max.x, Is.EqualTo(upper.bounds.max.x).Within(0.02f));
                Assert.That(wood.bounds.center.y, Is.EqualTo(openingY).Within(0.3f));
                Component controller = door.GetComponent<LevelGate>();
                if (sceneName == "FunctionalGroupHall")
                {
                    SceneTransitionTrigger transition = scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<SceneTransitionTrigger>(true)).Single();
                    var serialized = new SerializedObject(transition);
                    Assert.That(serialized.FindProperty("lockedDoorVisual")
                        .objectReferenceValue, Is.SameAs(wood), "This exit unlocks through the transition trigger.");
                    var barrier = door.GetComponent<BoxCollider2D>();
                    Assert.That(barrier, Is.Not.Null, "The locked exit must block the player.");
                    Assert.That(barrier.enabled && !barrier.isTrigger, Is.True);
                    Assert.That(barrier.bounds.min.y, Is.EqualTo(lower.bounds.max.y).Within(0.02f));
                    Assert.That(barrier.bounds.max.y, Is.EqualTo(upper.bounds.min.y).Within(0.02f));
                    Assert.That(serialized.FindProperty("lockedDoorCollider").objectReferenceValue,
                        Is.SameAs(barrier));
                    controller = transition;
                }
                AssertSideLeafHingesAtJamb(door, controller, upper.bounds.max.x, upper.bounds.min.y);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("EsterificationChambers")]
        [TestCase("ReactionSetupWing")]
        public void WestEntranceDoorFitsTheWallOpening(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform[] all = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                Transform door = all.Single(item => item.name == "EntranceDoorClosed");
                SpriteRenderer wood = door.GetComponentsInChildren<SpriteRenderer>(true).Single(item =>
                    item.enabled && item.sprite != null && item.sprite.name == "door_west_closed");
                AssertArtistClosedDoor(wood.sprite);
                Transform surface = all.Single(item => item.name == "RoomSurfaceArt");
                SpriteRenderer upper = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "WallRun_OuterWestRim");
                SpriteRenderer lower = surface.GetComponentsInChildren<SpriteRenderer>(true)
                    .Single(item => item.name == "WallRun_OuterWestRimLower1");
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, wood.transform.eulerAngles.z)), Is.LessThan(1f));
                Assert.That(wood.bounds.size.x / wood.bounds.size.y, Is.EqualTo(5f / 32f).Within(0.01f));
                Assert.That(wood.bounds.min.x, Is.EqualTo(upper.bounds.min.x).Within(0.02f));
                Assert.That(wood.bounds.center.y,
                    Is.EqualTo((upper.bounds.min.y + lower.bounds.max.y) * 0.5f).Within(0.3f));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [TestCase("FunctionalGroupHall", "GateToLevel3")]
        [TestCase("EsterificationChambers", "GateToLevel2")]
        [TestCase("EsterificationChambers", "GateToLevel3")]
        [TestCase("ReactionSetupWing", "GateToLevel2")]
        [TestCase("PurificationLab", "GateToLevel2")]
        public void InteriorSideGateStaysWithinItsOpening(string sceneName, string gateName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform gate = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Single(item => item.name == gateName);
                SpriteRenderer wood = gate.GetComponentsInChildren<SpriteRenderer>(true).Single(item =>
                    item.enabled && item.sprite != null && item.sprite.name == "door_east_closed");
                AssertArtistClosedDoor(wood.sprite);
                Bounds opening = gate.GetComponent<Collider2D>().bounds;
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(0f, wood.transform.eulerAngles.z)), Is.LessThan(1f));
                Assert.That(wood.bounds.size.y, Is.EqualTo(opening.size.y).Within(0.02f));
                Assert.That(wood.bounds.size.x / wood.bounds.size.y, Is.EqualTo(5f / 32f).Within(0.01f));
                Assert.That(wood.bounds.max.x, Is.EqualTo(opening.center.x - 0.225f).Within(0.02f),
                    "The panel must stay on the side that is visible before crossing.");
                Assert.That(wood.bounds.center.y, Is.EqualTo(opening.center.y).Within(0.2f));
                var levelGate = new SerializedObject(gate.GetComponent<LevelGate>());
                Sprite destinationSide = levelGate.FindProperty("sealedDoorArt").objectReferenceValue as Sprite;
                Assert.That(destinationSide?.name, Is.EqualTo("door_west_closed"));
                AssertArtistClosedDoor(destinationSide);
                Vector2 localShift = levelGate.FindProperty("sealedDoorOffset").vector2Value;
                float sealedMinX = wood.bounds.min.x + gate.TransformVector(localShift).x;
                Assert.That(sealedMinX, Is.EqualTo(opening.center.x + 0.225f).Within(0.02f),
                    "The reverse view must stay inside the destination chamber's frame.");
                AssertSideLeafHingesAtJamb(gate, gate.GetComponent<LevelGate>(),
                    wood.bounds.max.x, opening.max.y);
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        private static void AssertArtistClosedDoor(Sprite sprite)
        {
            Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo(ClosedDoorAtlas), sprite.name);
            Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Point), sprite.name);
        }

        private static void AssertSideLeafHingesAtJamb(
            Transform door, Component controller, float jambX, float jambY)
        {
            var leaf = door.Find("OpenDoorArt")?.GetComponent<SpriteRenderer>();
            Assert.That(leaf, Is.Not.Null);
            Assert.That(leaf.sprite.name, Is.EqualTo("door_east_open"));
            Assert.That(leaf.enabled, Is.False, "The swung-out leaf is hidden until the passage unlocks.");
            Assert.That(leaf.sprite.pivot.x, Is.EqualTo(leaf.sprite.rect.width).Within(0.01f));
            Assert.That(leaf.sprite.pivot.y, Is.EqualTo(10f).Within(0.01f),
                "The artwork pivots at the bottom of its hinge edge.");
            Assert.That(leaf.transform.position.x, Is.EqualTo(jambX).Within(0.02f));
            Assert.That(leaf.transform.position.y, Is.EqualTo(jambY).Within(0.02f),
                "The bottom of the hinge sits at the top of the doorway.");
            Assert.That(leaf.bounds.max.x, Is.EqualTo(jambX).Within(0.02f));
            Assert.That(new SerializedObject(controller).FindProperty("openDoorVisual")
                .objectReferenceValue, Is.SameAs(leaf));
        }

        [TestCase("FunctionalGroupHall")]
        [TestCase("EsterificationChambers")]
        [TestCase("ReactionSetupWing")]
        [TestCase("PurificationLab")]
        [TestCase("AspirinApplicationChamber")]
        public void PhysicalWallPlaceholdersCannotCoverColoredWallArt(string sceneName)
        {
            Scene scene = EditorSceneManager.OpenScene(
                $"Assets/EsterQuest/Scenes/Rooms/{sceneName}.unity", OpenSceneMode.Additive);
            try
            {
                Transform[] all = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
                Transform[] walls = all.Where(item => item.GetComponent<BoxCollider2D>() != null &&
                    (item.name.StartsWith("Wall_", StringComparison.Ordinal) ||
                     item.name.StartsWith("Divider", StringComparison.Ordinal) ||
                     item.name == "Room6GuideWall")).ToArray();
                Assert.That(walls.Length, Is.GreaterThan(0));
                foreach (Transform wall in walls)
                {
                    SpriteRenderer[] placeholders = wall.GetComponentsInChildren<SpriteRenderer>(true)
                        .Where(renderer => renderer.transform == wall || renderer.name == "Visual").ToArray();
                    foreach (SpriteRenderer placeholder in placeholders)
                        Assert.That(placeholder.enabled, Is.False,
                            $"{sceneName}/{wall.name}/{placeholder.name} is still covering the numbered wall art.");
                }
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void EachColoredRimRepeatsThePixelsOfItsOwnCorners()
        {
            Texture2D atlas = new Texture2D(2, 2);
            try
            {
                Assert.That(ImageConversion.LoadImage(atlas,
                    System.IO.File.ReadAllBytes(
                        "Assets/EsterQuest/OwnAssets/RoomDesign/floors_walls.png")), Is.True);
                Sprite[] sprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                    "Assets/EsterQuest/OwnAssets/RoomDesign/floors_walls.png")
                    .OfType<Sprite>().ToArray();
                Sprite Find(string name) => sprites.Single(item => item.name == name);
                Color32 Pixel(Sprite sprite, int x, int y) => atlas.GetPixel(
                    (int)sprite.rect.x + x, (int)sprite.rect.y + y);
                for (int wall = 2; wall <= 6; wall++)
                {
                    Sprite northwest = Find($"wall_{wall}_corner_nw");
                    Sprite northeast = Find($"wall_{wall}_corner_ne");
                    Sprite top = Find($"wall_{wall}_north_rim");
                    Sprite west = Find($"wall_{wall}_west_rim");
                    Sprite east = Find($"wall_{wall}_east_rim");
                    for (int y = 0; y < 6; y++)
                    {
                        Assert.That(Pixel(top, 0, y), Is.EqualTo(Pixel(northwest, 13, y + 8)));
                        Assert.That(Pixel(top, 0, y), Is.EqualTo(Pixel(northeast, 0, y + 8)));
                    }
                    for (int x = 0; x < 6; x++)
                    {
                        Assert.That(Pixel(west, x, 0), Is.EqualTo(Pixel(northwest, x, 0)));
                        Assert.That(Pixel(east, x, 0), Is.EqualTo(Pixel(northeast, x + 8, 0)));
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(atlas); }
        }
    }
}
#endif
