using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public class PurificationFractionMapTests
{
    [Test]
    public void TwoOutputsToOneJarMergeComponentsAndLeaveUnusedJarEmpty()
    {
        var result = Evaluate(PurificationWash.Bicarbonate, PurificationWash.Hydroxide,
            PurificationPortId.BenzoateJarIn, PurificationPortId.BenzoateJarIn,
            PurificationPortId.MethylbenzeneJarIn);

        var combined = Fraction(result, PurificationPortId.BenzoateJarIn);
        Assert.That(Components(combined),
            Is.EqualTo(PurificationComponent.Benzoate | PurificationComponent.Phenoxide));
        Assert.That(IsEmpty(combined), Is.False);
        Assert.That(Streams(combined).Count, Is.EqualTo(2));

        var unused = Fraction(result, PurificationPortId.PhenoxideJarIn);
        Assert.That(Components(unused), Is.EqualTo(PurificationComponent.None));
        Assert.That(IsEmpty(unused), Is.True);
        Assert.That(Streams(unused).Count, Is.Zero);

        var organic = Fraction(result, PurificationPortId.MethylbenzeneJarIn);
        Assert.That(Components(organic), Is.EqualTo(PurificationComponent.Methylbenzene));
        Assert.That(Streams(organic).Count, Is.EqualTo(1));
    }

    [Test]
    public void StreamWithNoTrackedCompoundLeavesReceiverEmpty()
    {
        var result = Evaluate(PurificationWash.Bicarbonate, PurificationWash.Bicarbonate,
            PurificationPortId.BenzoateJarIn, PurificationPortId.PhenoxideJarIn,
            PurificationPortId.MethylbenzeneJarIn);

        var secondJar = Fraction(result, PurificationPortId.PhenoxideJarIn);
        Assert.That(Streams(secondJar).Count, Is.EqualTo(1));
        Assert.That(Components(secondJar), Is.EqualTo(PurificationComponent.None));
        Assert.That(IsEmpty(secondJar), Is.True);
    }

    [Test]
    public void SharedJarPreservesThePhasesOfEachArrivingStream()
    {
        var result = new PurificationChainResult(false, PurificationOutcome.WrongFractionLabels,
            new[]
            {
                new PurificationStream(PurificationPortId.Extraction1AqueousOut,
                    PurificationPortId.BenzoateJarIn, PurificationPhase.Aqueous,
                    PurificationComponent.Benzoate),
                new PurificationStream(PurificationPortId.Extraction2OrganicOut,
                    PurificationPortId.BenzoateJarIn, PurificationPhase.Organic,
                    PurificationComponent.Methylbenzene)
            },
            new PurificationStep[0], "Mixed collection.");

        var streams = Streams(Fraction(result, PurificationPortId.BenzoateJarIn));
        Assert.That(streams.Count, Is.EqualTo(2));
        Assert.That(((PurificationStream)streams[0]).Phase, Is.EqualTo(PurificationPhase.Aqueous));
        Assert.That(((PurificationStream)streams[1]).Phase, Is.EqualTo(PurificationPhase.Organic));
    }

    private static PurificationChainResult Evaluate(PurificationWash first, PurificationWash second,
        PurificationPortId firstJar, PurificationPortId secondJar, PurificationPortId thirdJar)
    {
        var route = new PurificationChainRoute(PurificationChainStage.Extraction);
        route.SetWash(1, first);
        route.SetWash(2, second);
        Assert.That(route.TryConnect(PurificationPortId.Extraction1AqueousOut, firstJar, out var one),
            Is.True, one);
        Assert.That(route.TryConnect(PurificationPortId.Extraction2AqueousOut, secondJar, out var two),
            Is.True, two);
        Assert.That(route.TryConnect(PurificationPortId.Extraction2OrganicOut, thirdJar, out var three),
            Is.True, three);
        return PurificationChainEvaluator.Evaluate(route);
    }

    private static object Fraction(PurificationChainResult result, PurificationPortId destination)
    {
        Type map = null;
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            map = assembly.GetType("PurificationFractionMap");
            if (map != null) break;
        }
        Assert.That(map, Is.Not.Null, "The receiver map has not been implemented.");
        var method = map.GetMethod("ForDestination", BindingFlags.Public | BindingFlags.Static);
        Assert.That(method, Is.Not.Null, "The receiver map must expose ForDestination.");
        return method.Invoke(null, new object[] { result, destination });
    }

    private static PurificationComponent Components(object fraction)
    {
        return (PurificationComponent)Property(fraction, "Components");
    }

    private static bool IsEmpty(object fraction)
    {
        return (bool)Property(fraction, "IsEmpty");
    }

    private static IList Streams(object fraction)
    {
        return (IList)Property(fraction, "Streams");
    }

    private static object Property(object fraction, string name)
    {
        var property = fraction.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
        Assert.That(property, Is.Not.Null, "The fraction must expose " + name + ".");
        return property.GetValue(fraction, null);
    }
}
