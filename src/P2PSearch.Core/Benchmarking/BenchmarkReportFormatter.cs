using System.Globalization;
using System.Text;

namespace P2PSearch.Core.Benchmarking;

public static class BenchmarkReportFormatter
{
    public static string ToMarkdownTable(IReadOnlyList<BenchmarkEntry> entries)
    {
        var builder = new StringBuilder();
        builder.AppendLine("| Topology | Nodes | Degree | Origin -> Resource | TTL | Flooding Msgs | Flooding Nodes | Flooding Hit | RW Avg Msgs (Min-Max) | RW Avg Nodes | RW Hit Rate |");
        builder.AppendLine("| :--- | ---: | :---: | :--- | ---: | ---: | ---: | :---: | :---: | ---: | ---: |");

        foreach (BenchmarkEntry entry in entries)
        {
            string floodingHit = entry.Flooding.SuccessCount > 0 ? "Yes" : "No";
            string rwRange = string.Format(
                CultureInfo.InvariantCulture,
                "{0:F1} ({1}-{2})",
                entry.RandomWalk.AverageMessages,
                entry.RandomWalk.MinMessages,
                entry.RandomWalk.MaxMessages);

            builder.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "| {0} | {1} | {2}-{3} | {4} -> {5} | {6} | {7:F0} | {8:F0} | {9} | {10} | {11:F1} | {12:F1}% |",
                entry.TopologyName,
                entry.NumNodes,
                entry.MinNeighbors,
                entry.MaxNeighbors,
                entry.OriginNodeId,
                entry.ResourceId,
                entry.TimeToLive,
                entry.Flooding.AverageMessages,
                entry.Flooding.AverageNodesInvolved,
                floodingHit,
                rwRange,
                entry.RandomWalk.AverageNodesInvolved,
                entry.RandomWalk.SuccessRate));
        }

        return builder.ToString();
    }

    public static string ToCsv(IReadOnlyList<BenchmarkEntry> entries)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "topology,num_nodes,min_neighbors,max_neighbors,origin_node,resource_id,ttl," +
            "flooding_messages,flooding_nodes,flooding_hit_rate," +
            "rw_trials,rw_avg_messages,rw_min_messages,rw_max_messages,rw_avg_nodes,rw_hit_rate,rw_trial_messages");

        foreach (BenchmarkEntry entry in entries)
        {
            string trialSeries = string.Join(";", entry.RandomWalk.MessageCountsPerTrial);
            builder.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "{0},{1},{2},{3},{4},{5},{6},{7:F2},{8:F2},{9:F2},{10},{11:F2},{12},{13},{14:F2},{15:F2},\"{16}\"",
                EscapeCsv(entry.TopologyName),
                entry.NumNodes,
                entry.MinNeighbors,
                entry.MaxNeighbors,
                EscapeCsv(entry.OriginNodeId),
                EscapeCsv(entry.ResourceId),
                entry.TimeToLive,
                entry.Flooding.AverageMessages,
                entry.Flooding.AverageNodesInvolved,
                entry.Flooding.SuccessRate,
                entry.RandomWalk.Trials,
                entry.RandomWalk.AverageMessages,
                entry.RandomWalk.MinMessages,
                entry.RandomWalk.MaxMessages,
                entry.RandomWalk.AverageNodesInvolved,
                entry.RandomWalk.SuccessRate,
                trialSeries));
        }

        return builder.ToString();
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"'))
        {
            return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
        }

        return value;
    }
}
