using System.Collections.Concurrent;
using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Observation;

public sealed class SearchMetricsCollector : ISearchEventObserver
{
    private int totalMessagesExchanged;
    private readonly ConcurrentDictionary<string, byte> involvedNodes = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<SearchEvent> events = new();

    public void OnEvent(SearchEvent searchEvent)
    {
        events.Enqueue(searchEvent);

        if (searchEvent.Kind is SearchEventKind.MessageSent or SearchEventKind.ReplySent)
        {
            Interlocked.Increment(ref totalMessagesExchanged);
        }

        if (IsNodeParticipationEvent(searchEvent.Kind))
        {
            RecordNode(searchEvent.FromNodeId);
            RecordNode(searchEvent.ToNodeId);
        }
    }

    public SearchMetricsSnapshot CaptureSnapshot()
    {
        string[] orderedNodes = involvedNodes.Keys
            .OrderBy(nodeId => nodeId, StringComparer.Ordinal)
            .ToArray();

        SearchEvent[] orderedEvents = events
            .OrderBy(item => item.SequenceNumber)
            .ToArray();

        return new SearchMetricsSnapshot(
            Volatile.Read(ref totalMessagesExchanged),
            orderedNodes,
            orderedEvents);
    }

    private void RecordNode(string nodeId)
    {
        if (!string.IsNullOrWhiteSpace(nodeId))
        {
            involvedNodes.TryAdd(nodeId, 0);
        }
    }

    private static bool IsNodeParticipationEvent(SearchEventKind kind)
    {
        return kind is SearchEventKind.SearchStarted
            or SearchEventKind.MessageSent
            or SearchEventKind.MessageReceived
            or SearchEventKind.ResourceLocated
            or SearchEventKind.ReplySent
            or SearchEventKind.ReplyArrivedAtOrigin;
    }
}

public sealed record SearchMetricsSnapshot(
    int TotalMessagesExchanged,
    IReadOnlyList<string> InvolvedNodes,
    IReadOnlyList<SearchEvent> Events);
