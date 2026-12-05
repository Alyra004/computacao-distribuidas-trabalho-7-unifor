namespace P2PSearch.Core.Messaging;

public sealed record NetworkMessage(
    Guid SearchId,
    MessageKind Kind,
    string OriginNodeId,
    string SenderNodeId,
    string TargetNodeId,
    string ResourceId,
    int TimeToLive,
    SearchAlgorithmType Algorithm,
    string? FoundAtNodeId = null);
