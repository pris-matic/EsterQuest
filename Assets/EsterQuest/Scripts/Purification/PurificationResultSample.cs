public sealed class PurificationResultSample
{
    public PurificationBenchController2D Bench { get; }
    public int RunVersion { get; }
    public PurificationChainResult Result { get; }
    public bool IsCurrent => Bench != null && Bench.RunVersion == RunVersion &&
        Bench.CurrentSample == this && !Bench.IsCompleted;

    public PurificationResultSample(PurificationBenchController2D bench, int version,
        PurificationChainResult result)
    { Bench = bench; RunVersion = version; Result = result; }
}
