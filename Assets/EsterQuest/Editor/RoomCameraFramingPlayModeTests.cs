using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEditor.TestTools;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class RoomCameraFramingPlayModeTests
{
    [Test]
    public void EveryRoomCameraStopsAtItsRenderedOuterWallEdges()
    {
        Scene previous = SceneManager.GetActiveScene();
        foreach (string name in new[] {
            "IntroductionHub", "FunctionalGroupHall", "EsterificationChambers",
            "ReactionSetupWing", "PurificationLab", "AspirinApplicationChamber" })
        {
            Scene scene = EditorSceneManager.OpenScene(
                "Assets/EsterQuest/Scenes/Rooms/" + name + ".unity", OpenSceneMode.Additive);
            GameObject cameraObject = null;
            GameObject playerObject = null;
            try
            {
                SceneManager.SetActiveScene(scene);
                var roots = scene.GetRootGameObjects();
                var art = roots.SelectMany(root =>
                    root.GetComponentsInChildren<SpriteRenderer>(true)).ToArray();
                var corners = art.Where(item => item.name.StartsWith("WallRun_Corner_"))
                    .ToArray();
                Assert.That(corners.Length, Is.EqualTo(4), name);
                Bounds outer = corners[0].bounds;
                for (int index = 1; index < corners.Length; index++)
                    outer.Encapsulate(corners[index].bounds);
                Bounds floor = art.Single(item => item.name == "Floor_Tiled" ||
                    item.name == "FloorPattern").bounds;
                var zones = roots.SelectMany(root =>
                    root.GetComponentsInChildren<RoomCameraZone2D>(true)).ToArray();
                Assert.That(zones.Length, Is.GreaterThan(0), name);

                playerObject = new GameObject("Camera boundary test player");
                playerObject.transform.position = zones[0].ActivationRegion.bounds.center;
                SceneManager.MoveGameObjectToScene(playerObject, scene);
                cameraObject = new GameObject("Camera boundary test camera");
                SceneManager.MoveGameObjectToScene(cameraObject, scene);
                var camera = cameraObject.AddComponent<CinemachineCamera>();
                cameraObject.AddComponent<CinemachineConfiner2D>();
                var binder = cameraObject.AddComponent<RoomCameraZoneBinder>();
                camera.Follow = playerObject.transform;
                binder.RebindActiveScene();
                Physics2D.SyncTransforms();

                const float viewportInset = 0.2f;
                const float edgeTolerance = 0.06f;
                foreach (RoomCameraZone2D zone in zones)
                {
                    playerObject.transform.position = zone.ActivationRegion.bounds.center;
                    Physics2D.SyncTransforms();
                    binder.EvaluatePlayerPosition();
                    Assert.That(binder.CurrentZone, Is.SameAs(zone),
                        name + " " + zone.ZoneId + " camera selection");
                    Bounds activation = zone.ActivationRegion.bounds;
                    Bounds view = zone.VisibleWallBounds.bounds;
                    float halfHeight = camera.Lens.OrthographicSize;
                    float aspect = Camera.main != null ? Camera.main.aspect : 16f / 9f;
                    Assert.That(2f * halfHeight, Is.LessThanOrEqualTo(view.size.y - 0.4f + 0.01f),
                        name + " " + zone.ZoneId + " vertical lens fit");
                    Assert.That(2f * halfHeight * aspect,
                        Is.LessThanOrEqualTo(view.size.x - 0.4f + 0.01f),
                        name + " " + zone.ZoneId + " horizontal lens fit");
                    if (Mathf.Abs(activation.min.x - floor.min.x) <= 3f)
                        Assert.That(view.min.x + viewportInset,
                            Is.EqualTo(outer.min.x + 0.03f).Within(edgeTolerance),
                            name + " " + zone.ZoneId + " west wall");
                    if (Mathf.Abs(activation.max.x - floor.max.x) <= 3f)
                        Assert.That(view.max.x - viewportInset,
                            Is.EqualTo(outer.max.x - 0.03f).Within(edgeTolerance),
                            name + " " + zone.ZoneId + " east wall");
                    if (Mathf.Abs(activation.min.y - floor.min.y) <= 3f)
                        Assert.That(view.min.y + viewportInset,
                            Is.EqualTo(outer.min.y + 0.03f).Within(edgeTolerance),
                            name + " " + zone.ZoneId + " south wall");
                    if (Mathf.Abs(activation.max.y - floor.max.y) <= 3f)
                        Assert.That(view.max.y - viewportInset,
                            Is.EqualTo(outer.max.y - 0.03f).Within(edgeTolerance),
                            name + " " + zone.ZoneId + " north wall");
                }
            }
            finally
            {
                if (cameraObject != null) Object.DestroyImmediate(cameraObject);
                if (playerObject != null) Object.DestroyImmediate(playerObject);
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    [Test]
    public void Room6StopsAtGuideWallUntilEastTurn()
    {
        var root = new GameObject("Room 6 camera limit test");
        try
        {
            Room6InteriorViewportLimit2D limit =
                root.AddComponent<Room6InteriorViewportLimit2D>();
            limit.Configure(-1.1f, 24f, 33f);
            foreach (float halfHeight in new[] { 6.5f, 5f })
            {
                float fullMinimum = -31.8f + halfHeight;
                float northMinimum = limit.MinimumCameraY(0f, 4f,
                    halfHeight, fullMinimum);
                Assert.That(northMinimum - halfHeight,
                    Is.InRange(-1.7f, -1.4f),
                    "The guide wall must enter the north-row view without exposing the south stations.");
                float turning = limit.MinimumCameraY(28.5f, 4f,
                    halfHeight, fullMinimum);
                Assert.That(turning, Is.LessThan(northMinimum));
                Assert.That(turning, Is.GreaterThan(fullMinimum));
                Assert.That(limit.MinimumCameraY(33f, 4f,
                    halfHeight, fullMinimum), Is.EqualTo(fullMinimum).Within(0.001f));
                Assert.That(limit.MinimumCameraY(0f, -5f,
                    halfHeight, fullMinimum), Is.EqualTo(fullMinimum).Within(0.001f));
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void IntroductionHubCameraFramesTheDoorFromThePlayableRoom()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            RoomCameraZone2D zone = roots
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub");
            Transform spawn = roots
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.name == "PlayerSpawn");
            Bounds door = roots
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Single(item => item.name == "DoorArt").bounds;
            Bounds cameraBounds = zone.VisibleWallBounds.bounds;
            Assert.That(spawn.position.x, Is.EqualTo(30f).Within(0.01f),
                "The hub is authored under a root translated to world x=30.");
            Assert.That(zone.Contains(spawn.position), Is.True,
                "The room camera must bind when the player spawns.");
            Assert.That(zone.Contains(new Vector2(38f, -4f)), Is.True,
                "The authored Bootstrap entrance must be inside this room.");
            Assert.That(zone.Contains(new Vector2(door.center.x, door.min.y - 0.3f)),
                Is.True, "The room camera must stay bound at the exit approach.");
            Assert.That(cameraBounds.min.x, Is.InRange(14f, 15f));
            Assert.That(cameraBounds.max.x, Is.InRange(45f, 46f));
            Assert.That(cameraBounds.center.x, Is.EqualTo(30f).Within(0.01f),
                "The camera must stop at the room's east wall.");
            Assert.That(cameraBounds.max.y - 0.2f - door.max.y,
                Is.GreaterThanOrEqualTo(0.8f),
                "The door's top frame needs visible wall above it after viewport clamping.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubSideWallOutlinesRemainVisibleAtCameraStops()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            Bounds view = roots
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub").VisibleWallBounds.bounds;
            var renderers = roots
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true));
            SpriteRenderer west = renderers.Single(item => item.name == "WallRun_Wall_West");
            SpriteRenderer east = renderers.Single(item => item.name == "WallRun_Wall_East");

            // RoomCameraViewportClamp2D keeps the viewport 0.2 units inside
            // the camera zone. The outermost atlas pixel carries each side's
            // dark outline; clipping that pixel leaves only cream wall fill.
            const float cameraInset = 0.2f;
            float westPixel = west.bounds.size.x / west.sprite.rect.width;
            float eastPixel = east.bounds.size.x / east.sprite.rect.width;
            float westOutlineCenter = west.bounds.min.x + westPixel * 0.5f;
            float eastOutlineCenter = east.bounds.max.x - eastPixel * 0.5f;
            Assert.That(view.min.x + cameraInset,
                Is.LessThanOrEqualTo(westOutlineCenter),
                "The west wall outline must be visible when the camera stops there.");
            Assert.That(view.max.x - cameraInset,
                Is.GreaterThanOrEqualTo(eastOutlineCenter),
                "The east wall outline must be visible when the camera stops there.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubPlayerCanReachVisibleSideAndSouthWallTrim()
    {
        Scene room = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        Scene bootstrap = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
        try
        {
            BoxCollider2D[] walls = room.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<BoxCollider2D>(true))
                .ToArray();
            SpriteRenderer[] art = room.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .ToArray();
            GameObject player = bootstrap.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.name == "Player").gameObject;
            Bounds body = player.GetComponent<BoxCollider2D>().bounds;
            // The 32-pixel player frames have transparent side padding. The
            // painted down-facing silhouette spans columns 7..24 and reaches
            // the bottom row: 0.54 and 0.96 world units at 6x / 100 PPU.
            const float paintedHalfWidth = 0.54f;
            const float paintedBelowCenter = 0.96f;
            Bounds west = walls.Single(item => item.name == "Wall_West").bounds;
            Bounds east = walls.Single(item => item.name == "Wall_East").bounds;
            Bounds south = walls.Single(item => item.name == "Wall_South").bounds;
            Bounds westTrim = art.Single(item =>
                item.name == "WallRun_Wall_West").bounds;
            Bounds eastTrim = art.Single(item =>
                item.name == "WallRun_Wall_East").bounds;
            Bounds southTrim = art.Single(item =>
                item.name == "WallRun_Wall_South").bounds;

            float westVisualEdge = west.max.x + body.extents.x -
                paintedHalfWidth;
            float eastVisualEdge = east.min.x - body.extents.x +
                paintedHalfWidth;
            float southVisualEdge = south.max.y + body.extents.y -
                paintedBelowCenter;
            float westGap = westVisualEdge - westTrim.max.x;
            float eastGap = eastTrim.min.x - eastVisualEdge;
            float southGap = southVisualEdge - southTrim.max.y;
            foreach (float gap in new[] { westGap, eastGap, southGap })
            {
                Assert.That(gap, Is.InRange(0.03f, 0.15f),
                    $"The visible player should stop close to, but not clip, " +
                    $"the wall trim. West={westGap:F3}, east={eastGap:F3}, " +
                    $"south={southGap:F3} world units.");
            }
        }
        finally
        {
            EditorSceneManager.CloseScene(bootstrap, true);
            EditorSceneManager.CloseScene(room, true);
        }
    }

    [Test]
    public void IntroductionHubWallArtAndCollidersContainTheVisiblePlayer()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            var colliders = roots.SelectMany(root =>
                root.GetComponentsInChildren<BoxCollider2D>(true));
            var renderers = roots.SelectMany(root =>
                root.GetComponentsInChildren<SpriteRenderer>(true));
            Bounds northLeft = colliders.Single(item =>
                item.name == "Wall_North (left)").bounds;
            Bounds northRight = colliders.Single(item =>
                item.name == "Wall_North (right)").bounds;
            Bounds south = colliders.Single(item => item.name == "Wall_South").bounds;
            Bounds west = colliders.Single(item => item.name == "Wall_West").bounds;
            Bounds east = colliders.Single(item => item.name == "Wall_East").bounds;
            Bounds northArt = renderers.Single(item =>
                item.name == "WallRun_Wall_North_left_Base").bounds;
            Bounds upperWall = renderers.Single(item =>
                item.name == "WallRun_Wall_North_Upper").bounds;
            SpriteRenderer extensionRenderer = renderers.Single(item =>
                item.name == "WallRun_Wall_North_Extension");
            Bounds extension = extensionRenderer.bounds;
            SpriteRenderer doorRenderer = renderers.Single(item =>
                item.name == "DoorArt");
            Bounds doorArt = doorRenderer.bounds;
            Bounds westArt = renderers.Single(item =>
                item.name == "WallRun_Wall_West").bounds;
            Bounds eastArt = renderers.Single(item =>
                item.name == "WallRun_Wall_East").bounds;
            SpriteRenderer floorTile = renderers.Single(item =>
                item.name == "Floor_Tiled");
            SpriteRenderer westWall = renderers.Single(item =>
                item.name == "WallRun_Wall_West");
            SpriteRenderer eastWall = renderers.Single(item =>
                item.name == "WallRun_Wall_East");
            SpriteRenderer southWallFace = renderers.Single(item =>
                item.name == "WallRun_Wall_South_Face");
            Bounds southFace = renderers.Single(item =>
                item.name == "WallRun_Wall_South_Face").bounds;
            Bounds leftBase = renderers.Single(item =>
                item.name == "WallRun_Wall_North_left_Base").bounds;
            Bounds rightBase = renderers.Single(item =>
                item.name == "WallRun_Wall_North_right_Base").bounds;
            Bounds leftFace = renderers.Single(item =>
                item.name == "WallRun_Wall_North_left").bounds;
            Bounds rightFace = renderers.Single(item =>
                item.name == "WallRun_Wall_North_right").bounds;
            SpriteRenderer northWall = renderers.Single(item =>
                item.name == "WallRun_Wall_North_left");
            SpriteRenderer doorBackdrop = renderers.FirstOrDefault(item =>
                item.name == "WallRun_Door_Backdrop");
            SpriteRenderer exteriorRenderer = renderers.Single(item =>
                item.name == "RoomExteriorBackdrop");
            Bounds exterior = exteriorRenderer.bounds;
            Bounds cameraBounds = roots.SelectMany(root =>
                root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub").VisibleWallBounds.bounds;

            Assert.That(northRight.min.x - northLeft.max.x,
                Is.GreaterThanOrEqualTo(1f), "The player body needs a door gap.");
            Assert.That(northLeft.min.y - 0.5f + 0.72f,
                Is.LessThanOrEqualTo(northArt.min.y + 0.01f),
                "The highest walking frame must stop below the north wall.");
            Assert.That(south.max.y + 0.5f - 0.96f,
                Is.GreaterThanOrEqualTo(floorTile.bounds.min.y - 0.01f),
                "The lowest walking frame must stop at the south floor edge.");
            Assert.That(west.max.x + 0.5f - 0.54f,
                Is.GreaterThanOrEqualTo(floorTile.bounds.min.x - 0.01f));
            Assert.That(east.min.x - 0.5f + 0.54f,
                Is.LessThanOrEqualTo(floorTile.bounds.max.x + 0.01f));
            Assert.That(doorArt.size.x, Is.EqualTo(doorArt.size.y).Within(0.01f),
                "The door must scale uniformly in both directions.");
            Assert.That(westArt.max.x - cameraBounds.min.x, Is.GreaterThan(0.3f),
                "The six-pixel west molding must remain inside the room view.");
            Assert.That(cameraBounds.max.x - eastArt.min.x, Is.GreaterThan(0.3f),
                "The six-pixel east molding must remain inside the room view.");
            Assert.That(southFace.min.y,
                Is.GreaterThanOrEqualTo(cameraBounds.min.y + 0.2f),
                "The south wall fill must stay inside the visible corner frame.");
            Assert.That(floorTile.color.a, Is.EqualTo(1f).Within(0.01f),
                "The assigned plain floor tile must not wash out over the white backing.");
            Assert.That(westWall.sortingOrder,
                Is.GreaterThan(floorTile.sortingOrder));
            Assert.That(eastWall.sortingOrder,
                Is.GreaterThan(floorTile.sortingOrder));
            Assert.That(southWallFace.sortingOrder,
                Is.LessThan(westWall.sortingOrder),
                "The south face must sit behind the matching side and corner rims.");
            // The door crop has one transparent source pixel along these edges.
            float doorPixelX = doorArt.size.x / doorRenderer.sprite.rect.width;
            float doorPixelY = doorArt.size.y / doorRenderer.sprite.rect.height;
            float visibleDoorLeft = doorArt.min.x + doorPixelX;
            float visibleDoorRight = doorArt.max.x - doorPixelX;
            float visibleDoorBottom = doorArt.min.y + doorPixelY;
            foreach (Bounds left in new[] { leftBase, leftFace })
                Assert.That(Mathf.Abs(left.max.x - visibleDoorLeft),
                    Is.LessThanOrEqualTo(0.03f),
                    "North wall art must meet the visible door's left frame.");
            foreach (Bounds right in new[] { rightBase, rightFace })
                Assert.That(Mathf.Abs(right.min.x - visibleDoorRight),
                    Is.LessThanOrEqualTo(0.03f),
                    "North wall art must meet the visible door's right frame.");
            Assert.That(Mathf.Abs(visibleDoorBottom - leftBase.min.y),
                Is.LessThanOrEqualTo(0.03f),
                "The visible door bottom must meet the north wall's brown trim.");
            Assert.That(leftBase.size.y / 12f,
                Is.EqualTo(doorPixelY).Within(0.01f),
                "The wall's 12-pixel base must use the door's source-pixel scale.");
            Assert.That(rightBase.size.y, Is.EqualTo(leftBase.size.y).Within(0.01f));
            Assert.That(doorBackdrop, Is.Not.Null,
                "The transparent door edges need wall-colored backing, not the floor.");
            Assert.That(doorBackdrop.sprite, Is.EqualTo(northWall.sprite));
            Assert.That(doorBackdrop.bounds.min.x,
                Is.LessThanOrEqualTo(doorArt.min.x));
            Assert.That(doorBackdrop.bounds.max.x,
                Is.GreaterThanOrEqualTo(doorArt.max.x));
            Assert.That(doorBackdrop.bounds.min.y,
                Is.LessThanOrEqualTo(visibleDoorBottom));
            Assert.That(doorBackdrop.bounds.max.y,
                Is.GreaterThanOrEqualTo(doorArt.max.y));
            Assert.That(doorBackdrop.sortingOrder,
                Is.GreaterThan(floorTile.sortingOrder));
            Assert.That(doorBackdrop.sortingOrder,
                Is.LessThan(doorRenderer.sortingOrder));
            Assert.That(westWall.color, Is.EqualTo(northWall.color));
            Assert.That(eastWall.color, Is.EqualTo(northWall.color));
            Assert.That(southWallFace.color, Is.EqualTo(northWall.color));
            Assert.That(upperWall.min.y, Is.LessThanOrEqualTo(10.4f));
            Assert.That(upperWall.max.y - doorArt.max.y, Is.GreaterThanOrEqualTo(0.45f),
                "Wall art must show above the entire door frame.");
            Assert.That(extension.min.y, Is.LessThanOrEqualTo(upperWall.max.y),
                "The extra north wall must join the door surround without a seam.");
            Assert.That(extension.max.y, Is.LessThanOrEqualTo(cameraBounds.max.y - 0.22f),
                "The north wall's outer frame must be visible in the Game view.");
            Assert.That(extension.max.y, Is.GreaterThanOrEqualTo(cameraBounds.max.y - 0.4f),
                "The outer frame should sit near the top of the room view.");
            Assert.That(extensionRenderer.sprite, Is.EqualTo(renderers.Single(item =>
                item.name == "WallRun_Wall_North_left").sprite),
                "The upper wall should continue the same wall face without a line.");
            Assert.That(exteriorRenderer.color.r, Is.EqualTo(242f / 255f).Within(0.005f));
            Assert.That(exteriorRenderer.color.g, Is.EqualTo(240f / 255f).Within(0.005f));
            Assert.That(exteriorRenderer.color.b, Is.EqualTo(214f / 255f).Within(0.005f));
            Assert.That(exterior.min.x, Is.LessThanOrEqualTo(cameraBounds.min.x - 0.5f));
            Assert.That(exterior.max.x, Is.GreaterThanOrEqualTo(cameraBounds.max.x + 0.5f));
            Assert.That(exterior.min.y, Is.LessThanOrEqualTo(cameraBounds.min.y - 0.5f));
            Assert.That(exterior.max.y, Is.GreaterThanOrEqualTo(cameraBounds.max.y + 0.5f));
            Assert.That(exterior.size.x, Is.LessThanOrEqualTo(36f),
                "The wall backing should not stretch far past the room sides.");
            Assert.That(exterior.size.y, Is.LessThanOrEqualTo(27f));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubNorthWallUsesTopCornerTiles()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            SpriteRenderer[] renderers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .ToArray();
            var walls = renderers.Where(item => item.name.StartsWith("WallRun_"))
                .ToDictionary(item => item.name, item => item);
            SpriteRenderer top = walls["WallRun_Wall_North_TopEdge"];
            SpriteRenderer northFace = walls["WallRun_Wall_North_Extension"];
            SpriteRenderer door = renderers.Single(item => item.name == "DoorArt");
            Bounds view = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub").VisibleWallBounds.bounds;
            Assert.That(top.sprite.name, Is.EqualTo("wall_1_north_rim"));
            Assert.That(top.drawMode, Is.EqualTo(SpriteDrawMode.Tiled));
            Assert.That(top.bounds.max.y, Is.LessThanOrEqualTo(view.max.y - 0.22f),
                "The finished wall's rounded top must appear inside the Game view.");
            Assert.That(top.bounds.max.y, Is.GreaterThanOrEqualTo(view.max.y - 0.4f));
            Assert.That(top.bounds.min.y, Is.LessThanOrEqualTo(northFace.bounds.max.y));
            Assert.That(Mathf.Abs(top.bounds.max.y - northFace.bounds.max.y),
                Is.LessThanOrEqualTo(0.04f));
            Assert.That(Mathf.Abs(top.bounds.min.x - northFace.bounds.min.x),
                Is.LessThanOrEqualTo(0.04f));
            Assert.That(Mathf.Abs(top.bounds.max.x - northFace.bounds.max.x),
                Is.LessThanOrEqualTo(0.04f));

            var junctions = new[]
            {
                ("NW", "wall_1_corner_nw", "WallRun_Wall_West", "wall_1_west_rim"),
                ("NE", "wall_1_corner_ne", "WallRun_Wall_East", "wall_1_east_rim"),
            };
            foreach (var (corner, spriteName, sideName, sideSpriteName) in junctions)
            {
                SpriteRenderer piece = walls["WallRun_Corner_" + corner];
                SpriteRenderer side = walls[sideName];
                Assert.That(piece.sprite.name, Is.EqualTo(spriteName));
                Assert.That(side.sprite.name, Is.EqualTo(sideSpriteName));
                Assert.That(side.transform.rotation, Is.EqualTo(Quaternion.identity));
                Assert.That(piece.drawMode, Is.EqualTo(SpriteDrawMode.Simple));
                Assert.That(piece.transform.localScale.x,
                    Is.EqualTo(side.transform.localScale.x).Within(0.001f));
                Assert.That(piece.transform.localScale.y,
                    Is.EqualTo(side.transform.localScale.y).Within(0.001f));
                Assert.That(piece.bounds.Intersects(top.bounds), Is.True);
                Assert.That(Mathf.Abs(piece.bounds.min.y - side.bounds.max.y),
                    Is.LessThanOrEqualTo(0.01f),
                    "The side molding should meet the upper corner without a gap.");
                Assert.That(walls[sideName].sortingOrder,
                    Is.GreaterThan(northFace.sortingOrder),
                    "The tall wall face must not hide the side trim below its corner.");
                float expectedMoldingWidth = piece.bounds.size.x *
                    side.sprite.rect.width / piece.sprite.rect.width;
                Assert.That(Mathf.Abs(walls[sideName].bounds.size.x - expectedMoldingWidth),
                    Is.LessThanOrEqualTo(0.08f),
                    "The six-pixel side molding must keep the corner's pixel scale.");
                Assert.That(Mathf.Abs(piece.bounds.max.y - northFace.bounds.max.y),
                    Is.LessThanOrEqualTo(0.04f));
                Assert.That(piece.sortingOrder, Is.LessThan(door.sortingOrder));
                Assert.That(piece.GetComponent<Collider2D>(), Is.Null);
            }
            Assert.That(Mathf.Abs(walls["WallRun_Corner_NW"].bounds.min.x -
                northFace.bounds.min.x), Is.LessThanOrEqualTo(0.04f));
            Assert.That(Mathf.Abs(walls["WallRun_Corner_NE"].bounds.max.x -
                northFace.bounds.max.x), Is.LessThanOrEqualTo(0.04f));
            Assert.That(top.bounds.min.x,
                Is.LessThanOrEqualTo(walls["WallRun_Corner_NW"].bounds.max.x));
            Assert.That(top.bounds.max.x,
                Is.GreaterThanOrEqualTo(walls["WallRun_Corner_NE"].bounds.min.x));
            Assert.That(top.sortingOrder, Is.LessThan(door.sortingOrder));
            Assert.That(top.GetComponent<Collider2D>(), Is.Null);
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubSideWallsFinishInMatchingLowerCorners()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            var roots = scene.GetRootGameObjects();
            var walls = roots.SelectMany(root =>
                    root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(item => item.name.StartsWith("WallRun_"))
                .ToDictionary(item => item.name, item => item);
            Assert.That(walls.ContainsKey("WallRun_Corner_SW"), Is.True,
                "The west side needs the atlas's southwest corner tile.");
            Assert.That(walls.ContainsKey("WallRun_Corner_SE"), Is.True,
                "The east side needs the atlas's southeast corner tile.");
            SpriteRenderer sw = walls["WallRun_Corner_SW"];
            SpriteRenderer se = walls["WallRun_Corner_SE"];
            SpriteRenderer west = walls["WallRun_Wall_West"];
            SpriteRenderer east = walls["WallRun_Wall_East"];
            SpriteRenderer south = walls["WallRun_Wall_South"];
            SpriteRenderer southFace = walls["WallRun_Wall_South_Face"];
            Bounds view = roots.SelectMany(root =>
                    root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .Single(item => item.ZoneId == "hub").VisibleWallBounds.bounds;

            Assert.That(sw.sprite.name, Is.EqualTo("wall_1_corner_sw"));
            Assert.That(se.sprite.name, Is.EqualTo("wall_1_corner_se"));
            Assert.That(south.sprite.name, Is.EqualTo("wall_1_north_rim"));
            Assert.That(south.flipY, Is.True,
                "The north rim flipped vertically is the atlas's matching south rim.");
            Assert.That(southFace.sprite.name, Is.EqualTo("wall_1_face_fill"),
                "A dark wall-base tile under the lower corners makes a second border.");
            Assert.That(southFace.sortingOrder, Is.LessThan(west.sortingOrder));
            Assert.That(southFace.sortingOrder, Is.LessThan(east.sortingOrder));
            Assert.That(southFace.bounds.min.y,
                Is.GreaterThanOrEqualTo(sw.bounds.min.y - 0.01f),
                "The south face must not protrude below the corner frame.");
            Assert.That(southFace.bounds.max.y,
                Is.LessThanOrEqualTo(sw.bounds.max.y + 0.01f),
                "The south face must not form a pale band above the corner frame.");
            Assert.That(Mathf.Abs(west.bounds.min.y - sw.bounds.max.y),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(east.bounds.min.y - se.bounds.max.y),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(west.bounds.min.x - sw.bounds.min.x),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(east.bounds.max.x - se.bounds.max.x),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(south.bounds.min.x - sw.bounds.max.x),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(south.bounds.max.x - se.bounds.min.x),
                Is.LessThanOrEqualTo(0.01f));
            Assert.That(Mathf.Abs(south.bounds.min.y - sw.bounds.min.y),
                Is.LessThanOrEqualTo(0.01f));
            float outerRimHeight = se.bounds.size.y *
                south.sprite.rect.height / se.sprite.rect.height;
            Assert.That(Mathf.Abs(south.bounds.max.y -
                (se.bounds.min.y + outerRimHeight)), Is.LessThanOrEqualTo(0.01f),
                "The six-pixel south rim must align with the outer six pixels of its corners.");
            Assert.That(sw.bounds.min.y,
                Is.GreaterThanOrEqualTo(view.min.y + 0.2f),
                "The finished lower corner must fit inside the clamped Game view.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubFloorKeepsItsAssignedPlainTile()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            SpriteRenderer[] renderers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .ToArray();
            SpriteRenderer floor = renderers.Single(item => item.name == "Floor_Tiled");
            SpriteRenderer northWall = renderers.Single(item =>
                item.name == "WallRun_Wall_North_left_Base");
            SpriteRenderer westWall = renderers.Single(item =>
                item.name == "WallRun_Wall_West");
            SpriteRenderer eastWall = renderers.Single(item =>
                item.name == "WallRun_Wall_East");
            SpriteRenderer southWall = renderers.Single(item =>
                item.name == "WallRun_Wall_South");
            Assert.That(floor.sprite.name, Is.EqualTo("floors_walls_18"),
                "Room 1's assigned floor is the plain tile; the sample's grid belongs elsewhere.");
            Assert.That(floor.color.a, Is.EqualTo(1f).Within(0.01f));
            Assert.That(floor.sortingOrder, Is.LessThan(northWall.sortingOrder),
                "The wall's brown base must separate the wall face from the floor.");
            Assert.That(floor.bounds.max.y, Is.GreaterThan(northWall.bounds.min.y),
                "The assigned floor should continue beneath the wall base without a gap.");
            Assert.That(floor.bounds.min.x,
                Is.LessThanOrEqualTo(westWall.bounds.max.x + 0.01f),
                "The plain floor must reach the west wall's inner edge.");
            Assert.That(floor.bounds.max.x,
                Is.GreaterThanOrEqualTo(eastWall.bounds.min.x - 0.01f),
                "The plain floor must reach the east wall's inner edge.");
            Assert.That(floor.bounds.min.y,
                Is.LessThanOrEqualTo(southWall.bounds.max.y + 0.01f),
                "The plain floor must reach the lower frame without a pale gap.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubBeamMeetsSixPixelSideMolding()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        try
        {
            var walls = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Where(item => item.name.StartsWith("WallRun_"))
                .ToDictionary(item => item.name, item => item);
            SpriteRenderer west = walls["WallRun_Wall_West"];
            SpriteRenderer east = walls["WallRun_Wall_East"];
            SpriteRenderer leftBeam = walls["WallRun_Wall_North_left_Base"];
            SpriteRenderer rightBeam = walls["WallRun_Wall_North_right_Base"];

            Assert.That(west.sprite.rect.width, Is.EqualTo(6f));
            Assert.That(east.sprite.rect.width, Is.EqualTo(6f));
            Assert.That(walls["WallRun_Wall_North_TopEdge"].sprite.rect.height,
                Is.EqualTo(6f));
            Assert.That(Mathf.Abs(leftBeam.bounds.min.x - west.bounds.max.x),
                Is.LessThanOrEqualTo(0.01f),
                "The brown beam must meet the west molding without a cream strip.");
            Assert.That(Mathf.Abs(rightBeam.bounds.max.x - east.bounds.min.x),
                Is.LessThanOrEqualTo(0.01f),
                "The brown beam must meet the east molding without a cream strip.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void IntroductionHubWallRimsMatchCornerPixels()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/IntroductionHub.unity", OpenSceneMode.Additive);
        Texture2D atlas = new Texture2D(2, 2);
        try
        {
            byte[] image = System.IO.File.ReadAllBytes(
                "Assets/EsterQuest/OwnAssets/RoomDesign/floors_walls.png");
            Assert.That(ImageConversion.LoadImage(atlas, image), Is.True);
            SpriteRenderer[] renderers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .ToArray();
            var walls = renderers.Where(item => item.name.StartsWith("WallRun_"))
                .ToDictionary(item => item.name, item => item);
            Sprite northwest = walls["WallRun_Corner_NW"].sprite;
            Sprite northeast = walls["WallRun_Corner_NE"].sprite;
            Sprite top = walls["WallRun_Wall_North_TopEdge"].sprite;
            Sprite west = walls["WallRun_Wall_West"].sprite;
            Sprite east = walls["WallRun_Wall_East"].sprite;
            Color32 Pixel(Sprite sprite, int x, int y) => atlas.GetPixel(
                (int)sprite.rect.x + x, (int)sprite.rect.y + y);

            Assert.That(top.rect.size, Is.EqualTo(new Vector2(1f, 6f)));
            Assert.That(west.rect.size, Is.EqualTo(new Vector2(6f, 1f)));
            Assert.That(east.rect.size, Is.EqualTo(new Vector2(6f, 1f)));
            for (int y = 0; y < 6; y++)
            {
                Assert.That(Pixel(top, 0, y), Is.EqualTo(Pixel(northwest, 13, y + 8)),
                    "The outer top rim must continue the northwest corner.");
                Assert.That(Pixel(top, 0, y), Is.EqualTo(Pixel(northeast, 0, y + 8)),
                    "The outer top rim must meet the northeast corner.");
            }
            for (int x = 0; x < 6; x++)
            {
                Assert.That(Pixel(west, x, 0), Is.EqualTo(Pixel(northwest, x, 0)),
                    "The west strip must contain only the corner's outer molding.");
                Assert.That(Pixel(east, x, 0), Is.EqualTo(Pixel(northeast, x + 8, 0)),
                    "The east strip must contain only the corner's outer molding.");
            }
        }
        finally
        {
            Object.DestroyImmediate(atlas);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    [Test]
    public void PersistentRoomCameraHasFixedTopDownAimAndShortDepth()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Bootstrap.unity", OpenSceneMode.Additive);
        try
        {
            var virtualCamera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<CinemachineCamera>(true))
                .Single(item => item.name == "PlayerCamera");
            Assert.That(virtualCamera.GetComponent<CinemachineRotationComposer>(), Is.Null);
            Assert.That(virtualCamera.transform.rotation, Is.EqualTo(Quaternion.identity));
            Assert.That(virtualCamera.Lens.FarClipPlane, Is.LessThanOrEqualTo(50f));

            var output = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Single(item => item.name == "Main Camera");
            Assert.That(output.orthographic, Is.True);
            Assert.That(output.farClipPlane, Is.LessThanOrEqualTo(50f));
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [Test]
    public void FunctionalGroupHallArrivalAndFirstPuzzleHaveSeparateCameraBounds()
    {
        Scene scene = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/FunctionalGroupHall.unity", OpenSceneMode.Additive);
        try
        {
            var zones = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
                .ToDictionary(zone => zone.ZoneId);
            Assert.That(zones.Keys, Is.EquivalentTo(new[] {
                "room2_0", "room2_1", "room2_2", "room2_3" }));
            Assert.That(zones["room2_0"].Contains(new Vector2(43f, 25f)), Is.True);
            Assert.That(zones["room2_1"].Contains(new Vector2(25f, 25f)), Is.True);
            Assert.That(zones["room2_1"].Contains(new Vector2(43f, 25f)), Is.False);
            Assert.That(zones["room2_1"].VisibleWallBounds.bounds.max.x,
                Is.LessThanOrEqualTo(34.5f));
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.max.y,
                Is.GreaterThan(52.3f),
                "The upper bay must include the entire north wall and door frame.");
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.min.y,
                Is.GreaterThanOrEqualTo(32f));
            Assert.That(zones["room2_2"].VisibleWallBounds.bounds.max.x,
                Is.LessThanOrEqualTo(32.5f));
            Assert.That(zones["room2_3"].VisibleWallBounds.bounds.min.x,
                Is.GreaterThanOrEqualTo(32.5f));
            Assert.That(zones["room2_3"].VisibleWallBounds.bounds.min.y,
                Is.GreaterThan(34f),
                "The upper bay must not show the lower bay's north wall face.");
            Assert.That(zones["room2_0"].VisibleWallBounds.bounds.max.x,
                Is.LessThan(55.4f), "The east view must stop at the frame, not blue outside it.");
            Assert.That(zones["room2_1"].VisibleWallBounds.bounds.min.x,
                Is.GreaterThan(14.6f), "The west view must stop at the frame, not blue outside it.");
        }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    [UnityTest]
    public IEnumerator FunctionalGroupHallCameraFacesTheFloorAndFramesItsFirstChamber()
    {
        yield return new EnterPlayMode();
        if (Object.FindAnyObjectByType<BootstrapLoader>() == null)
            SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
        yield return WaitForScene("IntroductionHub");
        Scene hubScene = SceneManager.GetActiveScene();
        Transform hubSpawn = hubScene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.CompareTag("PlayerSpawn"));
        Assert.That(hubSpawn.position, Is.EqualTo(new Vector3(30f, 0f, 0f)));
        var player = Object.FindAnyObjectByType<PlayerController>();
        Assert.That(player.transform.position,
            Is.EqualTo(new Vector3(38f, -4f, 0f)),
            "Bootstrap must keep the authored entrance position.");
        yield return WaitFor(() => InkDialogueController.Instance != null &&
            InkDialogueController.Instance.HasPlayedAutomaticDialogue("mentor_intro_once"));
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => Object.FindAnyObjectByType<RoomCameraZoneBinder>()?.CurrentZone?.ZoneId == "hub");
        yield return null;
        yield return null;
        Bounds hubWalls = hubScene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Single(item => item.name == "WallRun_Corner_NW").bounds;
        foreach (SpriteRenderer corner in hubScene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Where(item => item.name.StartsWith("WallRun_Corner_")))
            hubWalls.Encapsulate(corner.bounds);
        AssertViewportWithinBounds(Camera.main, hubWalls, 0.05f, "IntroductionHub arrival");
        yield return CheckChamber(player,
            Object.FindAnyObjectByType<RoomCameraZoneBinder>(), Camera.main,
            new Vector2(44f, 5f), "hub");

        SceneFlowManager.Instance.TransitionToRoom("FunctionalGroupHall");
        yield return WaitForScene("FunctionalGroupHall");
        InkDialogueController.Instance?.EndDialogue();
        yield return WaitFor(() => Object.FindAnyObjectByType<RoomCameraZoneBinder>()?.CurrentZone?.ZoneId == "room2_0");
        yield return null;
        yield return null;

        Camera output = Camera.main;
        var binder = Object.FindAnyObjectByType<RoomCameraZoneBinder>();
        var virtualCamera = binder.GetComponent<CinemachineCamera>();
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo("room2_0"));
        string state = $"output position={output.transform.position}, rotation={output.transform.eulerAngles}, " +
            $"size={output.orthographicSize}, vcam position={virtualCamera.State.GetCorrectedPosition()}, " +
            $"vcam rotation={virtualCamera.State.GetCorrectedOrientation().eulerAngles}, " +
            $"zone={binder.CurrentZone.VisibleWallBounds.bounds}";
        Assert.That(Vector3.Dot(output.transform.forward, Vector3.forward), Is.GreaterThan(0.999f), state);
        Assert.That(output.orthographic, Is.True, state);
        Assert.That(output.orthographicSize, Is.LessThanOrEqualTo(6.51f), state);
        Assert.That(output.farClipPlane, Is.LessThanOrEqualTo(50.01f),
            "The 2D camera gizmo should end near the room instead of extending across the Scene view.");

        Bounds roomWalls = SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Single(item => item.name == "WallRun_Corner_NW").bounds;
        foreach (SpriteRenderer corner in SceneManager.GetActiveScene().GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
            .Where(item => item.name.StartsWith("WallRun_Corner_")))
            roomWalls.Encapsulate(corner.bounds);
        AssertViewportWithinBounds(output, roomWalls, 0.05f, state);

        yield return CheckChamber(player, binder, output, new Vector2(25f, 25f), "room2_1");
        Assert.That(binder.CurrentZone.VisibleWallBounds.bounds.max.x,
            Is.LessThanOrEqualTo(34.5f), "The 2-1 camera must not include arrival area 2-0.");
        yield return CheckChamber(player, binder, output, new Vector2(24f, 40f), "room2_2");
        yield return CheckChamber(player, binder, output, new Vector2(45f, 40f), "room2_3");

        SceneFlowManager.Instance.TransitionToRoom("EsterificationChambers");
        yield return WaitForScene("EsterificationChambers");
        InkDialogueController.Instance?.EndDialogue();
        yield return CheckChamber(player, binder, output, new Vector2(3f, 0f), "room3_1");
        yield return CheckChamber(player, binder, output, new Vector2(75f, 0f), "room3_2");
        yield return CheckChamber(player, binder, output, new Vector2(121f, 0f), "room3_3");

        SceneFlowManager.Instance.TransitionToRoom("ReactionSetupWing");
        yield return WaitForScene("ReactionSetupWing");
        InkDialogueController.Instance?.EndDialogue();
        yield return CheckChamber(player, binder, output, new Vector2(0f, 0f), "room4_1");
        yield return CheckChamber(player, binder, output, new Vector2(30f, 0f), "room4_2");
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckChamber(PlayerController player, RoomCameraZoneBinder binder,
        Camera output, Vector2 position, string expectedZone)
    {
        player.GetComponent<Rigidbody2D>().position = position;
        player.transform.position = position;
        Physics2D.SyncTransforms();
        binder.EvaluatePlayerPosition();
        yield return null;
        yield return null;
        Assert.That(binder.CurrentZone?.ZoneId, Is.EqualTo(expectedZone));
        Bounds walls = binder.CurrentZone.VisibleWallBounds.bounds;
        Assert.That(Vector3.Dot(output.transform.forward, Vector3.forward), Is.GreaterThan(0.999f));
        Assert.That(output.orthographicSize * 2f * output.aspect,
            Is.LessThanOrEqualTo(walls.size.x + 0.01f));
        Assert.That(output.orthographicSize * 2f,
            Is.LessThanOrEqualTo(walls.size.y + 0.01f));
        AssertViewportWithinBounds(output, walls, 0.2f, expectedZone);
    }

    private static void AssertViewportWithinBounds(Camera output, Bounds bounds, float tolerance,
        string state)
    {
        foreach (Vector2 corner in new[] {
            new Vector2(0f, 0f), new Vector2(0f, 1f),
            new Vector2(1f, 0f), new Vector2(1f, 1f) })
        {
            var ray = output.ViewportPointToRay(corner);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            Assert.That(plane.Raycast(ray, out float distance), Is.True, state);
            Vector3 point = ray.GetPoint(distance);
            Assert.That(point.x, Is.InRange(bounds.min.x - tolerance, bounds.max.x + tolerance), state);
            Assert.That(point.y, Is.InRange(bounds.min.y - tolerance, bounds.max.y + tolerance), state);
        }
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    private static IEnumerator WaitForScene(string name)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(name));
    }

    private static IEnumerator WaitFor(System.Func<bool> predicate)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.That(predicate(), Is.True, "Timed out waiting for the camera or introduction dialogue.");
    }
}
