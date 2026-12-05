using System.Diagnostics;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Observation;

namespace P2PSearch.Core.Network;

public sealed class SearchSession
{
    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly SearchMetricsCollector metricsCollector = new();
    private readonly ISearchEventObserver observer;
    private readonly TaskCompletionSource<SearchResult> completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private long sequenceCounter;
    private int inFlightMessages;
    private int completedFlag;

    public SearchSession(Guid searchId, SearchRequest request, ISearchEventObserver? externalObserver = null)
    {
        SearchId = searchId;
        Request = request;
        observer = externalObserver is null
            ? metricsCollector
            : new CompositeSearchEventObserver(metricsCollector, externalObserver);
    }

    public Guid SearchId { get; }
    public SearchRequest Request { get; }
    public int HopDelayMs => Request.HopDelayMs;
    public bool IsCompleted => Volatile.Read(ref completedFlag) == 1;
    public Task<SearchResult> CompletionTask => completion.Task;

    public void RegisterInFlightMessage()
    {
        Interlocked.Increment(ref inFlightMessages);
    }

    public void CompleteOneMessage()
    {
        if (Interlocked.Decrement(ref inFlightMessages) == 0)
        {
            FinishNotFound();
        }
    }

    public void Emit(
        SearchEventKind kind,
        string fromNodeId,
        string toNodeId,
        int remainingTtl,
        string? foundAtNodeId = null)
    {
        if (kind != SearchEventKind.SearchCompleted && IsCompleted)
        {
            return;
        }

        long sequence = Interlocked.Increment(ref sequenceCounter);
        double elapsedMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 3);
        var searchEvent = new SearchEvent(
            sequence,
            elapsedMs,
            SearchId,
            kind,
            fromNodeId,
            toNodeId,
            Request.ResourceId,
            remainingTtl,
            foundAtNodeId);

        observer.OnEvent(searchEvent);
    }

    public void FinishFound(string foundAtNodeId)
    {
        if (Interlocked.CompareExchange(ref completedFlag, 1, 0) != 0)
        {
            return;
        }

        EmitCompletionEvent(foundAtNodeId, Request.TimeToLive);
        completion.TrySetResult(BuildResult(found: true, foundAtNodeId));
    }

    public void FinishNotFound()
    {
        if (Interlocked.CompareExchange(ref completedFlag, 1, 0) != 0)
        {
            return;
        }

        EmitCompletionEvent(foundAtNodeId: null, remainingTtl: 0);
        completion.TrySetResult(BuildResult(found: false, foundAtNodeId: null));
    }

    public void Cancel(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref completedFlag, 1, 0) != 0)
        {
            return;
        }

        completion.TrySetCanceled(cancellationToken);
    }

    private void EmitCompletionEvent(string? foundAtNodeId, int remainingTtl)
    {
        long sequence = Interlocked.Increment(ref sequenceCounter);
        double elapsedMs = Math.Round(stopwatch.Elapsed.TotalMilliseconds, 3);
        var completionEvent = new SearchEvent(
            sequence,
            elapsedMs,
            SearchId,
            SearchEventKind.SearchCompleted,
            foundAtNodeId ?? Request.OriginNodeId,
            Request.OriginNodeId,
            Request.ResourceId,
            remainingTtl,
            foundAtNodeId);

        observer.OnEvent(completionEvent);
    }

    private SearchResult BuildResult(bool found, string? foundAtNodeId)
    {
        stopwatch.Stop();
        SearchMetricsSnapshot snapshot = metricsCollector.CaptureSnapshot();

        return new SearchResult(
            SearchId,
            Request.OriginNodeId,
            Request.ResourceId,
            Request.Algorithm,
            Request.TimeToLive,
            found,
            foundAtNodeId,
            snapshot.TotalMessagesExchanged,
            snapshot.InvolvedNodes.Count,
            snapshot.InvolvedNodes,
            Math.Round(stopwatch.Elapsed.TotalMilliseconds, 3),
            snapshot.Events);
    }
}
