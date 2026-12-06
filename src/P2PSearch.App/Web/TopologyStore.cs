using P2PSearch.App.Cli;
using P2PSearch.Core.Configuration;
using P2PSearch.Core.Network;
using P2PSearch.Core.Validation;

namespace P2PSearch.App.Web;

public sealed class TopologyLoadOutcome
{
    private TopologyLoadOutcome(bool isSuccess, TopologyStateResponse? state, IReadOnlyList<string> errors)
    {
        IsSuccess = isSuccess;
        State = state;
        Errors = errors;
    }

    public bool IsSuccess { get; }
    public TopologyStateResponse? State { get; }
    public IReadOnlyList<string> Errors { get; }

    public static TopologyLoadOutcome Succeeded(TopologyStateResponse state) =>
        new(true, state, Array.Empty<string>());

    public static TopologyLoadOutcome Failed(params string[] errors) =>
        new(false, null, errors);

    public static TopologyLoadOutcome Failed(IReadOnlyList<string> errors) =>
        new(false, null, errors);
}

public sealed class TopologyStore : IDisposable
{
    private const string FallbackTopology = """
        {
          "num_nodes": 6,
          "min_neighbors": 2,
          "max_neighbors": 3,
          "resources": {
            "n1": ["r1"],
            "n2": ["r2"],
            "n3": ["r3"],
            "n4": ["r4"],
            "n5": ["r5"],
            "n6": ["r6"]
          },
          "edges": [
            ["n1", "n2"],
            ["n2", "n3"],
            ["n3", "n4"],
            ["n4", "n5"],
            ["n5", "n6"],
            ["n6", "n1"],
            ["n1", "n4"]
          ]
        }
        """;

    private readonly object syncLock = new();
    private readonly TopologyParserFactory parserFactory = new();
    private readonly TopologyValidator validator = new();
    private readonly string? topologiesDirectory;

    private PeerNetwork? activeNetwork;
    private string activeName = "default";

    public TopologyStore()
    {
        topologiesDirectory = CliModeRunner.FindTopologiesDirectory();
        InitializeDefaultTopology();
    }

    public IReadOnlyList<string> ListAvailableFiles()
    {
        if (topologiesDirectory is null || !Directory.Exists(topologiesDirectory))
        {
            return Array.Empty<string>();
        }

        string[] extensions = { ".json" };
        return Directory.GetFiles(topologiesDirectory)
            .Where(path => extensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Select(Path.GetFileName)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public TopologyStateResponse GetCurrentState()
    {
        lock (syncLock)
        {
            return BuildStateResponse(activeName, activeNetwork!);
        }
    }

    public PeerNetwork GetActiveNetwork()
    {
        lock (syncLock)
        {
            return activeNetwork!;
        }
    }

    public TopologyLoadOutcome TryLoadFromFile(string fileName)
    {
        if (topologiesDirectory is null)
        {
            return TopologyLoadOutcome.Failed("Topologies directory was not found.");
        }

        string sanitizedName = Path.GetFileName(fileName);
        string fullPath = Path.Combine(topologiesDirectory, sanitizedName);
        if (!File.Exists(fullPath))
        {
            return TopologyLoadOutcome.Failed($"Topology file '{sanitizedName}' does not exist.");
        }

        string content = File.ReadAllText(fullPath);
        return TryLoadFromText(sanitizedName, content);
    }

    public TopologyLoadOutcome TryLoadFromText(string? name, string content)
    {
        NetworkTopologyConfig parsedConfig;
        try
        {
            parsedConfig = parserFactory.ParseContent(content, name);
        }
        catch (FormatException exception)
        {
            return TopologyLoadOutcome.Failed(exception.Message);
        }

        ValidationResult validation = validator.Validate(parsedConfig);
        if (!validation.IsValid)
        {
            return TopologyLoadOutcome.Failed(validation.Errors);
        }

        var nextNetwork = new PeerNetwork(parsedConfig, validator);
        string displayName = string.IsNullOrWhiteSpace(name) ? "custom-inline" : name.Trim();

        lock (syncLock)
        {
            PeerNetwork? previous = activeNetwork;
            activeNetwork = nextNetwork;
            activeName = displayName;
            previous?.Dispose();
            return TopologyLoadOutcome.Succeeded(BuildStateResponse(activeName, activeNetwork));
        }
    }

    public bool TrySetNodeOnline(string nodeId, bool isOnline)
    {
        lock (syncLock)
        {
            return activeNetwork is not null && activeNetwork.SetNodeOnline(nodeId, isOnline);
        }
    }

    public void Dispose()
    {
        lock (syncLock)
        {
            activeNetwork?.Dispose();
            activeNetwork = null;
        }
    }

    private void InitializeDefaultTopology()
    {
        if (topologiesDirectory is not null)
        {
            string preferred = Path.Combine(topologiesDirectory, "small-12.json");
            if (File.Exists(preferred))
            {
                TopologyLoadOutcome loaded = TryLoadFromText("small-12.json", File.ReadAllText(preferred));
                if (loaded.IsSuccess)
                {
                    return;
                }
            }
        }

        TryLoadFromText("default.json", FallbackTopology);
    }

    private static TopologyStateResponse BuildStateResponse(string name, PeerNetwork network)
    {
        IReadOnlyList<NodeSnapshot> snapshots = network.GetNodeSnapshots();
        List<NodeStateResponse> nodes = snapshots
            .Select(node => new NodeStateResponse(node.NodeId, node.Resources, node.Neighbors, node.IsOnline))
            .ToList();

        List<EdgeStateResponse> edges = network.Topology.Edges
            .Select(edge => new EdgeStateResponse(edge.SourceNodeId, edge.TargetNodeId))
            .ToList();

        return new TopologyStateResponse(
            name,
            network.Topology.NumNodes,
            network.Topology.MinNeighbors,
            network.Topology.MaxNeighbors,
            nodes,
            edges);
    }
}
