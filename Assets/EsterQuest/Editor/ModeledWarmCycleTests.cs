using System;
using NUnit.Framework;

public sealed class ModeledWarmCycleTests
{
    [Test]
    public void IdleCycleCannotProduceAnExposure()
    {
        var cycle = new ModeledWarmCycle();

        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(cycle.ElapsedSeconds, Is.Zero);
        Assert.That(cycle.IsCooling, Is.False);
        Assert.That(cycle.CoolingRemainingSeconds, Is.Zero);
        Assert.That(cycle.TryLift(out _), Is.False);
        Assert.That(cycle.TryRemoveHeater(), Is.False);
        Assert.That(cycle.TryFinishCooling(out _), Is.False);
    }

    [TestCase(5.99f, ModeledWarmStage.Warming, ModeledWarmExposure.Short)]
    [TestCase(6f, ModeledWarmStage.Ready, ModeledWarmExposure.Controlled)]
    [TestCase(17.99f, ModeledWarmStage.Ready, ModeledWarmExposure.Controlled)]
    [TestCase(18f, ModeledWarmStage.Prolonged, ModeledWarmExposure.Prolonged)]
    public void VesselLiftFinishesImmediatelyAtExposureBoundaries(
        float seconds, ModeledWarmStage expectedStage, ModeledWarmExposure expectedExposure)
    {
        var cycle = NewCycle();
        cycle.Tick(seconds);

        Assert.That(cycle.Stage, Is.EqualTo(expectedStage));
        Assert.That(cycle.TryLift(out var exposure), Is.True);
        Assert.That(exposure, Is.EqualTo(expectedExposure));
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(cycle.IsCooling, Is.False);
        Assert.That(cycle.ElapsedSeconds, Is.EqualTo(seconds).Within(0.0001f));
    }

