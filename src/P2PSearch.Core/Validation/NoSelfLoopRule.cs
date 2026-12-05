using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class NoSelfLoopRule : ITopologyRule
{
    public IReadOnlyList<string> Validate(NetworkTopologyConfig config)
    {
        var errors = new List<string>();

        foreach (EdgeDefinition edge in config.Edges)
        {
            if (string.Equals(edge.SourceNodeId, edge.TargetNodeId, StringComparison.Ordinal))
            {
                errors.Add($"Self-loop detected on node '{edge.SourceNodeId}'.");
            }
        }

        return errors;
    }
}
