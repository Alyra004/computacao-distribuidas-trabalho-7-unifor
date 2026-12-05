using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Network;

public sealed record SearchResult(
    Guid SearchId,
    string OriginNodeId,
    string ResourceId,
    SearchAlgorithmType Algorithm,
    int TimeToLive,
    bool Found,
    string? FoundAtNodeId,
    int TotalMessagesExchanged,
    int TotalNodesInvolved,
    IReadOnlyList<string> InvolvedNodes,
    double ElapsedMs,
    IReadOnlyList<SearchEvent> Events);
