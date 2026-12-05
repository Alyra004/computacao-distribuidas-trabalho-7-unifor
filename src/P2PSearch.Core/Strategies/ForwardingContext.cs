namespace P2PSearch.Core.Strategies;

public sealed record ForwardingContext(
    string CurrentNodeId,
    string OriginNodeId,
    string SenderNodeId,
    IReadOnlyList<string> NeighborIds);
