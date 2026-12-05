namespace P2PSearch.Core.Benchmarking;

public sealed record BenchmarkScenario(
    string TopologyName,
    string TopologyPath,
    string OriginNodeId,
    string ResourceId,
    int TimeToLive,
    int RandomWalkTrials = 20);
