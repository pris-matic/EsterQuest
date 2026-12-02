using System;
using TMPro;
using UnityEngine;

[CreateAssetMenu(menuName = "EsterQuest/Room Hint Catalog")]
public sealed class RoomHintCatalog : ScriptableObject
{
    [Serializable]
    internal struct Entry
    {
        public string key;
        public Sprite image;
        public string caption;
        public bool replacePrintedHeading;
    }

    [SerializeField] private TMP_FontAsset gameFont;
    [SerializeField] private Sprite wallBoard;
    [SerializeField] private Entry[] entries = Array.Empty<Entry>();

    private static RoomHintCatalog cached;

    public TMP_FontAsset GameFont => gameFont;
    public Sprite WallBoard => wallBoard;

    public static RoomHintCatalog Load()
    {
        if (cached == null)
            cached = Resources.Load<RoomHintCatalog>("RoomHintCatalog");
        return cached;
    }

    public Sprite Find(string key) => FindEntry(key).image;

    internal Entry FindEntry(string key)
    {
        if (string.IsNullOrEmpty(key) || entries == null) return default;
        foreach (Entry entry in entries)
            if (entry.key == key) return entry;
        return default;
    }
}
