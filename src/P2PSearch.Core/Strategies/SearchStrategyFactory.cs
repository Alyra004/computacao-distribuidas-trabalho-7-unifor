using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Strategies;

public interface ISearchStrategyFactory
{
    ISearchForwardingStrategy Create(SearchAlgorithmType algorithm);
}

public sealed class SearchStrategyFactory : ISearchStrategyFactory
{
    private readonly FloodingStrategy floodingStrategy = new();
    private readonly RandomWalkStrategy randomWalkStrategy;

    public SearchStrategyFactory()
        : this(new RandomWalkStrategy())
    {
    }

    public SearchStrategyFactory(RandomWalkStrategy randomWalkStrategy)
    {
        this.randomWalkStrategy = randomWalkStrategy ?? throw new ArgumentNullException(nameof(randomWalkStrategy));
    }

    public ISearchForwardingStrategy Create(SearchAlgorithmType algorithm)
    {
        return algorithm switch
        {
            SearchAlgorithmType.Flooding => floodingStrategy,
            SearchAlgorithmType.RandomWalk => randomWalkStrategy,
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, null)
        };
    }
}
