namespace P2PSearch.Core.Strategies;

public sealed class RandomWalkStrategy : ISearchForwardingStrategy
{
    private readonly Func<int, int> nextRandomIndex;

    public RandomWalkStrategy()
        : this(maxExclusive => Random.Shared.Next(maxExclusive))
    {
    }

    public RandomWalkStrategy(Func<int, int> nextRandomIndex)
    {
        this.nextRandomIndex = nextRandomIndex ?? throw new ArgumentNullException(nameof(nextRandomIndex));
    }

    public IReadOnlyList<string> SelectNextHops(ForwardingContext context)
    {
        if (context.NeighborIds.Count == 0)
        {
            return Array.Empty<string>();
        }

        List<string> candidates = context.NeighborIds
            .Where(neighborId => !string.Equals(neighborId, context.OriginNodeId, StringComparison.Ordinal))
            .ToList();

        if (candidates.Count == 0)
        {
            candidates = context.NeighborIds.ToList();
        }

        int selectedIndex = nextRandomIndex(candidates.Count);
        return new[] { candidates[selectedIndex] };
    }
}
