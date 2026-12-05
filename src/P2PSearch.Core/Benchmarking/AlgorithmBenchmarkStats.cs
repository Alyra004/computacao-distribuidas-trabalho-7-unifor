namespace P2PSearch.Core.Benchmarking;

public sealed record AlgorithmBenchmarkStats(
    int Trials,
    int SuccessCount,
    double SuccessRate,
    double AverageMessages,
    int MinMessages,
    int MaxMessages,
    double AverageNodesInvolved,
    int MinNodesInvolved,
    int MaxNodesInvolved,
    IReadOnlyList<int> MessageCountsPerTrial);
