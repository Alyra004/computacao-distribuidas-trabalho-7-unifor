using P2PSearch.Core.Benchmarking;

namespace P2PSearch.App.Web;

public sealed record LoadTopologyTextRequest(string? Name, string Content);

public sealed record ToggleNodeRequest(bool IsOnline);

public sealed record CompareAlgorithmsRequest(
    string OriginNodeId,
    string ResourceId,
    int TimeToLive,
    int Trials = 20);

public sealed record NodeStateResponse(
    string NodeId,
    IReadOnlyList<string> Resources,
    IReadOnlyList<string> Neighbors,
    bool IsOnline);

public sealed record EdgeStateResponse(string SourceNodeId, string TargetNodeId);

public sealed record TopologyStateResponse(
    string Name,
    int NumNodes,
    int MinNeighbors,
    int MaxNeighbors,
    IReadOnlyList<NodeStateResponse> Nodes,
    IReadOnlyList<EdgeStateResponse> Edges);

public sealed record ComparisonResponse(
    string OriginNodeId,
    string ResourceId,
    int TimeToLive,
    AlgorithmBenchmarkStats Flooding,
    AlgorithmBenchmarkStats RandomWalk);
