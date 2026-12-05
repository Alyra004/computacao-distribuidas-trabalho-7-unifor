using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public sealed class TopologyValidator
{
    private readonly IReadOnlyList<ITopologyRule> rules;

    public TopologyValidator()
        : this(new ITopologyRule[]
        {
            new NodeCountConsistencyRule(),
            new NoSelfLoopRule(),
            new NonEmptyResourcesRule(),
            new NeighborBoundsRule(),
            new FullConnectivityRule()
        })
    {
    }

    public TopologyValidator(IEnumerable<ITopologyRule> rules)
    {
        this.rules = rules.ToList();
    }

    public ValidationResult Validate(NetworkTopologyConfig config)
    {
        var errors = new List<string>();
        foreach (ITopologyRule rule in rules)
        {
            errors.AddRange(rule.Validate(config));
        }

        return errors.Count == 0
            ? ValidationResult.Success()
            : ValidationResult.Failure(errors);
    }
}
