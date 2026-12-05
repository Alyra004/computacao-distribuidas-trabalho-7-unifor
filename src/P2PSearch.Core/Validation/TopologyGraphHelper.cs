using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

internal static class TopologyGraphHelper
{
    public static HashSet<string> CollectAllNodeIds(NetworkTopologyConfig config)
    {
        var nodeIds = new HashSet<string>(config.Resources.Keys, StringComparer.Ordinal);
        foreach (EdgeDefinition edge in config.Edges)
        {
            if (!string.IsNullOrWhiteSpace(edge.SourceNodeId))
            {
                nodeIds.Add(edge.SourceNodeId);
            }

            if (!string.IsNullOrWhiteSpace(edge.TargetNodeId))
            {
                nodeIds.Add(edge.TargetNodeId);
            }
        }

        return nodeIds;
    }

    public static Dictionary<string, HashSet<string>> BuildUndirectedAdjacency(NetworkTopologyConfig config)
    {
        var adjacency = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (string nodeId in CollectAllNodeIds(config))
        {
            adjacency[nodeId] = new HashSet<string>(StringComparer.Ordinal);
        }

        foreach (EdgeDefinition edge in config.Edges)
        {
            if (string.IsNullOrWhiteSpace(edge.SourceNodeId) ||
                string.IsNullOrWhiteSpace(edge.TargetNodeId) ||
                edge.SourceNodeId == edge.TargetNodeId)
            {
                continue;
            }

            adjacency[edge.SourceNodeId].Add(edge.TargetNodeId);
            adjacency[edge.TargetNodeId].Add(edge.SourceNodeId);
        }

        return adjacency;
    }
}
