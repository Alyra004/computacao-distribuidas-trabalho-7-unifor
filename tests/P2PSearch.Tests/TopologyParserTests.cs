using P2PSearch.Core.Configuration;
using Xunit;

namespace P2PSearch.Tests;

public sealed class TopologyParserTests
{
    private readonly TopologyParserFactory parserFactory = new();

    [Fact]
    public void ParseContent_CustomFormat_ParsesNodesResourcesAndEdges()
    {
        string content = """
            num_nodes: 3
            min_neighbors: 1
            max_neighbors: 2
            resources:
                n1: r1, r2
                n2: r3
                n3: r4
            edges:
                n1, n2
                n2, n3
            """;

        NetworkTopologyConfig config = parserFactory.ParseContent(content, "sample.cfg");

        Assert.Equal(3, config.NumNodes);
        Assert.Equal(1, config.MinNeighbors);
        Assert.Equal(2, config.MaxNeighbors);
        Assert.Equal(new[] { "r1", "r2" }, config.Resources["n1"]);
        Assert.Equal(2, config.Edges.Count);
        Assert.Equal(new EdgeDefinition("n1", "n2"), config.Edges[0]);
    }

    [Fact]
    public void ParseContent_YamlStyle_ParsesBracketsAndListDashes()
    {
        string content = """
            num_nodes: 3
            min_neighbors: 2
            max_neighbors: 2
            resources:
              n1: [r1]
              n2: [r2, r3]
              n3: [r4]
            edges:
              - [n1, n2]
              - [n2, n3]
              - [n3, n1]
            """;

        NetworkTopologyConfig config = parserFactory.ParseContent(content, "sample.yaml");

        Assert.Equal(3, config.NumNodes);
        Assert.Equal(new[] { "r2", "r3" }, config.Resources["n2"]);
        Assert.Equal(3, config.Edges.Count);
        Assert.Equal(new EdgeDefinition("n3", "n1"), config.Edges[2]);
    }

    [Fact]
    public void ParseContent_JsonFormat_ParsesArrayAndObjectEdges()
    {
        string json = """
            {
              "num_nodes": 3,
              "min_neighbors": 2,
              "max_neighbors": 2,
              "resources": {
                "n1": ["r1"],
                "n2": ["r2"],
                "n3": ["r3"]
              },
              "edges": [
                ["n1", "n2"],
                { "from": "n2", "to": "n3" },
                { "source": "n3", "target": "n1" }
              ]
            }
            """;

        NetworkTopologyConfig config = parserFactory.ParseContent(json, "sample.json");

        Assert.Equal(3, config.NumNodes);
        Assert.Equal(3, config.Edges.Count);
        Assert.Equal(new EdgeDefinition("n2", "n3"), config.Edges[1]);
        Assert.Equal(new EdgeDefinition("n3", "n1"), config.Edges[2]);
    }

    [Fact]
    public void ParseContent_MalformedJson_ThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => parserFactory.ParseContent("{ bad json", "broken.json"));
    }
}
