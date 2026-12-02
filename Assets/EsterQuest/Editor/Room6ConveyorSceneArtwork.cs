#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class Room6ConveyorSceneArtwork
{
    private const string LibraryPath = "Assets/EsterQuest/OwnAssets/Animated/Room6ConveyorSprites.asset";

    internal static void Bake(Transform trial)
    {
        Transform old = trial.Find(AspirinTrialBeltArtwork2D.RootName);
        if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        Transform artwork = AspirinTrialBeltArtwork2D.Build(trial);
        if (artwork == null || artwork.childCount == 0)
            throw new InvalidOperationException("Room 6 conveyor artwork is missing its routes or sprites.");
        Texture2D library = AssetDatabase.LoadAssetAtPath<Texture2D>(LibraryPath);
        if (library == null)
        {
            library = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            { name = "Room 6 conveyor sprite library", filterMode = FilterMode.Point };
            library.SetPixel(0, 0, Color.white);
            library.Apply();
            AssetDatabase.CreateAsset(library, LibraryPath);
        }
        var sprites = AssetDatabase.LoadAllAssetsAtPath(LibraryPath).OfType<Sprite>()
            .ToDictionary(sprite => sprite.name);
        foreach (SpriteRenderer part in artwork.GetComponentsInChildren<SpriteRenderer>())
            part.sprite = PurificationLabSceneArtwork.PersistentSprite(part.sprite, library, sprites);
        AssetDatabase.SaveAssetIfDirty(library);
    }
}
#endif
