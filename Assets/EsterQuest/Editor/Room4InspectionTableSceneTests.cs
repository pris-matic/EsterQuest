using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class Room4InspectionTableSceneTests
{
    [Test]
    public void ChemistCChecksBesidePortraitTablesInBothBays()
    {
        Scene room = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity",
            OpenSceneMode.Additive);
        try
        {
            int count = 0;
            foreach (GameObject root in room.GetRootGameObjects())
            foreach (Room4InspectionTable2D table in
                root.GetComponentsInChildren<Room4InspectionTable2D>(true))
            {
                count++;
                BoxCollider2D body = table.GetComponent<BoxCollider2D>();
                Transform stand = table.transform.Find("ChemistStand");
                Assert.That(body, Is.Not.Null);
                Assert.That(stand, Is.Not.Null);
                var art = table.transform.Find("TableArtSlot").GetComponent<SpriteRenderer>();
                Assert.That(art.sprite.name, Is.EqualTo("ChemistCDeskNarrow"));
                Assert.That(art.bounds.size.x, Is.InRange(1.80f, 1.92f));
                Assert.That(art.bounds.size.y, Is.InRange(3.4f, 3.6f));
                Assert.That(art.transform.lossyScale.x,
                    Is.EqualTo(art.transform.lossyScale.y).Within(0.001f));
                Assert.That(art.sprite.texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(body.isTrigger, Is.False);
                Assert.That(body.size.x, Is.LessThan(art.bounds.size.x * 0.8f));
                Assert.That(body.size.y, Is.LessThan(art.bounds.size.y * 0.7f));
                Assert.That(body.size.y, Is.GreaterThan(body.size.x),
                    "The checking table should be portrait in each bay.");
                Assert.That(stand.position.x,
                    Is.LessThan(table.transform.position.x - body.size.x / 2f - 0.5f),
                    "Chemist C should stand to the left of the table with walking clearance.");
                Assert.That(Mathf.Abs(stand.position.y - table.transform.position.y),
                    Is.LessThan(0.25f),
                    "Chemist C should face the side of the table, not stand above it.");
                float left = table.transform.parent.name == "Room4_Level1" ? -10f : 18f;
                float right = table.transform.parent.name == "Room4_Level1" ? 18f : 46f;
                Assert.That(stand.position.x, Is.GreaterThan(left + 2f),
                    "Chemist C must have body clearance from the bay's west wall.");
                Assert.That(table.transform.position.x + body.size.x / 2f,
                    Is.LessThan(right - 0.5f),
                    "The inspection table must remain inside the puzzle bay.");
            }
            Assert.That(count, Is.EqualTo(2));
        }
        finally
        {
            EditorSceneManager.CloseScene(room, true);
        }
    }

    [Test]
    public void FirstBayCheckingTableHasClearApproachOnLeftSide()
    {
        Scene room = EditorSceneManager.OpenScene(
            "Assets/EsterQuest/Scenes/Rooms/ReactionSetupWing.unity",
            OpenSceneMode.Additive);
        try
        {
            Physics2D.SyncTransforms();
            Transform bay = null;
            foreach (GameObject root in room.GetRootGameObjects())
            {
                bay = root.transform.Find("Room4_Level1");
                if (bay != null) break;
            }
            Assert.That(bay, Is.Not.Null);
            Transform table = bay.Find("InspectionTable");
            Transform stand = table.Find("ChemistStand");
            BoxCollider2D methanol = bay.Find("ReagentShelf/Methanol")
                .GetComponent<BoxCollider2D>();
            BoxCollider2D westWall = bay.parent.Find("Environment/Wall_West_South")
                .GetComponent<BoxCollider2D>();
            BoxCollider2D tableBody = table.GetComponent<BoxCollider2D>();
            BoxCollider2D runControl = bay.Find("ReactionRig/Run")
                .GetComponent<BoxCollider2D>();

            Assert.That(table.position.x + tableBody.size.x / 2f,
                Is.LessThan(methanol.bounds.min.x - 2f),
                "The first checking table belongs west of the reagent work area.");
            Assert.That(stand.position.x - 0.5f,
                Is.GreaterThan(westWall.bounds.max.x + 1f),
                "C needs room beside the west wall.");
            Assert.That(tableBody.bounds.Intersects(runControl.bounds), Is.False,
                "The first checking table must not cover the RUN control.");

            Vector2 firstSide = (Vector2)stand.position + Vector2.left * 1.8f;
            Vector2 firstAisle = new Vector2(firstSide.x, 0f);
            AssertOpenBodySegment(room, new Vector2(-3f, 0f), firstAisle);
            AssertOpenBodySegment(room, firstAisle, firstSide);
            AssertOpenBodySegment(room, firstSide, stand.position);
        }
        finally
        {
            EditorSceneManager.CloseScene(room, true);
        }
    }

    private static void AssertOpenBodySegment(Scene room, Vector2 from, Vector2 to)
    {
        // C has a one-unit body and needs a small movement margin.
        const float halfWidth = 0.62f;
        Vector2 min = Vector2.Min(from, to) - Vector2.one * halfWidth;
        Vector2 max = Vector2.Max(from, to) + Vector2.one * halfWidth;
        foreach (GameObject root in room.GetRootGameObjects())
        foreach (Collider2D solid in root.GetComponentsInChildren<Collider2D>(true))
        {
            if (!solid.enabled || !solid.gameObject.activeInHierarchy ||
                solid.isTrigger || solid.name == "Floor") continue;
            Bounds bounds = solid.bounds;
            bool crosses = min.x < bounds.max.x - 0.001f &&
                max.x > bounds.min.x + 0.001f &&
                min.y < bounds.max.y - 0.001f &&
                max.y > bounds.min.y + 0.001f;
            Assert.That(crosses, Is.False,
                "C's first-bay approach crosses " + solid.name);
        }
    }
}
