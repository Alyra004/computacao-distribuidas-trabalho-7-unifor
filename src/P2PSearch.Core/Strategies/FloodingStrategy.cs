namespace P2PSearch.Core.Strategies;

public sealed class FloodingStrategy : ISearchForwardingStrategy
{
    public IReadOnlyList<string> SelectNextHops(ForwardingContext context)
    {
        if (context.NeighborIds.Count == 0)
        {
            return Array.Empty<string>();
        }

        return context.NeighborIds
            .Where(neighborId => !string.Equals(neighborId, context.SenderNodeId, StringComparison.Ordinal))
            .ToArray();
    }
}
