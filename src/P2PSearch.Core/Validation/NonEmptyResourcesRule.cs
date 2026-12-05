using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class NonEmptyResourcesRule : ITopologyRule
{
    public IReadOnlyList<string> Validate(NetworkTopologyConfig config)
    {
        var errors = new List<string>();
        HashSet<string> allNodes = TopologyGraphHelper.CollectAllNodeIds(config);

        foreach (string nodeId in allNodes.OrderBy(id => id, StringComparer.Ordinal))
        {
            if (!config.Resources.TryGetValue(nodeId, out IReadOnlyList<string>? nodeResources) ||
                nodeResources.Count == 0 ||
                nodeResources.All(string.IsNullOrWhiteSpace))
            {
                errors.Add($"Node '{nodeId}' has no resources assigned.");
            }
        }

        return errors;
    }
}
