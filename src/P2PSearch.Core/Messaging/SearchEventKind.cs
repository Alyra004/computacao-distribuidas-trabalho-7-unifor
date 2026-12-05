namespace P2PSearch.Core.Messaging;

public enum SearchEventKind
{
    SearchStarted,
    MessageSent,
    MessageReceived,
    MessageDroppedDuplicate,
    MessageDroppedTtlExpired,
    MessageDroppedNodeOffline,
    ResourceLocated,
    ReplySent,
    ReplyArrivedAtOrigin,
    SearchCompleted
}
