using P2PSearch.Core.Configuration;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Network;
using P2PSearch.Core.Strategies;
using Xunit;

namespace P2PSearch.Tests;

public sealed class SearchAlgorithmTests
{
    [Fact]
    public async Task ExecuteSearch_OriginOwnsResource_ReturnsZeroMessagesAndOneNode()
    {
        using var network = new PeerNetwork(CreateRingConfig(4));

        SearchResult result = await network.ExecuteSearchAsync(
            new SearchRequest("n1", "r1", TimeToLive: 3, SearchAlgorithmType.Flooding));

        Assert.True(result.Found);
        Assert.Equal("n1", result.FoundAtNodeId);
        Assert.Equal(0, result.TotalMessagesExchanged);
        Assert.Equal(1, result.TotalNodesInvolved);
    }

    [Fact]
    public async Task ExecuteSearch_FloodingReachable_FindsResourceAndRepliesHopByHop()
    {
        using var network = new PeerNetwork(CreateRingConfig(6));

        SearchResult result = await network.ExecuteSearchAsync(
            new SearchRequest("n1", "r4", TimeToLive: 4, SearchAlgorithmType.Flooding));

        Assert.True(result.Found);
        Assert.Equal("n4", result.FoundAtNodeId);
        Assert.True(result.TotalMessagesExchanged >= 6);
        Assert.Contains(result.Events, evt => evt.Kind == SearchEventKind.ReplyArrivedAtOrigin);
    }

    [Fact]
    public async Task ExecuteSearch_FloodingInsufficientTtl_ReturnsNotFound()
    {
        using var network = new PeerNetwork(CreateRingConfig(6));

        SearchResult result = await network.ExecuteSearchAsync(
            new SearchRequest("n1", "r4", TimeToLive: 1, SearchAlgorithmType.Flooding));

        Assert.False(result.Found);
        Assert.Null(result.FoundAtNodeId);
    }

    [Fact]
    public async Task ExecuteSearch_FloodingWithOfflineNode_RoutesAroundFailure()
    {
        using var network = new PeerNetwork(CreateRingConfig(6));
        Assert.True(network.SetNodeOnline("n2", false));

        SearchResult result = await network.ExecuteSearchAsync(
            new SearchRequest("n1", "r4", TimeToLive: 4, SearchAlgorithmType.Flooding));

        Assert.True(result.Found);
        Assert.Equal("n4", result.FoundAtNodeId);
        Assert.DoesNotContain("n2", result.InvolvedNodes);
    }

    [Fact]
    public void RandomWalkStrategy_ExcludesOriginWhenOtherNeighborsExist()
    {
        var strategy = new RandomWalkStrategy(_ => 0);
        var context = new ForwardingContext(
            CurrentNodeId: "n2",
            OriginNodeId: "n1",
            SenderNodeId: "n1",
            NeighborIds: new[] { "n1", "n3" });

        IReadOnlyList<string> nextHops = strategy.SelectNextHops(context);

        Assert.Single(nextHops);
        Assert.Equal("n3", nextHops[0]);
    }

    [Fact]
    public void RandomWalkStrategy_FallsBackToOriginWhenOnlyNeighbor()
    {
        var strategy = new RandomWalkStrategy(_ => 0);
        var context = new ForwardingContext(
            CurrentNodeId: "n2",
            OriginNodeId: "n1",
            SenderNodeId: "n1",
            NeighborIds: new[] { "n1" });

        IReadOnlyList<string> nextHops = strategy.SelectNextHops(context);

        Assert.Single(nextHops);
        Assert.Equal("n1", nextHops[0]);
    }

    [Fact]
    public async Task ExecuteSearch_RandomWalkWithOfflineNeighbor_RetriesRemainingNeighbor()
    {
        using var network = new PeerNetwork(CreateRingConfig(6));
        Assert.True(network.SetNodeOnline("n2", false));

        SearchResult result = await network.ExecuteSearchAsync(
            new SearchRequest("n1", "r5", TimeToLive: 6, SearchAlgorithmType.RandomWalk));

        Assert.True(result.Found);
        Assert.Equal("n5", result.FoundAtNodeId);
    }

    [Fact]
    public async Task ExecuteSearch_RandomWalkRepeatedRuns_DemonstratesNonDeterminism()
    {
        using var network = new PeerNetwork(CreateMesh10Config());
        var observedMessageCounts = new HashSet<int>();

        for (int trial = 0; trial < 30; trial++)
        {
            SearchResult result = await network.ExecuteSearchAsync(
                new SearchRequest("n1", "r6", TimeToLive: 10, SearchAlgorithmType.RandomWalk));
            observedMessageCounts.Add(result.TotalMessagesExchanged);
        }

        Assert.True(observedMessageCounts.Count > 1);
    }

    private static NetworkTopologyConfig CreateRingConfig(int size)
    {
        var resources = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var edges = new List<EdgeDefinition>();

        for (int i = 1; i <= size; i++)
        {
            resources[$"n{i}"] = new[] { $"r{i}" };
            int next = i == size ? 1 : i + 1;
            edges.Add(new EdgeDefinition($"n{i}", $"n{next}"));
        }

        return new NetworkTopologyConfig(size, 2, 2, resources, edges);
    }

    private static NetworkTopologyConfig CreateMesh10Config()
    {
        NetworkTopologyConfig baseRing = CreateRingConfig(10);
        var edges = baseRing.Edges.ToList();
        edges.Add(new EdgeDefinition("n1", "n4"));
        edges.Add(new EdgeDefinition("n2", "n7"));
        edges.Add(new EdgeDefinition("n3", "n8"));
        edges.Add(new EdgeDefinition("n5", "n9"));
        edges.Add(new EdgeDefinition("n6", "n10"));

        return baseRing with { MinNeighbors = 2, MaxNeighbors = 4, Edges = edges };
    }
}
