using P2PSearch.Core.Configuration;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Network;

namespace P2PSearch.Core.Benchmarking;

public sealed class BenchmarkRunner
{
    private readonly TopologyParserFactory parserFactory;

    public BenchmarkRunner()
        : this(new TopologyParserFactory())
    {
    }

    public BenchmarkRunner(TopologyParserFactory parserFactory)
    {
        this.parserFactory = parserFactory ?? throw new ArgumentNullException(nameof(parserFactory));
    }

    public async Task<IReadOnlyList<BenchmarkEntry>> RunScenariosAsync(
        IEnumerable<BenchmarkScenario> scenarios,
        CancellationToken cancellationToken = default)
    {
        var entries = new List<BenchmarkEntry>();

        foreach (BenchmarkScenario scenario in scenarios)
        {
            NetworkTopologyConfig config = parserFactory.ParseFromFile(scenario.TopologyPath);
            using var network = new PeerNetwork(config);

            AlgorithmBenchmarkStats floodingStats = await RunAlgorithmTrialsAsync(
                network,
                scenario.OriginNodeId,
                scenario.ResourceId,
                scenario.TimeToLive,
                SearchAlgorithmType.Flooding,
                trials: 1,
                cancellationToken).ConfigureAwait(false);

            AlgorithmBenchmarkStats randomWalkStats = await RunAlgorithmTrialsAsync(
                network,
                scenario.OriginNodeId,
                scenario.ResourceId,
                scenario.TimeToLive,
                SearchAlgorithmType.RandomWalk,
                Math.Max(1, scenario.RandomWalkTrials),
                cancellationToken).ConfigureAwait(false);

            entries.Add(new BenchmarkEntry(
                scenario.TopologyName,
                config.NumNodes,
                config.MinNeighbors,
                config.MaxNeighbors,
                scenario.OriginNodeId,
                scenario.ResourceId,
                scenario.TimeToLive,
                floodingStats,
                randomWalkStats));
        }

        return entries;
    }

    public static async Task<AlgorithmBenchmarkStats> RunAlgorithmTrialsAsync(
        PeerNetwork network,
        string originNodeId,
        string resourceId,
        int timeToLive,
        SearchAlgorithmType algorithm,
        int trials,
        CancellationToken cancellationToken = default)
    {
        var results = new List<SearchResult>(trials);

        for (int trial = 0; trial < trials; trial++)
        {
            var request = new SearchRequest(originNodeId, resourceId, timeToLive, algorithm, HopDelayMs: 0);
            SearchResult result = await network.ExecuteSearchAsync(request, observer: null, cancellationToken)
                .ConfigureAwait(false);
            results.Add(result);
        }

        return SummarizeTrials(results);
    }

    private static AlgorithmBenchmarkStats SummarizeTrials(IReadOnlyList<SearchResult> results)
    {
        int trials = results.Count;
        int successCount = results.Count(result => result.Found);
        double successRate = trials == 0 ? 0 : Math.Round((double)successCount / trials * 100.0, 2);

        int[] messages = results.Select(result => result.TotalMessagesExchanged).ToArray();
        int[] involved = results.Select(result => result.TotalNodesInvolved).ToArray();

        return new AlgorithmBenchmarkStats(
            trials,
            successCount,
            successRate,
            Math.Round(messages.Average(), 2),
            messages.Min(),
            messages.Max(),
            Math.Round(involved.Average(), 2),
            involved.Min(),
            involved.Max(),
            messages);
    }
}
