using System.Collections.Concurrent;
using P2PSearch.Core.Configuration;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Observation;
using P2PSearch.Core.Strategies;
using P2PSearch.Core.Validation;

namespace P2PSearch.Core.Network;

public sealed record NodeSnapshot(
    string NodeId,
    IReadOnlyList<string> Resources,
    IReadOnlyList<string> Neighbors,
    bool IsOnline);

public sealed class PeerNetwork : IDisposable
{
    private readonly Dictionary<string, PeerNode> nodes = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<Guid, SearchSession> activeSessions = new();
    private int disposedFlag;

    public PeerNetwork(
        NetworkTopologyConfig topology,
        TopologyValidator? validator = null,
        ISearchStrategyFactory? strategyFactory = null)
    {
        Topology = topology ?? throw new ArgumentNullException(nameof(topology));
        TopologyValidator effectiveValidator = validator ?? new TopologyValidator();
        ValidationResult validation = effectiveValidator.Validate(topology);
        if (!validation.IsValid)
        {
            throw new InvalidOperationException(
                $"Invalid network topology:{Environment.NewLine}{string.Join(Environment.NewLine, validation.Errors)}");
        }

        ISearchStrategyFactory effectiveStrategyFactory = strategyFactory ?? new SearchStrategyFactory();
        BuildAndWireNodes(topology, effectiveStrategyFactory);
        StartAllNodes();
    }

    public NetworkTopologyConfig Topology { get; }

    public IReadOnlyList<NodeSnapshot> GetNodeSnapshots()
    {
        return nodes.Values
            .OrderBy(node => node.NodeId, StringComparer.Ordinal)
            .Select(node => new NodeSnapshot(
                node.NodeId,
                node.Resources.OrderBy(resource => resource, StringComparer.Ordinal).ToArray(),
                node.NeighborIds.OrderBy(neighbor => neighbor, StringComparer.Ordinal).ToArray(),
                node.IsOnline))
            .ToArray();
    }

    public bool SetNodeOnline(string nodeId, bool online)
    {
        if (!nodes.TryGetValue(nodeId, out PeerNode? node))
        {
            return false;
        }

        node.SetOnline(online);
        return true;
    }

    public async Task<SearchResult> ExecuteSearchAsync(
        SearchRequest request,
        ISearchEventObserver? observer = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref disposedFlag) == 1, this);

        if (request.TimeToLive < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "TTL cannot be negative.");
        }

        if (!nodes.TryGetValue(request.OriginNodeId, out PeerNode? originNode))
        {
            throw new KeyNotFoundException($"Origin node '{request.OriginNodeId}' was not found in the network.");
        }

        if (!originNode.IsOnline)
        {
            throw new InvalidOperationException($"Origin node '{request.OriginNodeId}' is currently offline.");
        }

        Guid searchId = Guid.NewGuid();
        var session = new SearchSession(searchId, request, observer);
        activeSessions[searchId] = session;

        using CancellationTokenRegistration registration =
            cancellationToken.Register(() => session.Cancel(cancellationToken));

        try
        {
            session.RegisterInFlightMessage();
            var initiationMessage = new NetworkMessage(
                searchId,
                MessageKind.SearchInitiation,
                request.OriginNodeId,
                request.OriginNodeId,
                request.OriginNodeId,
                request.ResourceId,
                request.TimeToLive,
                request.Algorithm);

            if (!originNode.TryDeliver(initiationMessage))
            {
                session.CompleteOneMessage();
                throw new InvalidOperationException(
                    $"Failed to deliver search initiation to node '{request.OriginNodeId}'.");
            }

            return await session.CompletionTask.ConfigureAwait(false);
        }
        finally
        {
            activeSessions.TryRemove(searchId, out _);
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposedFlag, 1) != 0)
        {
            return;
        }

        foreach (SearchSession session in activeSessions.Values)
        {
            session.Cancel(CancellationToken.None);
        }

        activeSessions.Clear();

        foreach (PeerNode node in nodes.Values)
        {
            node.Dispose();
        }
    }

    private void BuildAndWireNodes(NetworkTopologyConfig topology, ISearchStrategyFactory strategyFactory)
    {
        foreach (KeyValuePair<string, IReadOnlyList<string>> entry in topology.Resources)
        {
            var peerNode = new PeerNode(entry.Key, entry.Value, LookupSession, strategyFactory);
            nodes[entry.Key] = peerNode;
        }

        foreach (EdgeDefinition edge in topology.Edges)
        {
            PeerNode source = nodes[edge.SourceNodeId];
            PeerNode target = nodes[edge.TargetNodeId];
            source.AddNeighbor(target);
            target.AddNeighbor(source);
        }
    }

    private void StartAllNodes()
    {
        foreach (PeerNode node in nodes.Values)
        {
            node.Start();
        }
    }

    private SearchSession? LookupSession(Guid searchId)
    {
        activeSessions.TryGetValue(searchId, out SearchSession? session);
        return session;
    }
}
