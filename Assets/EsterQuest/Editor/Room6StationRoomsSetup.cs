#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class Room6StationRoomsSetup
{
    private const string ScenePath = "Assets/EsterQuest/Scenes/Rooms/AspirinApplicationChamber.unity";
    private const string ArtPath = "Assets/EsterQuest/OwnAssets/RoomDesign/";
    internal const string LayoutName = "Room6StationRooms";
    private const float West = AspirinTrialRoomBuilder2D.West;
    private const float East = AspirinTrialRoomBuilder2D.East;
    private const float South = AspirinTrialRoomBuilder2D.South;
    private const float North = AspirinTrialRoomBuilder2D.North;
    private const float SplitY = -1.5f;
    private const float StarterEdge = -19.75f;
    private const float ReactionEdge = 6f;
    private const float MentorEdge = -19f;
    private const float IsolationEdge = 8f;
    private const float SideWidth = 0.56f;
    private const float Rim = 0.28125f;
    private static readonly Color WallTint = new Color32(223, 230, 212, 255);

    internal static readonly Rect[] Stations =
    {
        Rect.MinMaxRect(West, SplitY, StarterEdge, North),
        Rect.MinMaxRect(StarterEdge, SplitY, ReactionEdge, North),
        Rect.MinMaxRect(ReactionEdge, SplitY, East, North),
        Rect.MinMaxRect(IsolationEdge, South, East, SplitY),
        Rect.MinMaxRect(MentorEdge, South, IsolationEdge, SplitY),
        Rect.MinMaxRect(West, South, MentorEdge, SplitY)
    };

    private readonly struct Opening
    {
        internal readonly string Name;
        internal readonly float Center;
        internal readonly float Width;
        internal readonly string DoorSprite;
        internal float Start => Center - Width * 0.5f;
        internal float End => Center + Width * 0.5f;

        internal Opening(string name, float center, float width, string doorSprite = null)
        { Name = name; Center = center; Width = width; DoorSprite = doorSprite; }
    }

    [MenuItem("Tools/EsterQuest/Room 6/Apply Station Rooms")]
    public static void Apply()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedHere = !scene.isLoaded;
        if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty)
                throw new InvalidOperationException("Save the active Room 6 scene before applying the station rooms.");
            Bake(scene);
            RoomCameraZoneSceneSetup.ConfigureScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save the Room 6 station rooms.");
            Debug.Log("Room 6 saved with six tiled station rooms, five walkable doorways, and artist conveyors.");
        }
        finally
        {
            if (openedHere) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static void Bake(Scene scene)
    {
        Transform room = scene.GetRootGameObjects().Single(item => item.name == "Room6-AspirinApplicationChamber").transform;
        Transform trial = room.Find("Room6_ConnectedTrial");
        Transform guide = trial?.Find("Room6GuideWall");
        if (guide == null || guide.GetComponent<BoxCollider2D>() == null)
            throw new InvalidOperationException("The connected Room 6 layout and its guide wall are required.");
        Transform old = room.Find(LayoutName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        Transform layout = Child(room, LayoutName, Vector2.zero);
        var walls = LoadSprites("floors_walls.png");
        var doors = LoadSprites("backgroundAssets.png");

        for (int i = 0; i < Stations.Length; i++)
        {
            Rect bounds = Stations[i];
            Sprite floor = i < 5 ? RoomSurfaceArtApply.ImportFloorVariant(i + 2) : walls["floors_walls_18"];
            RoomSurfaceArtApply.CreateTiled(layout, "Station" + (i + 1) + "Tiles", floor,
                bounds.center, bounds.size, Vector2.one * 9.375f, -19);
        }

        // Reuse the existing guide-wall collider from west to x=29. Close
        // its east end around the player doorway and the narrow sample hatch.
        Vertical("Station1To2", StarterEdge, SplitY, 21f,
            new Opening("StarterBeltHatch", 4f, 1.55f),
            new Opening("Station1Doorway", 9.7f, 3.3f, "door_east_open"));
        Vertical("Station2To3", ReactionEdge, SplitY, 21f,
            new Opening("PreparationBeltHatch", 4f, 1.55f),
            new Opening("Station2Doorway", 10.2f, 3.3f, "door_east_open"));
        Vertical("Station4To5", IsolationEdge, South, SplitY,
            new Opening("CrudeBeltHatch", -29f, 1.55f),
            new Opening("Station4Doorway", -8.1f, 3.4f, "door_west_open"));
        Vertical("Station5To6", MentorEdge, South, SplitY,
            new Opening("Station5Doorway", -19f, 3.3f, "door_west_open"));

        Span("SharedWall", false, SplitY, West, 29f, solid: false);
        Divide("Station3To4", false, SplitY, 29f, East,
            new Opening("Station3Doorway", 34f, 3.5f, "door_north_open"),
            new Opening("ReactionBeltHatch", 38.5f, 1.55f));

        SpriteRenderer lamp = room.Find("RoomSurfaceArt/WallLamp_North_1")?.GetComponent<SpriteRenderer>();
        if (lamp != null)
        {
            foreach (float x in new[] { 30.4f, -5f, -29f })
            {
                Transform mount = Child(layout, "StationWallLamp", new Vector2(x, SplitY - 0.93f));
                mount.localScale = lamp.transform.lossyScale;
                var renderer = mount.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = lamp.sprite;
                renderer.color = lamp.color;
                renderer.sortingOrder = -14;
            }
        }

        // Shift the existing shelf inside the reaction room's new wall.
        Transform shelf = scene.GetRootGameObjects().SingleOrDefault(item => item.name == "RoomDecor")
            ?.transform.Find("Station3EquipmentShelf");
        if (shelf != null) shelf.position = new Vector3(8.6f, 19.4f, shelf.position.z);
        HideFormerSurfaces(scene);
        AspirinTrialRoomBuilder2D.ApplyStationRoomPresentation(room, trial);
        Room6ConveyorSceneArtwork.Bake(trial);

        void Vertical(string name, float x, float from, float to, params Opening[] openings) =>
            Divide(name, true, x, from, to, openings);

        void Divide(string name, bool vertical, float axis, float start, float end, params Opening[] openings)
        {
            float cursor = start;
            foreach (Opening opening in openings)
            {
                Span(name + "Wall" + opening.Name, vertical, axis, cursor, opening.Start, solid: true);
                AddOpening(vertical, axis, opening);
                cursor = opening.End;
            }
            Span(name + "WallEnd", vertical, axis, cursor, end, solid: true);
        }

        void Span(string name, bool vertical, float axis, float start, float end, bool solid)
        {
            float length = end - start;
            if (length <= 0f) throw new InvalidOperationException("Divider openings must be ordered and separate.");
            float along = (start + end) * 0.5f;
            var location = vertical ? new Vector2(axis, along) : new Vector2(along, axis);
            Transform wall = Child(layout, name, location);
            if (solid)
                wall.gameObject.AddComponent<BoxCollider2D>().size = vertical
                    ? new Vector2(SideWidth, length) : new Vector2(length, 0.8f);
            if (vertical)
            {
                float top = Mathf.Approximately(end, SplitY) ? end - 1.94f : end;
                float height = top - start;
                Vector2 artCenter = new Vector2(axis, (start + top) * 0.5f);
                Strip(wall, "WallFace", "face_fill", artCenter, new Vector2(SideWidth, height), 3.125f, -17);
                Strip(wall, "WestRim", "west_rim", artCenter - Vector2.right * Rim * 0.5f,
                    new Vector2(Rim, height), 4.6875f, -16);
                Strip(wall, "EastRim", "east_rim", artCenter + Vector2.right * Rim * 0.5f,
                    new Vector2(Rim, height), 4.6875f, -16);
            }
            else
            {
                // The north edge reads as the upper rooms' south rim. The
                // lower rooms see the green north wall and its single base.
                Strip(wall, "WallFace", "face_fill", location + Vector2.down * 0.77f,
                    new Vector2(length, 2.34f), 3.125f, -16);
                Strip(wall, "NorthRim", "north_rim", location + Vector2.up * 0.27f,
                    new Vector2(length, Rim), 4.6875f, -15);
                Strip(wall, "WallBase", "wall_base", location + Vector2.down * 1.78f,
                    new Vector2(length, 0.39f), 3.125f, -15);
            }
        }

        void AddOpening(bool vertical, float axis, Opening opening)
        {
            Vector2 center = vertical ? new Vector2(axis, opening.Center) : new Vector2(opening.Center, axis);
            Transform threshold = Child(layout, opening.Name, center);
            if (opening.DoorSprite == null)
            {
                // Samples are animated along the existing rail. This sill
                // reserves the rail opening for the belt, including at its edges.
                threshold.gameObject.AddComponent<BoxCollider2D>().size = vertical
                    ? new Vector2(SideWidth, opening.Width) : new Vector2(opening.Width, 0.8f);
                Vector2 cap = vertical ? new Vector2(SideWidth, 0.18f) : new Vector2(0.18f, 2.34f);
                Vector2 delta = (vertical ? Vector2.up : Vector2.right) * (opening.Width * 0.5f - 0.09f);
                Vector2 underside = vertical ? Vector2.zero : Vector2.down * 0.77f;
                Strip(threshold, "NearFrame", "face_fill", center - delta + underside, cap, 3.125f, -15);
                Strip(threshold, "FarFrame", "face_fill", center + delta + underside, cap, 3.125f, -15);
                return;
            }

            // Interior doors stay open in both directions: a retry or a
            // failed collector can still be brought back or shown to Mentor.
            Sprite leaf = doors[opening.DoorSprite];
            SpriteRenderer art = Child(threshold, "OpenDoorArt", center).gameObject.AddComponent<SpriteRenderer>();
            art.sprite = leaf;
            art.sortingOrder = -13;
            if (vertical)
            {
                // End each green side wall at the opening. A south sill
                // rotated here reads as a second wooden leaf across the gap.
                Vector2 jamb = new Vector2(SideWidth, 0.18f);
                Strip(threshold, "NorthJamb", "north_rim", new Vector2(axis, opening.End + .09f), jamb, 4.6875f, -14);
                Strip(threshold, "SouthJamb", "north_rim", new Vector2(axis, opening.Start - .09f), jamb, 4.6875f, -14);
                float scale = opening.Width / leaf.bounds.size.y;
                float side = opening.DoorSprite == "door_east_open" ? -1f : 1f;
                art.transform.position = new Vector2(axis + side * SideWidth * 0.5f,
                    opening.End - leaf.bounds.max.y * scale);
                art.transform.localScale = Vector3.one * scale;
            }
            else
            {
                float scale = opening.Width / (32f / leaf.pixelsPerUnit);
                // Seat the north-facing lintel on the shared wall rim and
                // show the one-piece south threshold on the upper floor.
                art.transform.position = new Vector2(center.x, center.y + 0.36f - leaf.bounds.max.y * scale);
                art.transform.localScale = Vector3.one * scale;
                Sprite sill = doors["door_south_threshold"];
                Transform step = Child(threshold, "Threshold", center + Vector2.up * .28f);
                step.localScale = new Vector3(opening.Width / sill.bounds.size.x, .26f / sill.bounds.size.y, 1f);
                SpriteRenderer trim = step.gameObject.AddComponent<SpriteRenderer>();
                trim.sprite = sill;
                trim.sortingOrder = -14;
            }
        }

        void Strip(Transform parent, string name, string asset, Vector2 pos, Vector2 size, float scale, int order)
        {
            RoomSurfaceArtApply.CreateTiled(parent, name, walls["wall_6_" + asset],
                pos, size, Vector2.one * scale, order).color = WallTint;
        }
    }

    internal static void HideFormerSurfaces(Scene scene)
    {
        Transform room = scene.GetRootGameObjects().FirstOrDefault(item =>
            item.name == "Room6-AspirinApplicationChamber")?.transform;
        if (room == null || room.Find(LayoutName) == null) return;
        Transform surface = room.Find("RoomSurfaceArt");
        if (surface == null) return;
        foreach (SpriteRenderer renderer in surface.GetComponentsInChildren<SpriteRenderer>(true))
            if (renderer.name is "FloorPattern" or "Floor_Tiled" or "WallRun_Guide" ||
                renderer.name.StartsWith("WallRun_Inner_Room6GuideWall_", StringComparison.Ordinal))
                renderer.enabled = false;
    }

    private static Transform Child(Transform parent, string name, Vector2 world)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.position = world;
        return child;
    }

    private static Dictionary<string, Sprite> LoadSprites(string file) =>
        AssetDatabase.LoadAllAssetsAtPath(ArtPath + file).OfType<Sprite>().ToDictionary(sprite => sprite.name);
}
#endif
