using System;
using System.Collections.Generic;

public sealed class PurificationFraction
{
    public PurificationPortId Destination { get; }
    public PurificationComponent Components { get; }
    public IReadOnlyList<PurificationStream> Streams { get; }
    public bool IsEmpty => Components == PurificationComponent.None;

    public PurificationFraction(PurificationPortId destination,
        PurificationComponent components, IReadOnlyList<PurificationStream> streams)
    {
        Destination = destination;
        Components = components;
        Streams = new List<PurificationStream>(streams).AsReadOnly();
    }
}

public static class PurificationFractionMap
{
    public static PurificationFraction ForDestination(PurificationChainResult result,
        PurificationPortId destination)
    {
        if (result == null) throw new ArgumentNullException(nameof(result));
        var arriving = new List<PurificationStream>();
        PurificationComponent combined = PurificationComponent.None;
        foreach (PurificationStream stream in result.Streams)
        {
            if (stream.Destination != destination) continue;
            arriving.Add(stream);
            combined |= stream.Components;
        }
        return new PurificationFraction(destination, combined, arriving);
    }
}
