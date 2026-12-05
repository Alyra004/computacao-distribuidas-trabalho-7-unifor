using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class NeighborBoundsRule : ITopologyRule
{
    public IReadOnlyList<string> Validate(NetworkTopologyConfig config)
    {
        var errors = new List<string>();
        Dictionary<string, HashSet<string>> adjacency = TopologyGraphHelper.BuildUndirectedAdjacency(config);

        foreach (KeyValuePair<string, HashSet<string>> entry in adjacency.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            int degree = entry.Value.Count;
            if (degree < config.MinNeighbors || degree > config.MaxNeighbors)
            {
                errors.Add(
                    $"Node '{entry.Key}' has {degree} neighbor(s), outside allowed range [{config.MinNeighbors}, {config.MaxNeighbors}].");
            }
        }

        return errors;
    }
}
