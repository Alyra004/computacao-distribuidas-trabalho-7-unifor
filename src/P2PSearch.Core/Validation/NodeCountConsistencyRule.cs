using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class NodeCountConsistencyRule : ITopologyRule
{
    public IReadOnlyList<string> Validate(NetworkTopologyConfig config)
    {
        var errors = new List<string>();

        if (config.NumNodes <= 0)
        {
            errors.Add($"'num_nodes' must be positive, but was {config.NumNodes}.");
        }

        if (config.MinNeighbors < 0)
        {
            errors.Add($"'min_neighbors' cannot be negative, but was {config.MinNeighbors}.");
        }

        if (config.MinNeighbors > config.MaxNeighbors)
        {
            errors.Add(
                $"'min_neighbors' ({config.MinNeighbors}) cannot exceed 'max_neighbors' ({config.MaxNeighbors}).");
        }

        HashSet<string> allNodes = TopologyGraphHelper.CollectAllNodeIds(config);
        if (allNodes.Count != config.NumNodes)
        {
            errors.Add(
                $"Declared 'num_nodes' is {config.NumNodes}, but {allNodes.Count} distinct nodes were found.");
        }

        return errors;
    }
}
