#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class RoomSurfaceArtApply
{
    private const string AtlasPath = "Assets/EsterQuest/OwnAssets/RoomDesign/floors_walls.png";
    private const string DoorAtlasPath = "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets.png";
    private const string ClosedDoorAtlasPath = "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets (3).png";
    private const string FloorVariantsDirectory = "Assets/EsterQuest/OwnAssets/RoomDesign/FloorVariants/";
    private const string NorthWallLampPath = "Assets/EsterQuest/OwnAssets/RoomDesign/northWallLampTransparent.png";
    private const string SceneDirectory = "Assets/EsterQuest/Scenes/Rooms/";
    private const float CornerScale = 4.6875f;
    private const float CornerHalf = 0.328125f;
    private const float RimWidth = 0.28125f;
    private const float FaceScale = 3.125f;

    private sealed class Room
    {
        internal readonly string SceneName;
        internal readonly int WallNumber;
        internal readonly string North;
        internal readonly string South;
        internal readonly string[] West;
        internal readonly string[] East;

        internal Room(string sceneName, int wallNumber, string north, string south,
            string[] west, string[] east)
        {
            SceneName = sceneName;
            WallNumber = wallNumber;
            North = north;
            South = south;
            West = west;
            East = east;
        }
    }

    private static readonly Room[] Rooms =
    {
        new Room("FunctionalGroupHall", 2, "WallRun_Wall_North", "WallRun_Wall_South",
            new[] { "WallRun_Wall_West" },
            new[] { "WallRun_Wall_East_Upper", "WallRun_Wall_East_Lower" }),
        new Room("EsterificationChambers", 3, "WallRun_North", "WallRun_South",
            new[] { "WallRun_West_North", "WallRun_West_South" },
            new[] { "WallRun_East_North", "WallRun_East_South" }),
        new Room("ReactionSetupWing", 4, "WallRun_North", "WallRun_South",
            new[] { "WallRun_West_North", "WallRun_West_South" },
            new[] { "WallRun_East_North", "WallRun_East_South" }),
        new Room("PurificationLab", 5, "WallRun_North", "WallRun_South",
            new[] { "WallRun_West" },
            new[] { "WallRun_EastUpper", "WallRun_EastLower" }),
        new Room("AspirinApplicationChamber", 6, "WallRun_North", "WallRun_South",
            new[] { "WallRun_West" }, new[] { "WallRun_East" })
    };

    private static readonly Dictionary<string, string[]> Dividers = new Dictionary<string, string[]>
    {
        { "FunctionalGroupHall", new[] { "Wall_Middle", "Wall_Middle2", "Wall_Middle3", "Wall_Middle4", "Wall_Middle5", "Wall_Middle6", "Wall_Middle7" } },
        { "EsterificationChambers", new[] { "Divider_48_North", "Divider_48_South", "Divider_90_North", "Divider_90_South" } },
        { "ReactionSetupWing", new[] { "Divider_North", "Divider_South" } },
        { "PurificationLab", new[] { "DividerUpper", "DividerLower" } },
        { "AspirinApplicationChamber", new[] { "Room6GuideWall" } }
    };

    [MenuItem("Tools/EsterQuest/Apply Rooms 2–6 Wall Frames")]
    public static void ApplyAll()
    {
        Dictionary<string, Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(AtlasPath)
            .OfType<Sprite>().ToDictionary(sprite => sprite.name, sprite => sprite);
        foreach (Room room in Rooms)
        {
            Sprite floorSprite = ImportFloorVariant(room.WallNumber);
            string path = SceneDirectory + room.SceneName + ".unity";
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ApplyRoom(scene, room, sprites, floorSprite);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save " + path);
            Debug.Log("Applied wall " + room.WallNumber + " frame to " + path);
        }
        AssetDatabase.SaveAssets();
    }

    private static void ApplyRoom(Scene scene, Room room, Dictionary<string, Sprite> sprites,
        Sprite floorSprite)
    {
        Transform surface = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .Single(item => item.name == "RoomSurfaceArt");
        SpriteRenderer[] renderers = surface.GetComponentsInChildren<SpriteRenderer>(true);
        bool hasFrame = renderers.Any(item => item.name == "WallRun_OuterNorthRim");
        SpriteRenderer[] legacyCorners = renderers.Where(item =>
            item.name.StartsWith("RoomCorner_", StringComparison.Ordinal)).ToArray();
        foreach (SpriteRenderer corner in legacyCorners)
            UnityEngine.Object.DestroyImmediate(corner.gameObject);
        if (!hasFrame)
            CreateOuterFrame(scene, room, surface, sprites, renderers);
        RefreshExistingOuterFrame(surface, room.WallNumber, sprites);
        AlignOuterSouthRim(surface);

        SpriteRenderer floor = surface.GetComponentsInChildren<SpriteRenderer>(true).Single(item =>
            item.name == "Floor_Tiled" || item.name == "FloorPattern");
        floor.sprite = floorSprite;
        HidePhysicalWallPlaceholders(scene, room);
        if (room.SceneName == "FunctionalGroupHall")
            PrepareRoom2SharedWallColliders(scene);
        ApplyDividers(scene, room, surface, sprites);
        if (room.SceneName == "FunctionalGroupHall")
            ApplyRoom2SharedWall(scene, surface, sprites);
        TintWallArt(room, surface);
        if (room.WallNumber is 3 or 4)
            FitNorthWallFixtures(scene);
        Room6StationRoomsSetup.HideFormerSurfaces(scene);
        ApplyDoors(scene);
        EditorSceneManager.MarkSceneDirty(scene);
    }

    internal static void FitNorthWallFixtures(Scene scene)
    {
        Sprite lampArt = AssetDatabase.LoadAssetAtPath<Sprite>(NorthWallLampPath);
        var roots = scene.GetRootGameObjects();
        Bounds[] frames = roots.SelectMany(root => root.GetComponentsInChildren<RoomCameraZone2D>(true))
            .Where(zone => zone.VisibleWallBounds != null)
            .Select(zone => zone.VisibleWallBounds.bounds).ToArray();
        foreach (SpriteRenderer fixture in roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true)))
        {
            bool northLamp = fixture.name.StartsWith("WallLamp_North_", StringComparison.Ordinal);
            bool frontHint = fixture.name == "BoardBox" &&
                fixture.transform.parent.name is "WallHintBoard" or "ScentHintBoard";
            if ((!northLamp && !frontHint) || !fixture.enabled) continue;
            if (northLamp)
            {
                // The lamp crosses the wall gradient in the shallow rooms.
                fixture.sprite = lampArt;
                fixture.sortingOrder = -12;
            }

            Bounds art = fixture.bounds;
            foreach (Bounds frame in frames)
            {
                if (art.center.x < frame.min.x || art.center.x > frame.max.x) continue;
                float shift = Mathf.Max(0f, art.max.y - frame.max.y + 0.08f);
                fixture.transform.position -= Vector3.up * shift;
                break;
            }
        }
    }

    private static void TintWallArt(Room room, Transform surface)
    {
        // The numbered atlas wall is a joined image. Tint its face, base,
        // corners, and trim together so pale corner pixels meet the face
        // without leaving white patches.
        Color32 faceColor;
        switch (room.WallNumber)
        {
            case 2: faceColor = new Color32(221, 232, 236, 255); break;
            case 3: faceColor = new Color32(213, 218, 230, 255); break;
            case 4: faceColor = new Color32(231, 218, 217, 255); break;
            case 5: faceColor = new Color32(228, 228, 238, 255); break;
            case 6: faceColor = new Color32(223, 230, 212, 255); break;
            default: throw new InvalidOperationException("Unknown numbered wall: " + room.WallNumber);
        }
        foreach (SpriteRenderer piece in surface.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (piece.name.StartsWith("WallRun_", StringComparison.Ordinal) ||
                piece.name.StartsWith("WallLamp_", StringComparison.Ordinal))
                piece.color = faceColor;
        }
    }

    private static void AlignOuterSouthRim(Transform surface)
    {
        SpriteRenderer southwest = surface.Find("WallRun_Corner_SW").GetComponent<SpriteRenderer>();
        SpriteRenderer southeast = surface.Find("WallRun_Corner_SE").GetComponent<SpriteRenderer>();
        SpriteRenderer rim = surface.Find("WallRun_OuterSouthRim").GetComponent<SpriteRenderer>();
        float innerWidth = southeast.bounds.min.x - southwest.bounds.max.x;
        if (innerWidth <= 0f)
            throw new InvalidOperationException("The lower wall corners overlap.");
        rim.transform.position = new Vector3(
            (southwest.bounds.max.x + southeast.bounds.min.x) * 0.5f,
            rim.transform.position.y, rim.transform.position.z);
        rim.size = new Vector2(innerWidth / Mathf.Abs(rim.transform.lossyScale.x), rim.size.y);
    }

    internal static void RefreshExistingOuterFrame(Transform surface,
        int wallNumber, Dictionary<string, Sprite> sprites)
    {
        SpriteRenderer floor = surface.GetComponentsInChildren<SpriteRenderer>(true)
            .Single(item => item.name == "Floor_Tiled" || item.name == "FloorPattern");
        float left = floor.bounds.min.x - 0.1875f;
        float right = floor.bounds.max.x + 0.1875f;
        float northBaseY = floor.bounds.max.y - 0.57647f;
        float topRimY = northBaseY + 2.90460f;
        float southRimY = floor.bounds.min.y - 0.046875f;
        float width = right - left;
        float centerX = (left + right) * 0.5f;
        int n = wallNumber;

        SpriteRenderer Part(string name) => surface.Find(name).GetComponent<SpriteRenderer>();
        SetTiled(Part("WallRun_OuterNorthFace"), sprites[$"wall_{n}_face_fill"],
            new Vector2(centerX, (northBaseY + topRimY) * 0.5f),
            new Vector2(width, topRimY - northBaseY + 0.15f),
            new Vector2(FaceScale, FaceScale), -17);
        SetTiled(Part("WallRun_OuterNorthBase"), sprites[$"wall_{n}_wall_base"],
            new Vector2(centerX, northBaseY),
            new Vector2(width - 2f * RimWidth, 0.84706f),
            new Vector2(FaceScale, 7.0588235f), -16);
        SetTiled(Part("WallRun_OuterNorthRim"), sprites[$"wall_{n}_north_rim"],
            new Vector2(centerX, topRimY), new Vector2(width, RimWidth),
            new Vector2(CornerScale, CornerScale), -15);
        SetTiled(Part("WallRun_OuterSouthFace"), sprites[$"wall_{n}_face_fill"],
            new Vector2(centerX, southRimY - 0.046875f),
            new Vector2(width, 0.1875f), new Vector2(FaceScale, FaceScale), -18);
        SpriteRenderer south = Part("WallRun_OuterSouthRim");
        SetTiled(south, sprites[$"wall_{n}_north_rim"],
            new Vector2(centerX, southRimY),
            new Vector2(width - 4f * CornerHalf, RimWidth),
            new Vector2(CornerScale, CornerScale), -16);
        south.flipY = true;

        SetCorner(Part("WallRun_Corner_NW"), sprites[$"wall_{n}_corner_nw"],
            new Vector2(left + CornerHalf, topRimY - 0.1875f));
        SetCorner(Part("WallRun_Corner_NE"), sprites[$"wall_{n}_corner_ne"],
            new Vector2(right - CornerHalf, topRimY - 0.1875f));
        SetCorner(Part("WallRun_Corner_SW"), sprites[$"wall_{n}_corner_sw"],
            new Vector2(left + CornerHalf, southRimY + 0.1875f));
        SetCorner(Part("WallRun_Corner_SE"), sprites[$"wall_{n}_corner_se"],
            new Vector2(right - CornerHalf, southRimY + 0.1875f));

        RefreshSide("WallRun_OuterWestRim", left + RimWidth * 0.5f,
            topRimY, southRimY, sprites[$"wall_{n}_west_rim"]);
        RefreshSide("WallRun_OuterEastRim", right - RimWidth * 0.5f,
            topRimY, southRimY, sprites[$"wall_{n}_east_rim"]);
        foreach (SpriteRenderer lamp in surface.GetComponentsInChildren<SpriteRenderer>(true)
            .Where(item => item.name.StartsWith("WallLamp_", StringComparison.Ordinal)))
        {
            if (lamp.name.Contains("South"))
            {
                lamp.enabled = false;
                continue;
            }
            if (!lamp.name.Contains("North")) continue;
            Vector3 position = lamp.transform.position;
            position.y = northBaseY + 0.88f;
            lamp.transform.position = position;
            lamp.transform.localScale = new Vector3(8.5f, 8.5f, 1f);
            lamp.sortingOrder = -16;
        }

        void RefreshSide(string prefix, float x, float top, float bottom,
            Sprite sprite)
        {
            SpriteRenderer[] segments = surface.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(item => item.name == prefix ||
                    item.name.StartsWith(prefix + "Lower", StringComparison.Ordinal))
                .OrderByDescending(item => item.bounds.center.y).ToArray();
            for (int index = 0; index < segments.Length; index++)
            {
                float segmentTop = index == 0 ? top - 0.515625f
                    : segments[index].bounds.max.y;
                float segmentBottom = index == segments.Length - 1
                    ? bottom + 0.515625f : segments[index].bounds.min.y;
                SetTiled(segments[index], sprite,
                    new Vector2(x, (segmentTop + segmentBottom) * 0.5f),
                    new Vector2(RimWidth, segmentTop - segmentBottom),
                    new Vector2(CornerScale, CornerScale), -16);
            }
        }
    }

    private static void SetCorner(SpriteRenderer renderer, Sprite sprite,
        Vector2 position)
    {
        renderer.transform.position = position;
        renderer.transform.localScale = new Vector3(CornerScale, CornerScale, 1f);
        renderer.sprite = sprite;
        renderer.sortingOrder = -14;
        renderer.enabled = true;
    }

    private static void HidePhysicalWallPlaceholders(Scene scene, Room room)
    {
        HashSet<string> dividerNames = new HashSet<string>(Dividers[room.SceneName]);
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (Transform wall in all.Where(item => item.GetComponent<BoxCollider2D>() != null &&
                     (item.name.StartsWith("Wall_", StringComparison.Ordinal) ||
                      dividerNames.Contains(item.name))))
        {
            // These sprites are old flat squares attached to collision walls.
            // The numbered atlas frame is separate; collision stays enabled.
            SpriteRenderer direct = wall.GetComponent<SpriteRenderer>();
            if (direct != null) direct.enabled = false;
            Transform visual = wall.Find("Visual");
            if (visual == null) continue;
            foreach (SpriteRenderer placeholder in visual.GetComponentsInChildren<SpriteRenderer>(true))
                placeholder.enabled = false;
        }
    }

    internal static Sprite ImportFloorVariant(int roomNumber)
    {
        string path = FloorVariantsDirectory + $"floor_{roomNumber}_thin.png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
            throw new InvalidOperationException("Missing thin floor texture: " + path);
        if (importer.textureType != TextureImporterType.Sprite ||
            importer.spriteImportMode != SpriteImportMode.Single ||
            importer.spritePixelsPerUnit != 200f ||
            importer.filterMode != FilterMode.Point ||
            importer.mipmapEnabled ||
            importer.textureCompression != TextureImporterCompression.Uncompressed ||
            importer.wrapMode != TextureWrapMode.Repeat)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 200f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
            throw new InvalidOperationException("Could not import thin floor sprite: " + path);
        return sprite;
    }

    private static void CreateOuterFrame(Scene scene, Room room, Transform surface,
        Dictionary<string, Sprite> sprites, SpriteRenderer[] renderers)
    {

        SpriteRenderer Find(string name) => renderers.Single(item => item.name == name);
        SpriteRenderer floor = renderers.Single(item =>
            item.name == "Floor_Tiled" || item.name == "FloorPattern");
        SpriteRenderer north = Find(room.North);
        SpriteRenderer south = Find(room.South);
        SpriteRenderer[] west = room.West.Select(Find).OrderByDescending(item => item.bounds.center.y).ToArray();
        SpriteRenderer[] east = room.East.Select(Find).OrderByDescending(item => item.bounds.center.y).ToArray();
        SpriteRenderer[] lamps = renderers.Where(item =>
            item.name.StartsWith("WallLamp_", StringComparison.Ordinal)).ToArray();
        Bounds[] westBounds = west.Select(item => item.bounds).ToArray();
        Bounds[] eastBounds = east.Select(item => item.bounds).ToArray();

        // The room's collider and floor remain fixed. Like Room 1, the art overlaps
        // the floor edge slightly so the backdrop cannot peek through the border.
        float left = floor.bounds.min.x - 0.1875f;
        float right = floor.bounds.max.x + 0.1875f;
        float northBaseY = floor.bounds.max.y - 0.57647f;
        float topRimY = northBaseY + 2.90460f;
        float southRimY = floor.bounds.min.y - 0.046875f;
        float width = right - left;
        float centerX = (left + right) * 0.5f;
        int n = room.WallNumber;

        foreach (SpriteRenderer item in new[] { north, south }.Concat(west).Concat(east))
            UnityEngine.Object.DestroyImmediate(item.gameObject);

        CreateTiled(surface, "WallRun_OuterNorthFace", sprites[$"wall_{n}_face_fill"],
            new Vector2(centerX, (northBaseY + topRimY) * 0.5f),
            new Vector2(width, topRimY - northBaseY + 0.15f),
            new Vector2(FaceScale, FaceScale), -17);
        CreateTiled(surface, "WallRun_OuterNorthBase", sprites[$"wall_{n}_wall_base"],
            new Vector2(centerX, northBaseY), new Vector2(width - 2f * RimWidth, 0.84706f),
            new Vector2(FaceScale, 7.0588235f), -16);
        CreateTiled(surface, "WallRun_OuterNorthRim", sprites[$"wall_{n}_north_rim"],
            new Vector2(centerX, topRimY), new Vector2(width, RimWidth),
            new Vector2(CornerScale, CornerScale), -15);
        CreateTiled(surface, "WallRun_OuterSouthFace", sprites[$"wall_{n}_face_fill"],
            new Vector2(centerX, southRimY - 0.046875f), new Vector2(width, 0.1875f),
            new Vector2(FaceScale, FaceScale), -18);
        SpriteRenderer southRim = CreateTiled(surface, "WallRun_OuterSouthRim",
            sprites[$"wall_{n}_north_rim"], new Vector2(centerX, southRimY),
            new Vector2(width - 4f * CornerHalf, RimWidth),
            new Vector2(CornerScale, CornerScale), -16);
        southRim.flipY = true;

        CreateCorner(surface, "WallRun_Corner_NW", sprites[$"wall_{n}_corner_nw"],
            new Vector2(left + CornerHalf, topRimY - 0.1875f));
        CreateCorner(surface, "WallRun_Corner_NE", sprites[$"wall_{n}_corner_ne"],
            new Vector2(right - CornerHalf, topRimY - 0.1875f));
        CreateCorner(surface, "WallRun_Corner_SW", sprites[$"wall_{n}_corner_sw"],
            new Vector2(left + CornerHalf, southRimY + 0.1875f));
        CreateCorner(surface, "WallRun_Corner_SE", sprites[$"wall_{n}_corner_se"],
            new Vector2(right - CornerHalf, southRimY + 0.1875f));

        AddSides(surface, sprites[$"wall_{n}_west_rim"], "WallRun_OuterWestRim",
            left + RimWidth * 0.5f, westBounds, topRimY, southRimY);
        AddSides(surface, sprites[$"wall_{n}_east_rim"], "WallRun_OuterEastRim",
            right - RimWidth * 0.5f, eastBounds, topRimY, southRimY);

        foreach (SpriteRenderer lamp in lamps)
        {
            if (lamp.name.Contains("South"))
            {
                lamp.enabled = false;
                continue;
            }
            if (!lamp.name.Contains("North")) continue;
            Vector3 position = lamp.transform.position;
            position.y = northBaseY + 0.88f;
            lamp.transform.position = position;
            lamp.transform.localScale = new Vector3(8.5f, 8.5f, 1f);
            lamp.sortingOrder = -16;
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static void ApplyDividers(Scene scene, Room room, Transform surface,
        Dictionary<string, Sprite> sprites)
    {
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        float northBaseBottom = surface.Find("WallRun_OuterNorthBase")
            .GetComponent<SpriteRenderer>().bounds.min.y;
        int number = room.WallNumber;
        foreach (string dividerName in Dividers[room.SceneName])
        {
            Transform divider = all.Single(item => item != null && item.name == dividerName &&
                item.GetComponent<Collider2D>() != null);
            Bounds bounds = divider.GetComponent<Collider2D>().bounds;
            string prefix = "WallRun_Inner_" + dividerName + "_";
            string legacyName = LegacyDividerName(room.SceneName, dividerName);
            Transform legacy = surface.Find(legacyName);
            if (legacy != null)
                UnityEngine.Object.DestroyImmediate(legacy.gameObject);
            bool horizontal = bounds.size.x > bounds.size.y;
            if (!horizontal && bounds.min.y < northBaseBottom && bounds.max.y > northBaseBottom)
            {
                // End the vertical artwork at the horizontal base beam.
                Vector3 top = bounds.max;
                top.y = northBaseBottom;
                bounds.SetMinMax(bounds.min, top);
            }

            Put(prefix + "Face", sprites[$"wall_{number}_face_fill"],
                bounds.center, bounds.size, new Vector2(FaceScale, FaceScale), -17);
            if (horizontal)
            {
                float northY = bounds.max.y - RimWidth * 0.5f;
                float southY = bounds.min.y + RimWidth * 0.5f;
                Put(prefix + "NorthRim", sprites[$"wall_{number}_north_rim"],
                    new Vector2(bounds.center.x, northY),
                    new Vector2(bounds.size.x, RimWidth),
                    new Vector2(CornerScale, CornerScale), -16);
                SpriteRenderer south = Put(prefix + "SouthRim",
                    sprites[$"wall_{number}_north_rim"],
                    new Vector2(bounds.center.x, southY),
                    new Vector2(bounds.size.x, RimWidth),
                    new Vector2(CornerScale, CornerScale), -16);
                south.flipY = true;
            }
            else
            {
                Put(prefix + "WestRim", sprites[$"wall_{number}_west_rim"],
                    new Vector2(bounds.min.x + RimWidth * 0.5f, bounds.center.y),
                    new Vector2(RimWidth, bounds.size.y),
                    new Vector2(CornerScale, CornerScale), -16);
                Put(prefix + "EastRim", sprites[$"wall_{number}_east_rim"],
                    new Vector2(bounds.max.x - RimWidth * 0.5f, bounds.center.y),
                    new Vector2(RimWidth, bounds.size.y),
                    new Vector2(CornerScale, CornerScale), -16);
            }

            SpriteRenderer Put(string name, Sprite sprite, Vector2 position,
                Vector2 size, Vector2 scale, int order)
            {
                Transform existing = surface.Find(name);
                if (existing == null)
                    return CreateTiled(surface, name, sprite, position, size, scale, order);
                SpriteRenderer renderer = existing.GetComponent<SpriteRenderer>();
                SetTiled(renderer, sprite, position, size, scale, order);
                return renderer;
            }
        }
    }

    private static readonly string[] Room2SharedWallSegments =
        { "Wall_Middle6", "Wall_Middle4", "Wall_Middle2" };

    private static void PrepareRoom2SharedWallColliders(Scene scene)
    {
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (string name in Room2SharedWallSegments)
        {
            Transform divider = all.Single(item => item.name == name &&
                item.GetComponent<BoxCollider2D>() != null);
            // The lower bay sees this as its north wall. Keep the old lower
            // edge and doorway, and include the visible face in the collider.
            Vector3 position = divider.localPosition;
            position.y = 33f;
            divider.localPosition = position;
            Vector3 scale = divider.localScale;
            scale.y = 3f;
            divider.localScale = scale;
        }
    }

    private static void ApplyRoom2SharedWall(Scene scene, Transform surface,
        Dictionary<string, Sprite> sprites)
    {
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        foreach (string name in Room2SharedWallSegments)
        {
            Bounds wall = all.Single(item => item.name == name &&
                item.GetComponent<Collider2D>() != null).GetComponent<Collider2D>().bounds;
            string prefix = "WallRun_Inner_" + name + "_";
            // The two segments meet at x=-35. A little art overlap hides the
            // transparent edge pixel of the tiled sprite without narrowing
            // the separate doorway at x=-44.
            float seamOverlap = name == "Wall_Middle4" ? 0.12f : 0f;
            float artCenterX = wall.center.x + seamOverlap * 0.5f;
            float artWidth = wall.size.x + seamOverlap;
            SetTiled(surface.Find(prefix + "Face").GetComponent<SpriteRenderer>(),
                sprites["wall_2_face_fill"], new Vector2(artCenterX, wall.center.y),
                new Vector2(artWidth, wall.size.y + 0.15f),
                new Vector2(FaceScale, FaceScale), -17);
            SetTiled(surface.Find(prefix + "NorthRim").GetComponent<SpriteRenderer>(),
                sprites["wall_2_north_rim"],
                new Vector2(artCenterX, wall.max.y - RimWidth * 0.5f),
                new Vector2(artWidth, RimWidth),
                new Vector2(CornerScale, CornerScale), -15);

            // The base is the visible seam between the upper wall face and
            // 2-3's floor. The old second rim would make a doubled stripe.
            surface.Find(prefix + "SouthRim").GetComponent<SpriteRenderer>().enabled = false;
            SpriteRenderer wallBase = surface.Find(prefix + "Base")?.GetComponent<SpriteRenderer>();
            if (wallBase == null)
                wallBase = CreateTiled(surface, prefix + "Base", sprites["wall_2_wall_base"],
                    new Vector2(artCenterX, wall.min.y + 0.08f),
                    new Vector2(artWidth, 0.84706f),
                    new Vector2(FaceScale, 7.0588235f), -16);
            else
                SetTiled(wallBase, sprites["wall_2_wall_base"],
                    new Vector2(artCenterX, wall.min.y + 0.08f),
                    new Vector2(artWidth, 0.84706f),
                    new Vector2(FaceScale, 7.0588235f), -16);
        }

        // The upper divider meets the top edge of this shared wall. Its
        // physical collider can overlap the wall, but its art should stop.
        Bounds upper = all.Single(item => item.name == "Wall_Middle7" &&
            item.GetComponent<Collider2D>() != null).GetComponent<Collider2D>().bounds;
        Bounds shared = all.Single(item => item.name == "Wall_Middle4" &&
            item.GetComponent<Collider2D>() != null).GetComponent<Collider2D>().bounds;
        float visibleBottom = shared.max.y;
        float visibleHeight = upper.max.y - visibleBottom;
        string upperPrefix = "WallRun_Inner_Wall_Middle7_";
        SetTiled(surface.Find(upperPrefix + "Face").GetComponent<SpriteRenderer>(),
            sprites["wall_2_face_fill"],
            new Vector2(upper.center.x, (upper.max.y + visibleBottom) * 0.5f),
            new Vector2(upper.size.x, visibleHeight),
            new Vector2(FaceScale, FaceScale), -17);
        foreach (string side in new[] { "WestRim", "EastRim" })
        {
            float x = side == "WestRim"
                ? upper.min.x + RimWidth * 0.5f
                : upper.max.x - RimWidth * 0.5f;
            SetTiled(surface.Find(upperPrefix + side).GetComponent<SpriteRenderer>(),
                sprites[side == "WestRim" ? "wall_2_west_rim" : "wall_2_east_rim"],
                new Vector2(x, (upper.max.y + visibleBottom) * 0.5f),
                new Vector2(RimWidth, visibleHeight),
                new Vector2(CornerScale, CornerScale), -16);
        }
    }

    private static void SetTiled(SpriteRenderer renderer, Sprite sprite,
        Vector2 position, Vector2 worldSize, Vector2 scale, int sortingOrder)
    {
        renderer.transform.position = position;
        renderer.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.tileMode = SpriteTileMode.Continuous;
        renderer.size = new Vector2(worldSize.x / scale.x, worldSize.y / scale.y);
        renderer.sortingOrder = sortingOrder;
        renderer.enabled = true;
    }

    private static string LegacyDividerName(string sceneName, string dividerName)
    {
        if (sceneName == "AspirinApplicationChamber") return "WallRun_Guide";
        if (sceneName == "EsterificationChambers")
            return "WallRun_" + dividerName.Replace("Divider_", "Divider");
        return "WallRun_" + dividerName;
    }

    internal static void ApplyDoors(Scene scene)
    {
        bool hub = scene.name == "IntroductionHub";
        bool functionalGroups = scene.name == "FunctionalGroupHall";
        Dictionary<string, Sprite> doorArt = AssetDatabase.LoadAllAssetsAtPath(DoorAtlasPath)
            .OfType<Sprite>().ToDictionary(sprite => sprite.name);
        Dictionary<string, Sprite> closedArt = AssetDatabase.LoadAllAssetsAtPath(ClosedDoorAtlasPath)
            .OfType<Sprite>().ToDictionary(sprite => sprite.name);
        Transform[] all = scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        Transform surface = all.Single(item => item.name == "RoomSurfaceArt");
        Physics2D.SyncTransforms();
        foreach (Transform door in all)
        {
            bool entrance = door.name == "EntranceDoorClosed";
            bool exit = door.name == "ExitDoor" ||
                door.name.StartsWith("ExitDoorTo", StringComparison.Ordinal);
            bool divider = door.name.StartsWith("GateToLevel", StringComparison.Ordinal);
            Room2EntryPassageSeal2D arrivalSeal = door.GetComponent<Room2EntryPassageSeal2D>();
            if (!entrance && !exit && !divider && arrivalSeal == null)
                continue;

            bool north = hub || (functionalGroups && door.name == "GateToLevel2");
            bool south = functionalGroups && entrance;
            Sprite sprite = north ? doorArt["backgroundAssets_5"] :
                closedArt[south ? "door_south_closed" : entrance ? "door_west_closed" : "door_east_closed"];
            SpriteRenderer renderer = DoorRenderer(door);
            if (renderer == null)
                continue;
            if (renderer.transform == door ||
                (renderer.name != "WoodDoorArt" && renderer.name != "DoorArt"))
            {
                renderer.enabled = false;
                GameObject art = new GameObject("WoodDoorArt");
                art.transform.SetParent(door, false);
                renderer = art.AddComponent<SpriteRenderer>();
            }

            BoxCollider2D barrier = door.GetComponent<BoxCollider2D>();
            Vector3 position = hub ? renderer.transform.position : door.position;
            float scale = renderer.transform.lossyScale.x;
            Vector3 sealedOffset = Vector3.zero;
            SpriteRenderer openVisual = null;
            if (north && !hub)
            {
                // Fit the 32 opaque pixels of the front door into the divider gap.
                float opening = barrier.size.x * Mathf.Abs(barrier.transform.lossyScale.x);
                scale = opening * sprite.pixelsPerUnit / (sprite.rect.width - 2f);
                SpriteRenderer beam = surface.Find("WallRun_Inner_Wall_Middle4_Base")
                    .GetComponent<SpriteRenderer>();
                position.y = beam.bounds.min.y + opening * 0.5f;
                // From the upper bay, the closed south-facing panel sits on the floor lip.
                Sprite threshold = closedArt["door_south_closed"];
                float rimTop = surface.Find("WallRun_Inner_Wall_Middle4_NorthRim")
                    .GetComponent<SpriteRenderer>().bounds.max.y;
                sealedOffset.y = rimTop + scale * threshold.rect.height /
                    (2f * threshold.pixelsPerUnit) - position.y;
            }
            else if (south)
            {
                float opening = barrier.size.x * Mathf.Abs(barrier.transform.lossyScale.x);
                scale = opening * sprite.pixelsPerUnit / sprite.rect.width;
                float rimBottom = surface.Find("WallRun_OuterSouthRim")
                    .GetComponent<SpriteRenderer>().bounds.min.y;
                position.y = rimBottom + scale * sprite.rect.height / (2f * sprite.pixelsPerUnit);
            }
            else if (!north)
            {
                float height;
                if (entrance || exit)
                {
                    string rim = entrance ? "WallRun_OuterWestRim" : "WallRun_OuterEastRim";
                    Bounds upper = surface.Find(rim).GetComponent<SpriteRenderer>().bounds;
                    Bounds lower = surface.Find(rim + "Lower1").GetComponent<SpriteRenderer>().bounds;
                    position.x = upper.center.x;
                    position.y = (upper.min.y + lower.max.y) * 0.5f;
                    height = upper.min.y - lower.max.y;
                }
                else
                {
                    position = barrier.transform.TransformPoint(barrier.offset);
                    // The arrival seal is disabled while the passage is open,
                    // so use its configured shape even when its bounds are empty.
                    height = barrier.size.y * Mathf.Abs(barrier.transform.lossyScale.y);
                }
                scale = height * sprite.pixelsPerUnit / sprite.rect.height;
                float passageX = position.x;
                float halfPanel = scale * sprite.rect.width / (2f * sprite.pixelsPerUnit);
                if (entrance || exit)
                {
                    position.x += (entrance ? 1f : -1f) * (halfPanel - RimWidth * 0.5f);
                }
                else
                {
                    // Each bay's camera stops just short of the divider center.
                    float panelOffset = halfPanel + 0.225f;
                    position.x -= panelOffset;
                    if (divider) sealedOffset.x = 2f * panelOffset;
                }

                if (!entrance)
                {
                    // Room 2's entrance passage is crossed westward. Its open
                    // leaf belongs in the arrival bay, across from the sealed view.
                    bool west = arrivalSeal != null;
                    Sprite leaf = doorArt[west ? "door_west_open" : "door_east_open"];
                    float edgeX = passageX + (exit ? RimWidth * 0.5f : west ? 0.225f : -0.225f);
                    Vector3 hinge = new Vector3(edgeX, position.y + height * 0.5f, position.z);
                    openVisual = door.Find("OpenDoorArt")?.GetComponent<SpriteRenderer>();
                    if (openVisual == null)
                    {
                        GameObject art = new GameObject("OpenDoorArt");
                        art.transform.SetParent(door, false);
                        openVisual = art.AddComponent<SpriteRenderer>();
                    }
                    SetDoorVisual(openVisual, leaf, hinge, scale, -13, false);
                }
            }

            SetDoorVisual(renderer, sprite, position, scale, hub ? 2 : -13, true);

            LevelGate gate = door.GetComponent<LevelGate>();
            if (gate != null)
            {
                SerializedObject serialized = new SerializedObject(gate);
                serialized.FindProperty("doorSprite").objectReferenceValue = renderer;
                serialized.FindProperty("lockedColor").colorValue = Color.white;
                serialized.FindProperty("hideWhenUnlocked").boolValue = true;
                serialized.FindProperty("openDoorArt").objectReferenceValue =
                    north ? doorArt["door_north_open"] : null;
                serialized.FindProperty("openDoorVisual").objectReferenceValue = openVisual;
                serialized.FindProperty("sealedDoorArt").objectReferenceValue =
                    divider ? closedArt[north ? "door_south_closed" : "door_west_closed"] : null;
                serialized.FindProperty("sealedDoorOffset").vector2Value =
                    door.InverseTransformVector(sealedOffset);
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            if (arrivalSeal != null)
            {
                barrier.enabled = true;
                SerializedObject serialized = new SerializedObject(arrivalSeal);
                serialized.FindProperty("visual").objectReferenceValue = renderer;
                serialized.FindProperty("openDoorVisual").objectReferenceValue = openVisual;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            if (functionalGroups && exit)
            {
                var transition = all.Single(item => item.name == "EsterificationChambers_Transition")
                    .GetComponent<SceneTransitionTrigger>();
                BoxCollider2D blocker = FitRoom2ExitCollider(door, all);
                SerializedObject serialized = new SerializedObject(transition);
                serialized.FindProperty("lockedDoorVisual").objectReferenceValue = renderer;
                serialized.FindProperty("openDoorVisual").objectReferenceValue = openVisual;
                serialized.FindProperty("lockedDoorCollider").objectReferenceValue = blocker;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static BoxCollider2D FitRoom2ExitCollider(Transform door, Transform[] roomObjects)
    {
        Bounds upper = roomObjects.Single(item => item.name == "Wall_East_Upper")
            .GetComponent<BoxCollider2D>().bounds;
        Bounds lower = roomObjects.Single(item => item.name == "Wall_East_Lower")
            .GetComponent<BoxCollider2D>().bounds;
        float centerY = (upper.min.y + lower.max.y) * 0.5f;
        Vector3 localSize = door.InverseTransformVector(
            new Vector3(upper.size.x, upper.min.y - lower.max.y, 0f));
        var collider = door.GetComponent<BoxCollider2D>();
        if (collider == null)
            collider = door.gameObject.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y));
        collider.offset = door.InverseTransformPoint(
            new Vector3(upper.center.x, centerY, door.position.z));
        collider.isTrigger = false;
        collider.enabled = true;
        return collider;
    }

    private static void SetDoorVisual(SpriteRenderer renderer, Sprite sprite,
        Vector3 position, float scale, int sortingOrder, bool visible)
    {
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.color = Color.white;
        renderer.sortingOrder = sortingOrder;
        renderer.enabled = visible;
        renderer.transform.position = position;
        renderer.transform.rotation = Quaternion.identity;
        Vector3 parentScale = renderer.transform.parent.lossyScale;
        renderer.transform.localScale = new Vector3(
            scale / Mathf.Abs(parentScale.x), scale / Mathf.Abs(parentScale.y), 1f);
    }

    private static SpriteRenderer DoorRenderer(Transform door)
    {
        Transform existingArt = door.Find("WoodDoorArt");
        if (existingArt != null)
            return existingArt.GetComponent<SpriteRenderer>();
        LevelGate gate = door.GetComponent<LevelGate>();
        if (gate != null)
        {
            SerializedObject serialized = new SerializedObject(gate);
            SpriteRenderer linked = serialized.FindProperty("doorSprite").objectReferenceValue
                as SpriteRenderer;
            if (linked != null) return linked;
        }
        return door.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault();
    }

    private static void AddSides(Transform parent, Sprite sprite, string name,
        float x, Bounds[] segments, float topRimY, float southRimY)
    {
        for (int index = 0; index < segments.Length; index++)
        {
            float top = index == 0 ? topRimY - 0.515625f : segments[index].max.y;
            float bottom = index == segments.Length - 1
                ? southRimY + 0.515625f : segments[index].min.y;
            if (top <= bottom)
                throw new InvalidOperationException("Wall segment has no drawable span: " + name);
            string pieceName = name + (index == 0 ? string.Empty : "Lower" + index);
            CreateTiled(parent, pieceName, sprite, new Vector2(x, (top + bottom) * 0.5f),
                new Vector2(RimWidth, top - bottom),
                new Vector2(CornerScale, CornerScale), -16);
        }
    }

    private static void CreateCorner(Transform parent, string name, Sprite sprite, Vector2 position)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(CornerScale, CornerScale, 1f);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = -14;
    }

    internal static SpriteRenderer CreateTiled(Transform parent, string name, Sprite sprite,
        Vector2 position, Vector2 worldSize, Vector2 scale, int sortingOrder)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = new Vector3(scale.x, scale.y, 1f);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.tileMode = SpriteTileMode.Continuous;
        renderer.size = new Vector2(worldSize.x / scale.x, worldSize.y / scale.y);
        renderer.sortingOrder = sortingOrder;
        return renderer;
    }
}
#endif
