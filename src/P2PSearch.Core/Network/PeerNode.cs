using System.Threading.Channels;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Strategies;

namespace P2PSearch.Core.Network;

public sealed class PeerNode : INodeMailbox, IDisposable
{
    private const int MaxTrackedSearches = 2000;

    private readonly HashSet<string> localResources;
    private readonly Dictionary<string, INodeMailbox> neighbors = new(StringComparer.Ordinal);
    private readonly List<string> neighborIds = new();
    private readonly Channel<NetworkMessage> inbox = Channel.CreateUnbounded<NetworkMessage>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });
    private readonly Func<Guid, SearchSession?> sessionLookup;
    private readonly ISearchStrategyFactory strategyFactory;
    private readonly CancellationTokenSource shutdownCts = new();
    private readonly Thread workerThread;

    private readonly Queue<Guid> trackedSearchOrder = new();
    private readonly HashSet<Guid> seenFloodingSearches = new();
    private readonly Dictionary<Guid, string> returnPredecessors = new();
    private readonly HashSet<Guid> forwardedReplies = new();

    private volatile bool isOnline = true;
    private int disposedFlag;

    public PeerNode(
        string nodeId,
        IEnumerable<string> resources,
        Func<Guid, SearchSession?> sessionLookup,
        ISearchStrategyFactory strategyFactory)
    {
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            throw new ArgumentException("Node identifier cannot be empty.", nameof(nodeId));
        }

        NodeId = nodeId;
        localResources = new HashSet<string>(resources, StringComparer.Ordinal);
        this.sessionLookup = sessionLookup ?? throw new ArgumentNullException(nameof(sessionLookup));
        this.strategyFactory = strategyFactory ?? throw new ArgumentNullException(nameof(strategyFactory));
        workerThread = new Thread(RunMessageLoop)
        {
            IsBackground = true,
            Name = $"PeerNode-{NodeId}"
        };
    }

    public string NodeId { get; }
    public bool IsOnline => isOnline;
    public IReadOnlyCollection<string> Resources => localResources;
    public IReadOnlyList<string> NeighborIds => neighborIds;

    public void AddNeighbor(INodeMailbox neighbor)
    {
        if (string.Equals(neighbor.NodeId, NodeId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Node '{NodeId}' cannot add itself as a neighbor.");
        }

        if (neighbors.TryAdd(neighbor.NodeId, neighbor))
        {
            neighborIds.Add(neighbor.NodeId);
        }
    }

    public void Start()
    {
        workerThread.Start();
    }

    public void SetOnline(bool online)
    {
        isOnline = online;
    }

    public bool TryDeliver(NetworkMessage message)
    {
        if (!isOnline || Volatile.Read(ref disposedFlag) == 1)
        {
            return false;
        }

        return inbox.Writer.TryWrite(message);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposedFlag, 1) != 0)
        {
            return;
        }

        isOnline = false;
        inbox.Writer.TryComplete();
        shutdownCts.Cancel();

        if (workerThread.IsAlive && Thread.CurrentThread != workerThread)
        {
            workerThread.Join(TimeSpan.FromSeconds(2));
        }

        shutdownCts.Dispose();
    }

    private void RunMessageLoop()
    {
        CancellationToken token = shutdownCts.Token;

        try
        {
            while (inbox.Reader.WaitToReadAsync(token).AsTask().GetAwaiter().GetResult())
            {
                while (inbox.Reader.TryRead(out NetworkMessage? message))
                {
                    ProcessInboxMessage(message);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void ProcessInboxMessage(NetworkMessage message)
    {
        SearchSession? session = sessionLookup(message.SearchId);
        try
        {
            if (!isOnline || session is null || session.IsCompleted)
            {
                return;
            }

            switch (message.Kind)
            {
                case MessageKind.SearchInitiation:
                    HandleSearchInitiation(session, message);
                    break;
                case MessageKind.SearchRequest:
                    HandleSearchRequest(session, message);
                    break;
                case MessageKind.ResourceFound:
                    HandleResourceFound(session, message);
                    break;
            }
        }
        finally
        {
            session?.CompleteOneMessage();
        }
    }

    private void HandleSearchInitiation(SearchSession session, NetworkMessage message)
    {
        session.Emit(SearchEventKind.SearchStarted, NodeId, NodeId, message.TimeToLive);
        TrackSearchId(message.SearchId);

        if (message.Algorithm == SearchAlgorithmType.Flooding)
        {
            seenFloodingSearches.Add(message.SearchId);
        }

        if (localResources.Contains(message.ResourceId))
        {
            session.Emit(SearchEventKind.ResourceLocated, NodeId, NodeId, message.TimeToLive, NodeId);
            session.FinishFound(NodeId);
            return;
        }

        if (message.TimeToLive <= 0)
        {
            session.Emit(SearchEventKind.MessageDroppedTtlExpired, NodeId, NodeId, 0);
            return;
        }

        ForwardSearch(session, message);
    }

    private void HandleSearchRequest(SearchSession session, NetworkMessage message)
    {
        session.Emit(SearchEventKind.MessageReceived, message.SenderNodeId, NodeId, message.TimeToLive);
        TrackSearchId(message.SearchId);

        if (message.Algorithm == SearchAlgorithmType.Flooding && !seenFloodingSearches.Add(message.SearchId))
        {
            session.Emit(SearchEventKind.MessageDroppedDuplicate, message.SenderNodeId, NodeId, message.TimeToLive);
            return;
        }

        returnPredecessors.TryAdd(message.SearchId, message.SenderNodeId);

        WaitHopDelayIfConfigured(session);
        if (session.IsCompleted || !isOnline)
        {
            return;
        }

        if (localResources.Contains(message.ResourceId))
        {
            session.Emit(SearchEventKind.ResourceLocated, NodeId, NodeId, message.TimeToLive, NodeId);
            SendResourceFoundToPredecessor(session, message.SearchId, message.OriginNodeId, message.ResourceId, message.TimeToLive, message.Algorithm, NodeId);
            return;
        }

        if (message.TimeToLive <= 0)
        {
            session.Emit(SearchEventKind.MessageDroppedTtlExpired, NodeId, NodeId, 0);
            return;
        }

        ForwardSearch(session, message);
    }

    private void HandleResourceFound(SearchSession session, NetworkMessage message)
    {
        if (string.Equals(NodeId, message.OriginNodeId, StringComparison.Ordinal))
        {
            session.Emit(
                SearchEventKind.ReplyArrivedAtOrigin,
                message.SenderNodeId,
                NodeId,
                message.TimeToLive,
                message.FoundAtNodeId);
            session.FinishFound(message.FoundAtNodeId ?? NodeId);
            return;
        }

        if (!forwardedReplies.Add(message.SearchId))
        {
            return;
        }

        WaitHopDelayIfConfigured(session);
        if (session.IsCompleted || !isOnline)
        {
            return;
        }

        SendResourceFoundToPredecessor(
            session,
            message.SearchId,
            message.OriginNodeId,
            message.ResourceId,
            message.TimeToLive,
            message.Algorithm,
            message.FoundAtNodeId ?? NodeId);
    }

    private void ForwardSearch(SearchSession session, NetworkMessage message)
    {
        ISearchForwardingStrategy strategy = strategyFactory.Create(message.Algorithm);
        int nextTtl = message.TimeToLive - 1;

        if (message.Algorithm == SearchAlgorithmType.Flooding)
        {
            ForwardViaFlooding(session, strategy, message, nextTtl);
            return;
        }

        ForwardViaRandomWalk(session, strategy, message, nextTtl);
    }

    private void ForwardViaFlooding(
        SearchSession session,
        ISearchForwardingStrategy strategy,
        NetworkMessage message,
        int nextTtl)
    {
        var context = new ForwardingContext(NodeId, message.OriginNodeId, message.SenderNodeId, neighborIds);
        IReadOnlyList<string> nextHops = strategy.SelectNextHops(context);

        foreach (string nextHopId in nextHops)
        {
            if (session.IsCompleted)
            {
                return;
            }

            if (neighbors.TryGetValue(nextHopId, out INodeMailbox? target))
            {
                var outgoing = new NetworkMessage(
                    message.SearchId,
                    MessageKind.SearchRequest,
                    message.OriginNodeId,
                    NodeId,
                    nextHopId,
                    message.ResourceId,
                    nextTtl,
                    message.Algorithm);

                TrySendToNeighbor(session, target, outgoing, SearchEventKind.MessageSent);
            }
        }
    }

    private void ForwardViaRandomWalk(
        SearchSession session,
        ISearchForwardingStrategy strategy,
        NetworkMessage message,
        int nextTtl)
    {
        var remainingNeighbors = new List<string>(neighborIds);

        while (remainingNeighbors.Count > 0 && !session.IsCompleted)
        {
            var context = new ForwardingContext(NodeId, message.OriginNodeId, message.SenderNodeId, remainingNeighbors);
            IReadOnlyList<string> selected = strategy.SelectNextHops(context);
            if (selected.Count == 0)
            {
                return;
            }

            string chosenHopId = selected[0];
            if (!neighbors.TryGetValue(chosenHopId, out INodeMailbox? target))
            {
                remainingNeighbors.Remove(chosenHopId);
                continue;
            }

            var outgoing = new NetworkMessage(
                message.SearchId,
                MessageKind.SearchRequest,
                message.OriginNodeId,
                NodeId,
                chosenHopId,
                message.ResourceId,
                nextTtl,
                message.Algorithm);

            if (TrySendToNeighbor(session, target, outgoing, SearchEventKind.MessageSent))
            {
                return;
            }

            remainingNeighbors.Remove(chosenHopId);
        }
    }

    private void SendResourceFoundToPredecessor(
        SearchSession session,
        Guid searchId,
        string originNodeId,
        string resourceId,
        int remainingTtl,
        SearchAlgorithmType algorithm,
        string foundAtNodeId)
    {
        if (!returnPredecessors.TryGetValue(searchId, out string? predecessorId) ||
            !neighbors.TryGetValue(predecessorId, out INodeMailbox? predecessor))
        {
            return;
        }

        var reply = new NetworkMessage(
            searchId,
            MessageKind.ResourceFound,
            originNodeId,
            NodeId,
            predecessorId,
            resourceId,
            remainingTtl,
            algorithm,
            foundAtNodeId);

        TrySendToNeighbor(session, predecessor, reply, SearchEventKind.ReplySent);
    }

    private bool TrySendToNeighbor(
        SearchSession session,
        INodeMailbox target,
        NetworkMessage outgoing,
        SearchEventKind sentEventKind)
    {
        if (session.IsCompleted)
        {
            return false;
        }

        session.RegisterInFlightMessage();
        if (target.TryDeliver(outgoing))
        {
            session.Emit(sentEventKind, NodeId, target.NodeId, outgoing.TimeToLive, outgoing.FoundAtNodeId);
            return true;
        }

        session.Emit(
            SearchEventKind.MessageDroppedNodeOffline,
            NodeId,
            target.NodeId,
            outgoing.TimeToLive,
            outgoing.FoundAtNodeId);
        session.CompleteOneMessage();
        return false;
    }

    private void WaitHopDelayIfConfigured(SearchSession session)
    {
        if (session.HopDelayMs <= 0)
        {
            return;
        }

        shutdownCts.Token.WaitHandle.WaitOne(session.HopDelayMs);
    }

    private void TrackSearchId(Guid searchId)
    {
        if (seenFloodingSearches.Contains(searchId) || returnPredecessors.ContainsKey(searchId))
        {
            return;
        }

        trackedSearchOrder.Enqueue(searchId);
        while (trackedSearchOrder.Count > MaxTrackedSearches)
        {
            Guid evicted = trackedSearchOrder.Dequeue();
            seenFloodingSearches.Remove(evicted);
            returnPredecessors.Remove(evicted);
            forwardedReplies.Remove(evicted);
        }
    }
}
