using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

internal static class PurificationLabSceneArtwork
{
    private const string SpriteLibrary = "Assets/EsterQuest/OwnAssets/Animated/Room5SceneSprites.asset";

    internal static void Bake(Transform isolation, Transform workup)
    {
        var white = AssetDatabase.LoadAssetAtPath<Texture2D>(SpriteLibrary);
        if (white == null)
        {
            white = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                name = "White pixel",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            white.SetPixel(0, 0, Color.white);
            white.Apply();
            AssetDatabase.CreateAsset(white, SpriteLibrary);
        }

        var sprites = AssetDatabase.LoadAllAssetsAtPath(SpriteLibrary).OfType<Sprite>()
            .ToDictionary(sprite => sprite.name);
        BakeBay(isolation, PurificationChainStage.AspirinIsolation, white, sprites);
        BakeBay(workup, PurificationChainStage.Extraction, white, sprites);
        AssetDatabase.SaveAssetIfDirty(white);
    }

    private static void BakeBay(Transform bay, PurificationChainStage stage, Texture2D white,
        Dictionary<string, Sprite> sprites)
    {
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var staging = new GameObject("Room 5 art staging");
            SceneManager.MoveGameObjectToScene(staging, preview);
            Transform copy = Object.Instantiate(bay, staging.transform, true);
            var originals = bay.GetComponentsInChildren<Renderer>(true);
            var before = copy.GetComponentsInChildren<Renderer>(true);
            var existing = new HashSet<Transform>(copy.GetComponentsInChildren<Transform>(true));

            copy.GetComponentInChildren<PurificationConveyorPresenter2D>()
                .BuildArtworkForSceneAuthoring(stage);
            Transform[] generated = copy.GetComponentsInChildren<Transform>(true)
                .Where(item => !existing.Contains(item) && existing.Contains(item.parent) &&
                    item.GetComponentInChildren<SpriteRenderer>(true) != null).ToArray();
            if (generated.Length == 0)
                throw new InvalidOperationException("Room 5's artist artwork could not be built for " + bay.name);

            foreach (Transform item in generated)
            foreach (SpriteRenderer renderer in item.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.sprite = PersistentSprite(renderer.sprite, white, sprites);

            Transform previous = bay.Find(PurificationConveyorPresenter2D.SavedArtworkName);
            if (previous != null) Object.DestroyImmediate(previous.gameObject);
            var saved = new GameObject(PurificationConveyorPresenter2D.SavedArtworkName).transform;
            saved.SetParent(bay, false);
            foreach (Transform item in generated)
            {
                Transform savedItem = Object.Instantiate(item, saved, true);
                savedItem.name = item.name;
            }

            for (int i = 0; i < originals.Length; i++)
                if (originals[i] != null && originals[i].enabled && !before[i].enabled)
                    originals[i].enabled = false;
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    internal static Sprite PersistentSprite(Sprite sprite, Texture2D white,
        Dictionary<string, Sprite> sprites)
    {
        if (sprite == null || EditorUtility.IsPersistent(sprite)) return sprite;
        bool whitePixel = sprite.texture == Texture2D.whiteTexture;
        Texture2D texture = whitePixel ? white : sprite.texture;
        if (!EditorUtility.IsPersistent(texture))
            throw new InvalidOperationException("Cannot save artwork from a transient texture: " + sprite.name);

        Rect rect = whitePixel ? new Rect(0, 0, 1, 1) : sprite.rect;
        Vector2 pivot = sprite.pivot;
        string key = FormattableString.Invariant(
            $"{texture.name}_{rect.x}_{rect.y}_{rect.width}_{rect.height}_{pivot.x}_{pivot.y}");
        if (sprites.TryGetValue(key, out Sprite existing)) return existing;

        Sprite saved = Sprite.Create(texture, rect, new Vector2(pivot.x / rect.width, pivot.y / rect.height),
            sprite.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        saved.name = key;
        AssetDatabase.AddObjectToAsset(saved, white);
        sprites.Add(key, saved);
        return saved;
    }
}
