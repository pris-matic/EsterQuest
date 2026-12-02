using NUnit.Framework;
using UnityEngine;

public sealed class PurificationLegacyWorkupGeometryTests
{
    private const float Epsilon = 0.001f;
    private const float TrackClearance = 0.75f;

    [Test]
    public void LegacyEsterUpgradeBuildsSeparatedRightAngleTracks()
    {
        var bay = new GameObject("Legacy Room 5 ester bay");
        var texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1),
            new Vector2(0.5f, 0.5f), 1f);

        try
        {
            var bench = bay.AddComponent<PurificationBenchController2D>();
            bay.AddComponent<PurificationWorldRoute2D>();
            var presenterObject = new GameObject("ConveyorPresenter");
            presenterObject.transform.SetParent(bay.transform);
            var presenter = presenterObject.AddComponent<PurificationConveyorPresenter2D>();
            bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);

            var source = new GameObject("SourceStation");
            source.transform.SetParent(bay.transform);
            source.AddComponent<SpriteRenderer>().sprite = sprite;

            PurificationLabRuntimeUpgrade2D.Upgrade(bench);

            Transform tracksRoot = bay.transform.Find("WorkupTracks");
            Assert.That(tracksRoot, Is.Not.Null, "The legacy upgrade must build its fallback tracks.");
            var tracks = tracksRoot.GetComponentsInChildren<PurificationConveyorSegment2D>(true);
            Assert.That(tracks.Length, Is.EqualTo(11));

            foreach (var track in tracks)
            {
                Assert.That(track.Waypoints.Count, Is.GreaterThanOrEqualTo(2), track.name);
                for (int i = 0; i + 1 < track.Waypoints.Count; i++)
                {
                    Vector2 a = track.Waypoints[i];
                    Vector2 b = track.Waypoints[i + 1];
                    float dx = Mathf.Abs(a.x - b.x);
                    float dy = Mathf.Abs(a.y - b.y);
                    Assert.That(dx + dy, Is.GreaterThan(Epsilon), track.name + " has a zero-length leg");
                    Assert.That(dx < Epsilon || dy < Epsilon, Is.True,
                        track.name + " cuts diagonally from " + a + " to " + b);
                }
            }

            for (int first = 0; first < tracks.Length; first++)
                for (int second = first + 1; second < tracks.Length; second++)
                    AssertSeparated(tracks[first], tracks[second]);
        }
        finally
        {
            Object.DestroyImmediate(bay);
            Object.DestroyImmediate(sprite);
            Object.DestroyImmediate(texture);
        }
    }

    private static void AssertSeparated(PurificationConveyorSegment2D first,
        PurificationConveyorSegment2D second)
    {
        for (int i = 0; i + 1 < first.Waypoints.Count; i++)
            for (int j = 0; j + 1 < second.Waypoints.Count; j++)
            {
                Vector2 a = first.Waypoints[i];
                Vector2 b = first.Waypoints[i + 1];
                Vector2 c = second.Waypoints[j];
                Vector2 d = second.Waypoints[j + 1];
                bool firstHorizontal = Mathf.Abs(a.y - b.y) < Epsilon;
                bool secondHorizontal = Mathf.Abs(c.y - d.y) < Epsilon;

                if (firstHorizontal == secondHorizontal)
                {
                    float projection = firstHorizontal
                        ? IntervalOverlap(a.x, b.x, c.x, d.x)
                        : IntervalOverlap(a.y, b.y, c.y, d.y);
                    if (projection <= Epsilon) continue;
                    float gap = firstHorizontal ? Mathf.Abs(a.y - c.y) : Mathf.Abs(a.x - c.x);
                    Assert.That(gap, Is.GreaterThanOrEqualTo(TrackClearance),
                        first.name + " crowds " + second.name);
                }
                else
                {
                    Vector2 h1 = firstHorizontal ? a : c;
                    Vector2 h2 = firstHorizontal ? b : d;
                    Vector2 v1 = firstHorizontal ? c : a;
                    Vector2 v2 = firstHorizontal ? d : b;
                    bool crosses = StrictlyBetween(v1.x, h1.x, h2.x) &&
                        StrictlyBetween(h1.y, v1.y, v2.y);
                    Assert.That(crosses, Is.False,
                        first.name + " crosses " + second.name +
                        " at (" + v1.x + ", " + h1.y + ")");
                }
            }
    }

    private static float IntervalOverlap(float a, float b, float c, float d) =>
        Mathf.Min(Mathf.Max(a, b), Mathf.Max(c, d)) -
        Mathf.Max(Mathf.Min(a, b), Mathf.Min(c, d));

    private static bool StrictlyBetween(float value, float a, float b) =>
        value > Mathf.Min(a, b) + Epsilon && value < Mathf.Max(a, b) - Epsilon;
}
