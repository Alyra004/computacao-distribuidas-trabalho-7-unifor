namespace P2PSearch.Core.Messaging;

public sealed record SearchEvent(
    long SequenceNumber,
    double ElapsedMs,
    Guid SearchId,
    SearchEventKind Kind,
    string FromNodeId,
    string ToNodeId,
    string ResourceId,
    int RemainingTtl,
    string? FoundAtNodeId = null);
