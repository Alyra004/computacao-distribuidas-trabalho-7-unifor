namespace P2PSearch.Core.Configuration;

public sealed record NetworkTopologyConfig(
    int NumNodes,
    int MinNeighbors,
    int MaxNeighbors,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Resources,
    IReadOnlyList<EdgeDefinition> Edges);
