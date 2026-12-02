using System;

public enum ModeledWarmStage { Idle, Warming, Ready, Prolonged, Cooling }
public enum ModeledWarmExposure { Short, Controlled, Prolonged }
public enum ModeledWarmStopMethod { VesselLift, HeaterRemoved }

/// <summary>Tracks a game-modeled warm bath independently of room input and presentation.</summary>
public sealed class ModeledWarmCycle
{
    private float readyAfterSeconds;
    private float prolongedAfterSeconds;
    private float cooldownSeconds;

    public ModeledWarmStage Stage { get; private set; }
    public float ElapsedSeconds { get; private set; }
    public bool IsCooling => Stage == ModeledWarmStage.Cooling;
    public float CoolingRemainingSeconds { get; private set; }

    public void Begin(float readyAfterSeconds, float prolongedAfterSeconds, float cooldownSeconds)
    {
        if (!IsPositiveFinite(readyAfterSeconds))
            throw new ArgumentOutOfRangeException(nameof(readyAfterSeconds));
        if (!IsPositiveFinite(prolongedAfterSeconds) || prolongedAfterSeconds <= readyAfterSeconds)
            throw new ArgumentOutOfRangeException(nameof(prolongedAfterSeconds));
        if (!IsPositiveFinite(cooldownSeconds))
            throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));

        this.readyAfterSeconds = readyAfterSeconds;
        this.prolongedAfterSeconds = prolongedAfterSeconds;
        this.cooldownSeconds = cooldownSeconds;
        ElapsedSeconds = 0f;
        CoolingRemainingSeconds = 0f;
        Stage = ModeledWarmStage.Warming;
    }

    public void Tick(float seconds)
    {
        if (!IsPositiveFinite(seconds) || Stage == ModeledWarmStage.Idle)
            return;

        if (IsCooling)
        {
            var advance = Math.Min(seconds, CoolingRemainingSeconds);
            ElapsedSeconds += advance;
            CoolingRemainingSeconds = Math.Max(0f, CoolingRemainingSeconds - advance);
            return;
        }

        ElapsedSeconds += seconds;
        Stage = ElapsedSeconds >= prolongedAfterSeconds ? ModeledWarmStage.Prolonged :
            ElapsedSeconds >= readyAfterSeconds ? ModeledWarmStage.Ready : ModeledWarmStage.Warming;
    }

    public bool TryLift(out ModeledWarmExposure exposure)
    {
        exposure = default;
        if (Stage == ModeledWarmStage.Idle)
            return false;

        exposure = CurrentExposure();
        Stage = ModeledWarmStage.Idle;
        CoolingRemainingSeconds = 0f;
        return true;
    }

    public bool TryRemoveHeater()
    {
        if (Stage == ModeledWarmStage.Idle || IsCooling)
            return false;

        Stage = ModeledWarmStage.Cooling;
        CoolingRemainingSeconds = cooldownSeconds;
        return true;
    }

    public bool TryFinishCooling(out ModeledWarmExposure exposure)
    {
        exposure = default;
        if (!IsCooling || CoolingRemainingSeconds > 0f)
            return false;

        exposure = CurrentExposure();
        Stage = ModeledWarmStage.Idle;
        return true;
    }

    public void Reset()
    {
        Stage = ModeledWarmStage.Idle;
        ElapsedSeconds = 0f;
        CoolingRemainingSeconds = 0f;
    }

    private ModeledWarmExposure CurrentExposure()
    {
        if (ElapsedSeconds >= prolongedAfterSeconds)
            return ModeledWarmExposure.Prolonged;
        return ElapsedSeconds >= readyAfterSeconds ?
            ModeledWarmExposure.Controlled : ModeledWarmExposure.Short;
    }

    private static bool IsPositiveFinite(float value)
    {
        return value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
