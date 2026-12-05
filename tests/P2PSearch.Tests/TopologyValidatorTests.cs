using P2PSearch.Core.Configuration;
using P2PSearch.Core.Validation;
using Xunit;

namespace P2PSearch.Tests;

public sealed class TopologyValidatorTests
{
    private readonly TopologyValidator validator = new();

    [Fact]
    public void Validate_ConnectedValidTopology_ReturnsSuccess()
    {
        var config = new NetworkTopologyConfig(
            NumNodes: 4,
            MinNeighbors: 2,
            MaxNeighbors: 3,
            Resources: new Dictionary<string, IReadOnlyList<string>>
            {
                ["n1"] = new[] { "r1" },
                ["n2"] = new[] { "r2" },
                ["n3"] = new[] { "r3" },
                ["n4"] = new[] { "r4" }
            },
            Edges: new[]
            {
                new EdgeDefinition("n1", "n2"),
                new EdgeDefinition("n2", "n3"),
                new EdgeDefinition("n3", "n4"),
                new EdgeDefinition("n4", "n1")
            });

        ValidationResult result = validator.Validate(config);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Validate_PartitionedGraph_FailsConnectivityRule()
    {
        var config = new NetworkTopologyConfig(
            NumNodes: 6,
            MinNeighbors: 2,
            MaxNeighbors: 3,
            Resources: new Dictionary<string, IReadOnlyList<string>>
            {
                ["n1"] = new[] { "r1" },
                ["n2"] = new[] { "r2" },
                ["n3"] = new[] { "r3" },
                ["n4"] = new[] { "r4" },
                ["n5"] = new[] { "r5" },
                ["n6"] = new[] { "r6" }
            },
            Edges: new[]
            {
                new EdgeDefinition("n1", "n2"),
                new EdgeDefinition("n2", "n3"),
                new EdgeDefinition("n3", "n1"),
                new EdgeDefinition("n4", "n5"),
                new EdgeDefinition("n5", "n6"),
                new EdgeDefinition("n6", "n4")
            });

        ValidationResult result = validator.Validate(config);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("partitioned", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_NeighborCountOutsideBounds_FailsNeighborBoundsRule()
    {
        var config = new NetworkTopologyConfig(
            NumNodes: 4,
            MinNeighbors: 2,
            MaxNeighbors: 2,
            Resources: new Dictionary<string, IReadOnlyList<string>>
            {
                ["n1"] = new[] { "r1" },
                ["n2"] = new[] { "r2" },
                ["n3"] = new[] { "r3" },
                ["n4"] = new[] { "r4" }
            },
            Edges: new[]
            {
                new EdgeDefinition("n1", "n2"),
                new EdgeDefinition("n2", "n3"),
                new EdgeDefinition("n3", "n4"),
                new EdgeDefinition("n4", "n1"),
                new EdgeDefinition("n1", "n3")
            });

        ValidationResult result = validator.Validate(config);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("outside allowed range", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_NodeWithoutResources_FailsNonEmptyResourcesRule()
    {
        var config = new NetworkTopologyConfig(
            NumNodes: 3,
            MinNeighbors: 2,
            MaxNeighbors: 2,
            Resources: new Dictionary<string, IReadOnlyList<string>>
            {
                ["n1"] = new[] { "r1" },
                ["n2"] = Array.Empty<string>(),
                ["n3"] = new[] { "r3" }
            },
            Edges: new[]
            {
                new EdgeDefinition("n1", "n2"),
                new EdgeDefinition("n2", "n3"),
                new EdgeDefinition("n3", "n1")
            });

        ValidationResult result = validator.Validate(config);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("no resources", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Validate_SelfLoopEdge_FailsNoSelfLoopRule()
    {
        var config = new NetworkTopologyConfig(
            NumNodes: 3,
            MinNeighbors: 2,
            MaxNeighbors: 3,
            Resources: new Dictionary<string, IReadOnlyList<string>>
            {
                ["n1"] = new[] { "r1" },
                ["n2"] = new[] { "r2" },
                ["n3"] = new[] { "r3" }
            },
            Edges: new[]
            {
                new EdgeDefinition("n1", "n1"),
                new EdgeDefinition("n1", "n2"),
                new EdgeDefinition("n2", "n3"),
                new EdgeDefinition("n3", "n1")
            });

        ValidationResult result = validator.Validate(config);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("Self-loop", StringComparison.OrdinalIgnoreCase));
    }
}
