using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Network;

public sealed record SearchRequest(
    string OriginNodeId,
    string ResourceId,
    int TimeToLive,
    SearchAlgorithmType Algorithm,
    int HopDelayMs = 0);
