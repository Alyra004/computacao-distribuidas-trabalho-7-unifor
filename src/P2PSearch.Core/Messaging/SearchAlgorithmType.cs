namespace P2PSearch.Core.Messaging;

public enum SearchAlgorithmType
{
    Flooding,
    RandomWalk
}

public static class SearchAlgorithmParser
{
    public static SearchAlgorithmType Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Search algorithm cannot be empty.", nameof(value));
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "flooding" => SearchAlgorithmType.Flooding,
            "random_walk" => SearchAlgorithmType.RandomWalk,
            "randomwalk" => SearchAlgorithmType.RandomWalk,
            _ => throw new ArgumentException(
                $"Unsupported search algorithm '{value}'. Supported values: flooding, random_walk.",
                nameof(value))
        };
    }

    public static string ToWireName(SearchAlgorithmType algorithm)
    {
        return algorithm switch
        {
            SearchAlgorithmType.Flooding => "flooding",
            SearchAlgorithmType.RandomWalk => "random_walk",
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, null)
        };
    }
}
