#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RoomDecorationApply
{
    private const string LayoutPath = "Assets/EsterQuest/Editor/RoomDecorationLayout.json";
    private const string SceneDirectory = "Assets/EsterQuest/Scenes/Rooms/";
    private const float FurnitureFrontInset = 0.24f;
    private static readonly string[] SpriteSheets =
    {
        "Assets/EsterQuest/OwnAssets/RoomDesign/backgroundAssets.png",
        "Assets/EsterQuest/OwnAssets/RoomDesign/analyzersTwo.png",
        "Assets/EsterQuest/OwnAssets/RoomDesign/varietyAssets.png",
        "Assets/EsterQuest/OwnAssets/RoomDesign/tinyAssets.png",
        "Assets/EsterQuest/OwnAssets/RoomDesign/room1ExtendedBench.png",
        "Assets/EsterQuest/OwnAssets/RoomDesign/roomTeachingIsland.png",
        "Assets/EsterQuest/OwnAssets/Static/moreFurniture.png"
    };

    [Serializable]
    private sealed class LayoutFile
    {
        public RoomLayout[] rooms;
    }

    [Serializable]
    private sealed class RoomLayout
    {
        public int number;
        public string scene;
        public Cluster[] clusters;
    }

    [Serializable]
    private sealed class Cluster
    {
        public string name;
        public float x;
        public float y;
        public Part[] parts;
    }

    [Serializable]
    private sealed class Part
    {
        public string sprite;
        public float x;
        public float y;
        public float scale;
        public int order;
        public float floorDepth;
    }

    [MenuItem("Tools/EsterQuest/Apply Room Decorations")]
    public static void ApplyAllScenes()
    {
        LayoutFile layout = LoadLayout();
        RoomLayout[] orderedRooms = layout.rooms.OrderBy(item => item.number).ToArray();
        foreach (RoomLayout room in orderedRooms)
        {
            string path = SceneDirectory + room.scene + ".unity";
            Scene loaded = SceneManager.GetSceneByPath(path);
            if (loaded.IsValid() && loaded.isLoaded && loaded.isDirty)
                throw new InvalidOperationException(
                    "Save or discard pending changes in " + path +
                    " before applying room decoration.");
        }

        foreach (RoomLayout room in orderedRooms)
        {
            string path = SceneDirectory + room.scene + ".unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty)
                    throw new InvalidOperationException(
                        "Save or discard pending changes in " + path +
                        " before applying room decoration.");
                ApplyToScene(scene, room.number);
                if (!EditorSceneManager.SaveScene(scene))
                    throw new InvalidOperationException("Could not save decorated scene: " + path);
                Debug.Log("Applied " + room.clusters.Length + " decoration groups to " + path);
            }
            finally
            {
                if (openedHere)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    public static void ApplyToScene(Scene scene, int roomNumber)
    {
        if (!scene.IsValid() || !scene.isLoaded)
            throw new ArgumentException("Open the target scene before applying decoration.", nameof(scene));

        RoomLayout room = LoadLayout().rooms.Single(item =>
            item.number == roomNumber && item.scene == scene.name);
        Dictionary<string, Sprite> sprites = LoadSprites();
        foreach (GameObject previous in scene.GetRootGameObjects()
            .Where(root => root.name == "RoomDecor").ToArray())
            UnityEngine.Object.DestroyImmediate(previous);

        GameObject root = new GameObject("RoomDecor");
        SceneManager.MoveGameObjectToScene(root, scene);
        foreach (Cluster cluster in room.clusters)
        {
            if (string.IsNullOrWhiteSpace(cluster.name) || cluster.parts == null || cluster.parts.Length == 0)
                throw new InvalidOperationException("Decoration cluster has no name or sprite parts.");

            GameObject group = new GameObject(cluster.name);
            group.transform.SetParent(root.transform, false);
            group.transform.localPosition = new Vector3(cluster.x, cluster.y, 0f);
            for (int index = 0; index < cluster.parts.Length; index++)
            {
                Part part = cluster.parts[index];
                if (!sprites.TryGetValue(part.sprite, out Sprite sprite))
                    throw new InvalidOperationException("Unknown decoration sprite: " + part.sprite);
                if (part.scale <= 0f || part.order >= 0)
                    throw new InvalidOperationException("Decoration sprite must have a positive uniform scale and negative sorting order.");

                GameObject art = new GameObject(index.ToString("00") + "_" + part.sprite);
                art.transform.SetParent(group.transform, false);
                art.transform.localPosition = new Vector3(part.x, part.y, 0f);
                art.transform.localScale = new Vector3(part.scale, part.scale, 1f);
                SpriteRenderer renderer = art.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = part.order;

                if (part.floorDepth > 0f || part.sprite is "backgroundAssets_1" or "backgroundAssets_2" or
                    "room1ExtendedBench" or "roomTeachingIsland" or "varietyAssets_0" or "varietyAssets_2" or "varietyAssets_5")
                {
                    Bounds artwork = sprite.bounds;
                    float height = artwork.size.y * part.scale;
                    float frontInset = Mathf.Min(FurnitureFrontInset, height * 0.25f);
                    float depthFraction = part.sprite switch
                    {
                        "backgroundAssets_1" => 0.72f,
                        "varietyAssets_0" or "varietyAssets_2" or "varietyAssets_5" => 0.56f,
                        _ => 0.54f
                    };
                    // Fit the solid base while the full sprite provides the occlusion.
                    float depth = part.floorDepth > 0f
                        ? part.floorDepth : Mathf.Min(height * depthFraction, height - 2f * frontInset);
                    float front = part.y + artwork.min.y * part.scale + frontInset;
                    BoxCollider2D hitbox = group.AddComponent<BoxCollider2D>();
                    hitbox.offset = new Vector2(part.x + artwork.center.x * part.scale, front + depth * 0.5f);
                    hitbox.size = new Vector2(artwork.size.x * part.scale, depth);
                }
            }

            if (room.number == 2 && cluster.name == "EntryDemonstrationAnalyzer")
            {
                group.AddComponent<Room2DemoAnalyzer2D>();
                BoxCollider2D reach = group.AddComponent<BoxCollider2D>();
                reach.isTrigger = true;
                // Players approach from the open aisle on the left of the prep bench.
                reach.offset = new Vector2(-0.7f, -0.5f);
                reach.size = new Vector2(2.9f, 2.65f);
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
    }

    private static LayoutFile LoadLayout()
    {
        TextAsset asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LayoutPath);
        if (asset == null)
            throw new InvalidOperationException("Missing room decoration layout: " + LayoutPath);
        LayoutFile layout = JsonUtility.FromJson<LayoutFile>(asset.text);
        if (layout?.rooms == null || layout.rooms.Length != 6)
            throw new InvalidOperationException("The room decoration layout must list all six rooms.");
        return layout;
    }

    private static Dictionary<string, Sprite> LoadSprites()
    {
        var sprites = new Dictionary<string, Sprite>();
        foreach (string path in SpriteSheets)
            foreach (Sprite sprite in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>())
                sprites.Add(sprite.name, sprite);
        return sprites;
    }
}
#endif
