using System;
using UnityEngine;

public sealed class JournalNotebookArt : ScriptableObject
{
    [SerializeField] private Texture2D[] bookmarks;
    [SerializeField] private Texture2D[] openingFrames;
    [SerializeField] private Texture2D[] turnFrames;
    [SerializeField] private Sprite[] accessories;
    [SerializeField] private Texture2D[] sketches;

    [SerializeField] private Texture2D mapIllustrations;

    internal Texture2D MapIllustrations => mapIllustrations;

    internal bool IsReady => bookmarks != null && bookmarks.Length == 4 &&
        Array.TrueForAll(bookmarks, frame => frame != null);

    internal int OpeningFrameCount => openingFrames?.Length ?? 0;
    internal Texture2D Bookmark(int index) => At(bookmarks, index);
    internal Texture2D OpeningFrame(int index) => At(openingFrames, index);
    internal Texture2D TurnFrame(int index, int frame) => At(turnFrames, index * 2 + frame);
    internal Sprite Accessory(int index) => At(accessories, index);
    internal Texture2D Sketch(JournalSketch kind) => At(sketches, (int)kind);

    private static T At<T>(T[] items, int index) where T : UnityEngine.Object =>
        items != null && index >= 0 && index < items.Length ? items[index] : null;
}

internal enum JournalSketch
{
    None = -1,
    CarboxylicAcid,
    SalicylicAcid,
    HydroxylComparison,
    AspirinFiltration,
    ResearchWingRoute
}

