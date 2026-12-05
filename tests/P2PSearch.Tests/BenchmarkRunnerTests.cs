using P2PSearch.Core.Benchmarking;
using Xunit;

namespace P2PSearch.Tests;

public sealed class BenchmarkRunnerTests
{
    [Fact]
    public async Task RunScenariosAndFormat_ProducesMarkdownAndCsv()
    {
        string tempPath = Path.Combine(Path.GetTempPath(), $"p2p-bench-{Guid.NewGuid():N}.cfg");
        try
        {
            string topology = """
                num_nodes: 6
                min_neighbors: 2
                max_neighbors: 3
                resources:
                    n1: r1
                    n2: r2
                    n3: r3
                    n4: r4
                    n5: r5
                    n6: r6
                edges:
                    n1, n2
                    n2, n3
                    n3, n4
                    n4, n5
                    n5, n6
                    n6, n1
                    n1, n4
                """;

            await File.WriteAllTextAsync(tempPath, topology);

            var runner = new BenchmarkRunner();
            IReadOnlyList<BenchmarkEntry> entries = await runner.RunScenariosAsync(new[]
            {
                new BenchmarkScenario("sample-6", tempPath, "n1", "r4", TimeToLive: 4, RandomWalkTrials: 8)
            });

            Assert.Single(entries);
            Assert.Equal(8, entries[0].RandomWalk.Trials);
            Assert.Equal(8, entries[0].RandomWalk.MessageCountsPerTrial.Count);

            string markdown = BenchmarkReportFormatter.ToMarkdownTable(entries);
            string csv = BenchmarkReportFormatter.ToCsv(entries);

            Assert.Contains("sample-6", markdown, StringComparison.Ordinal);
            Assert.Contains("rw_trial_messages", csv, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
