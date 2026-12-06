using P2PSearch.Core.Benchmarking;
using P2PSearch.Core.Configuration;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Network;
using P2PSearch.Core.Observation;

namespace P2PSearch.App.Cli;

public static class CliModeRunner
{
    public static async Task<int> RunSearchCommandAsync(string[] args)
    {
        if (args.Length < 5)
        {
            Console.Error.WriteLine(
                "Usage: cli <topologyPath> <nodeId> <resourceId> <ttl> <flooding|random_walk> [--trace] [--runs N]");
            return 1;
        }

        string topologyPath = ResolveTopologyPath(args[0]);
        string originNodeId = args[1];
        string resourceId = args[2];

        if (!int.TryParse(args[3], out int ttl) || ttl < 0)
        {
            Console.Error.WriteLine($"Invalid TTL '{args[3]}'. Must be a non-negative integer.");
            return 1;
        }

        SearchAlgorithmType algorithm = SearchAlgorithmParser.Parse(args[4]);
        bool trace = args.Contains("--trace", StringComparer.OrdinalIgnoreCase);
        int runs = ParseOptionInt(args, "--runs", defaultValue: 1);

        var parserFactory = new TopologyParserFactory();
        NetworkTopologyConfig config = parserFactory.ParseFromFile(topologyPath);
        using var network = new PeerNetwork(config);

        ISearchEventObserver? observer = trace ? new ConsoleEventLogger() : null;

        for (int run = 1; run <= runs; run++)
        {
            if (runs > 1)
            {
                Console.WriteLine($"=== Run {run}/{runs} ({SearchAlgorithmParser.ToWireName(algorithm)}) ===");
            }

            var request = new SearchRequest(originNodeId, resourceId, ttl, algorithm, HopDelayMs: 0);
            SearchResult result = await network.ExecuteSearchAsync(request, observer).ConfigureAwait(false);
            PrintSearchSummary(result);
        }

        return 0;
    }

    public static async Task<int> RunBenchmarkCommandAsync(string[] args)
    {
        string? topologiesDirectory = FindTopologiesDirectory();
        if (topologiesDirectory is null)
        {
            Console.Error.WriteLine("Could not locate the 'topologies' directory.");
            return 1;
        }

        int trials = ParseOptionInt(args, "--trials", defaultValue: 20);
        string? outputCsvPath = ParseOptionValue(args, "--output");

        var scenarios = new List<BenchmarkScenario>
        {
            new("small-12 (mid)", Path.Combine(topologiesDirectory, "small-12.json"), "n1", "r12", 4, trials),
            new("small-12 (far)", Path.Combine(topologiesDirectory, "small-12.json"), "n1", "r19", 6, trials),
            new("ring-12 (short TTL)", Path.Combine(topologiesDirectory, "ring-12.json"), "n1", "r7", 4, trials),
            new("ring-12 (full TTL)", Path.Combine(topologiesDirectory, "ring-12.json"), "n1", "r7", 12, trials),
            new("dense-16 (TTL=3)", Path.Combine(topologiesDirectory, "dense-16.json"), "n1", "r24", 3, trials),
            new("dense-16 (TTL=6)", Path.Combine(topologiesDirectory, "dense-16.json"), "n1", "r24", 6, trials),
            new("medium-24 (TTL=4)", Path.Combine(topologiesDirectory, "medium-24.json"), "n1", "r14", 4, trials),
            new("medium-24 (TTL=10)", Path.Combine(topologiesDirectory, "medium-24.json"), "n1", "r14", 10, trials),
            new("large-100 (TTL=4)", Path.Combine(topologiesDirectory, "large-100.json"), "n1", "r58", 4, trials),
            new("large-100 (TTL=12)", Path.Combine(topologiesDirectory, "large-100.json"), "n1", "r58", 12, trials)
        };

        var runner = new BenchmarkRunner();
        IReadOnlyList<BenchmarkEntry> entries = await runner.RunScenariosAsync(scenarios).ConfigureAwait(false);

        Console.WriteLine(BenchmarkReportFormatter.ToMarkdownTable(entries));
        Console.WriteLine("Random Walk Per-Trial Message Counts (demonstrating non-determinism):");
        foreach (BenchmarkEntry entry in entries)
        {
            Console.WriteLine(
                $"- {entry.TopologyName} (TTL={entry.TimeToLive}): [{string.Join(", ", entry.RandomWalk.MessageCountsPerTrial)}]");
        }

        if (!string.IsNullOrWhiteSpace(outputCsvPath))
        {
            string resolvedOutputPath = ResolveOutputPath(outputCsvPath, topologiesDirectory);
            string? outputDirectory = Path.GetDirectoryName(resolvedOutputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            string csv = BenchmarkReportFormatter.ToCsv(entries);
            await File.WriteAllTextAsync(resolvedOutputPath, csv).ConfigureAwait(false);
            Console.WriteLine($"CSV report written to: {Path.GetFullPath(resolvedOutputPath)}");
        }

        return 0;
    }

    public static string? FindTopologiesDirectory()
    {
        foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            DirectoryInfo? current = new(start);
            while (current is not null)
            {
                string candidate = Path.Combine(current.FullName, "topologies");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                current = current.Parent;
            }
        }

        return null;
    }

    private static string ResolveOutputPath(string rawPath, string topologiesDirectory)
    {
        if (Path.IsPathRooted(rawPath))
        {
            return rawPath;
        }

        string baseDirectory = Directory.GetParent(topologiesDirectory)?.FullName ?? Directory.GetCurrentDirectory();
        return Path.Combine(baseDirectory, rawPath);
    }

    private static string ResolveTopologyPath(string rawPath)
    {
        if (File.Exists(rawPath))
        {
            return rawPath;
        }

        string? topologiesDirectory = FindTopologiesDirectory();
        if (topologiesDirectory is not null)
        {
            string candidate = Path.Combine(topologiesDirectory, rawPath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return rawPath;
    }

    private static void PrintSearchSummary(SearchResult result)
    {
        string status = result.Found ? $"FOUND at {result.FoundAtNodeId}" : "NOT FOUND";
        Console.WriteLine(
            $"Result: {status} | Algorithm={SearchAlgorithmParser.ToWireName(result.Algorithm)} | " +
            $"Messages={result.TotalMessagesExchanged} | NodesInvolved={result.TotalNodesInvolved} | " +
            $"Elapsed={result.ElapsedMs:F2}ms");
    }

    private static int ParseOptionInt(string[] args, string flag, int defaultValue)
    {
        string? raw = ParseOptionValue(args, flag);
        return int.TryParse(raw, out int value) && value > 0 ? value : defaultValue;
    }

    private static string? ParseOptionValue(string[] args, string flag)
    {
        for (int index = 0; index < args.Length - 1; index++)
        {
            if (args[index].Equals(flag, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }

        return null;
    }
}
