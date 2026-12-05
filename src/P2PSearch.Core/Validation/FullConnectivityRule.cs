using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class FullConnectivityRule : ITopologyRule
{
    public IReadOnlyList<string> Validate(NetworkTopologyConfig config)
    {
        Dictionary<string, HashSet<string>> adjacency = TopologyGraphHelper.BuildUndirectedAdjacency(config);
        if (adjacency.Count == 0)
        {
            return new[] { "Network contains no nodes." };
        }

        string startNodeId = adjacency.Keys.OrderBy(id => id, StringComparer.Ordinal).First();
        HashSet<string> visited = TraverseReachableNodes(startNodeId, adjacency);

        if (visited.Count == adjacency.Count)
        {
            return Array.Empty<string>();
        }

        string[] unreachable = adjacency.Keys
            .Where(nodeId => !visited.Contains(nodeId))
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        return new[]
        {
            $"Network is partitioned: {unreachable.Length} node(s) unreachable from '{startNodeId}' ({string.Join(", ", unreachable)})."
        };
    }

    private static HashSet<string> TraverseReachableNodes(
        string startNodeId,
        Dictionary<string, HashSet<string>> adjacency)
    {
        var visited = new HashSet<string>(StringComparer.Ordinal) { startNodeId };
        var queue = new Queue<string>();
        queue.Enqueue(startNodeId);

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            foreach (string neighbor in adjacency[current])
            {
                if (visited.Add(neighbor))
                {
                    queue.Enqueue(neighbor);
                }
            }
        }

        return visited;
    }
}
