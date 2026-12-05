namespace P2PSearch.Core.Benchmarking;

public sealed record BenchmarkEntry(
    string TopologyName,
    int NumNodes,
    int MinNeighbors,
    int MaxNeighbors,
    string OriginNodeId,
    string ResourceId,
    int TimeToLive,
    AlgorithmBenchmarkStats Flooding,
    AlgorithmBenchmarkStats RandomWalk);