    [Test]
    public void HeaterRemovalWaitsForCooldownBeforeProducingExposure()
    {
        var cycle = NewCycle();
        cycle.Tick(6f);

        Assert.That(cycle.TryRemoveHeater(), Is.True);
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Cooling));
        Assert.That(cycle.IsCooling, Is.True);
        Assert.That(cycle.CoolingRemainingSeconds, Is.EqualTo(2f));
        Assert.That(cycle.TryFinishCooling(out _), Is.False);

        cycle.Tick(1.99f);
        Assert.That(cycle.CoolingRemainingSeconds, Is.EqualTo(0.01f).Within(0.0001f));
        Assert.That(cycle.TryFinishCooling(out _), Is.False);

        cycle.Tick(0.01f);
        Assert.That(cycle.CoolingRemainingSeconds, Is.Zero.Within(0.0001f));
        Assert.That(cycle.TryFinishCooling(out var exposure), Is.True);
        Assert.That(exposure, Is.EqualTo(ModeledWarmExposure.Controlled));
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
    }

    [TestCase(5.99f, ModeledWarmExposure.Controlled)]
    [TestCase(17.99f, ModeledWarmExposure.Prolonged)]
    public void ExposureContinuesAcrossBoundaryWhileBathCools(
        float beforeRemoval, ModeledWarmExposure expectedExposure)
    {
        var cycle = NewCycle();
        cycle.Tick(beforeRemoval);
        Assert.That(cycle.TryRemoveHeater(), Is.True);

        cycle.Tick(2f);

        Assert.That(cycle.ElapsedSeconds, Is.EqualTo(beforeRemoval + 2f).Within(0.0001f));
        Assert.That(cycle.TryFinishCooling(out var exposure), Is.True);
        Assert.That(exposure, Is.EqualTo(expectedExposure));
    }

    [Test]
    public void LargeTickStopsExposureAtCooldownEnd()
    {
        var cycle = NewCycle();
        cycle.Tick(5f);
        Assert.That(cycle.TryRemoveHeater(), Is.True);

        cycle.Tick(100f);

        Assert.That(cycle.ElapsedSeconds, Is.EqualTo(7f));
        Assert.That(cycle.CoolingRemainingSeconds, Is.Zero);
        Assert.That(cycle.TryFinishCooling(out var exposure), Is.True);
        Assert.That(exposure, Is.EqualTo(ModeledWarmExposure.Controlled));
    }

    [Test]
    public void VesselLiftDuringCoolingFinishesWithoutWaiting()
    {
        var cycle = NewCycle();
        cycle.Tick(17.99f);
        Assert.That(cycle.TryRemoveHeater(), Is.True);
        cycle.Tick(0.01f);

        Assert.That(cycle.TryLift(out var exposure), Is.True);
        Assert.That(exposure, Is.EqualTo(ModeledWarmExposure.Prolonged));
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(cycle.TryFinishCooling(out _), Is.False);
    }

    [Test]
    public void CompletionCannotProduceDuplicateExposure()
    {
        var cycle = NewCycle();
        Assert.That(cycle.TryLift(out _), Is.True);

        Assert.That(cycle.TryLift(out _), Is.False);
        Assert.That(cycle.TryRemoveHeater(), Is.False);
        Assert.That(cycle.TryFinishCooling(out _), Is.False);

        cycle.Begin(6f, 18f, 2f);
        Assert.That(cycle.TryRemoveHeater(), Is.True);
        Assert.That(cycle.TryRemoveHeater(), Is.False);
        cycle.Tick(2f);
        Assert.That(cycle.TryFinishCooling(out _), Is.True);
        Assert.That(cycle.TryFinishCooling(out _), Is.False);
        Assert.That(cycle.TryLift(out _), Is.False);
    }

    [Test]
    public void ResetCancelsCoolingAndAllowsFreshRun()
    {
        var cycle = NewCycle();
        cycle.Tick(8f);
        Assert.That(cycle.TryRemoveHeater(), Is.True);
        cycle.Tick(1f);

        cycle.Reset();

        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
        Assert.That(cycle.ElapsedSeconds, Is.Zero);
        Assert.That(cycle.CoolingRemainingSeconds, Is.Zero);
        Assert.That(cycle.TryLift(out _), Is.False);
        Assert.That(cycle.TryFinishCooling(out _), Is.False);

        cycle.Begin(6f, 18f, 2f);
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Warming));
        Assert.That(cycle.ElapsedSeconds, Is.Zero);
    }

    [Test]
    public void InvalidTicksDoNotAdvanceWarmingOrCooling()
    {
        var cycle = NewCycle();
        cycle.Tick(5f);
        TickInvalidValues(cycle);
        Assert.That(cycle.ElapsedSeconds, Is.EqualTo(5f));
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Warming));

        Assert.That(cycle.TryRemoveHeater(), Is.True);
        TickInvalidValues(cycle);
        Assert.That(cycle.ElapsedSeconds, Is.EqualTo(5f));
        Assert.That(cycle.CoolingRemainingSeconds, Is.EqualTo(2f));
    }

    [TestCase(0f, 18f, 2f)]
    [TestCase(-1f, 18f, 2f)]
    [TestCase(6f, 6f, 2f)]
    [TestCase(6f, 5f, 2f)]
    [TestCase(6f, 18f, 0f)]
    [TestCase(6f, 18f, -1f)]
    [TestCase(float.NaN, 18f, 2f)]
    [TestCase(float.PositiveInfinity, 18f, 2f)]
    [TestCase(6f, float.NaN, 2f)]
    [TestCase(6f, float.PositiveInfinity, 2f)]
    [TestCase(6f, 18f, float.NaN)]
    [TestCase(6f, 18f, float.PositiveInfinity)]
    public void BeginRejectsInvalidThresholds(float ready, float prolonged, float cooldown)
    {
        var cycle = new ModeledWarmCycle();

        Assert.Throws<ArgumentOutOfRangeException>(() => cycle.Begin(ready, prolonged, cooldown));
        Assert.That(cycle.Stage, Is.EqualTo(ModeledWarmStage.Idle));
    }

    private static ModeledWarmCycle NewCycle()
    {
        var cycle = new ModeledWarmCycle();
        cycle.Begin(6f, 18f, 2f);
        return cycle;
    }

    private static void TickInvalidValues(ModeledWarmCycle cycle)
    {
        cycle.Tick(0f);
        cycle.Tick(-1f);
        cycle.Tick(float.NaN);
        cycle.Tick(float.PositiveInfinity);
        cycle.Tick(float.NegativeInfinity);
    }
}
