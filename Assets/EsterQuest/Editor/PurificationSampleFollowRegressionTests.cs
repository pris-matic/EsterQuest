using NUnit.Framework;
using TMPro;
using UnityEngine;

public sealed class PurificationSampleFollowRegressionTests
{
    [Test]
    public void StreamReachesTheChosenJarWithoutPlayerEscort()
    {
        var fixture = new GameObject("Room5 autonomous stream fixture");
        try
        {
            var presenter = fixture.AddComponent<PurificationSamplePresenter2D>();
            var bench = fixture.AddComponent<PurificationBenchController2D>();
            var panel = fixture.AddComponent<PurificationBenchPanel2D>();
            bench.Configure(PurificationChainStage.Extraction, "room5_level2", presenter);
            panel.Configure(bench, null, null);
            var route = new PurificationChainRoute(PurificationChainStage.Extraction);
            route.SetWash(1, PurificationWash.Bicarbonate);
            route.SetWash(2, PurificationWash.Hydroxide);
            route.TryConnect(PurificationPortId.Extraction1AqueousOut,
                PurificationPortId.PhenoxideJarIn, out _);
            route.TryConnect(PurificationPortId.Extraction2AqueousOut,
                PurificationPortId.BenzoateJarIn, out _);
            route.TryConnect(PurificationPortId.Extraction2OrganicOut,
                PurificationPortId.MethylbenzeneJarIn, out _);
            var result = PurificationChainEvaluator.Evaluate(route);
            panel.RenderResult(result);
            var first = fixture.transform.Find("BenchCanvas/ResultView/FractionCardText0")
                .GetComponent<TextMeshProUGUI>();
            Assert.That(first.text, Does.Contain("Phenoxide jar B"));
            Assert.That(result.Streams[0].Destination,
                Is.EqualTo(PurificationPortId.PhenoxideJarIn));
            Assert.That(fixture.GetComponent<PlayerController>(), Is.Null);
        }
        finally { Object.DestroyImmediate(fixture); }
    }
}
