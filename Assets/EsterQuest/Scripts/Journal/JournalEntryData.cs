using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "JournalEntryData",
    menuName = "EsterQuest/Journal/Journal Entry Data"
)]
public class JournalEntryData : ScriptableObject
{
    [Header("All Possible Journal Entries")]
    public JournalEntryDefinition[] entries;

    public JournalEntryDefinition GetEntry(string entryId)
    {
        if (entries == null)
        {
            return null;
        }

        foreach (JournalEntryDefinition entry in entries)
        {
            if (entry.entryId == entryId)
            {
                return entry;
            }
        }

        return null;
    }
}

[Serializable]
public class JournalEntryDefinition
{
    [Header("Identity")]
    public string entryId;

    [Header("Display Content")]
    public string title;

    [TextArea(3, 10)]
    public string body;

    [Header("Journal Section")]
    public JournalSection section;

    [Header("Unlock Rule")]
    public JournalUnlockType unlockType;

    [Tooltip("The ID used by the unlock rule, such as room1_level1 or disc_lesson_table.")]
    public string unlockId;
}

public enum JournalSection
{
    Objectives,
    Progress,
    ChemistryNotes,
    Discoveries,
    FeedbackAndHints
}

public enum JournalUnlockType
{
    LevelCompleted,
    ManualDiscovery,
    FeedbackEvent
}