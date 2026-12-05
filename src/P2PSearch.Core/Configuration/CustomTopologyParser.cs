namespace P2PSearch.Core.Configuration;

public sealed class CustomTopologyParser : ITopologyParser
{
    private enum Section
    {
        None,
        Resources,
        Edges
    }

    public bool CanParse(string content, string? fileName = null)
    {
        if (!string.IsNullOrWhiteSpace(fileName) &&
            fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        string trimmed = content.TrimStart();
        return !trimmed.StartsWith("{", StringComparison.Ordinal);
    }

    public NetworkTopologyConfig Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new FormatException("Topology configuration content cannot be empty.");
        }

        int? numNodes = null;
        int? minNeighbors = null;
        int? maxNeighbors = null;
        var resources = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var edges = new List<EdgeDefinition>();
        Section currentSection = Section.None;

        string[] lines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (int index = 0; index < lines.Length; index++)
        {
            string line = lines[index].Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (TrySwitchSection(line, ref currentSection))
            {
                continue;
            }

            if (TryParseTopLevelSetting(line, ref numNodes, ref minNeighbors, ref maxNeighbors))
            {
                currentSection = Section.None;
                continue;
            }

            ProcessSectionLine(currentSection, line, index + 1, resources, edges);
        }

        if (numNodes is null || minNeighbors is null || maxNeighbors is null)
        {
            throw new FormatException("Configuration must define 'num_nodes', 'min_neighbors', and 'max_neighbors'.");
        }

        return new NetworkTopologyConfig(
            numNodes.Value,
            minNeighbors.Value,
            maxNeighbors.Value,
            resources,
            edges);
    }

    private static bool TrySwitchSection(string line, ref Section currentSection)
    {
        if (line.Equals("resources:", StringComparison.OrdinalIgnoreCase))
        {
            currentSection = Section.Resources;
            return true;
        }

        if (line.Equals("edges:", StringComparison.OrdinalIgnoreCase))
        {
            currentSection = Section.Edges;
            return true;
        }

        return false;
    }

    private static bool TryParseTopLevelSetting(
        string line,
        ref int? numNodes,
        ref int? minNeighbors,
        ref int? maxNeighbors)
    {
        int colonIndex = line.IndexOf(':');
        if (colonIndex <= 0)
        {
            return false;
        }

        string key = line[..colonIndex].Trim();
        string rawValue = line[(colonIndex + 1)..].Trim();

        if (key.Equals("num_nodes", StringComparison.OrdinalIgnoreCase))
        {
            numNodes = ParseIntSetting(key, rawValue);
            return true;
        }

        if (key.Equals("min_neighbors", StringComparison.OrdinalIgnoreCase))
        {
            minNeighbors = ParseIntSetting(key, rawValue);
            return true;
        }

        if (key.Equals("max_neighbors", StringComparison.OrdinalIgnoreCase))
        {
            maxNeighbors = ParseIntSetting(key, rawValue);
            return true;
        }

        return false;
    }

    private static int ParseIntSetting(string key, string rawValue)
    {
        if (!int.TryParse(rawValue, out int parsed))
        {
            throw new FormatException($"Invalid integer value '{rawValue}' for '{key}'.");
        }

        return parsed;
    }

    private static void ProcessSectionLine(
        Section section,
        string line,
        int lineNumber,
        Dictionary<string, IReadOnlyList<string>> resources,
        List<EdgeDefinition> edges)
    {
        switch (section)
        {
            case Section.Resources:
                ParseResourceLine(line, lineNumber, resources);
                break;
            case Section.Edges:
                edges.Add(ParseEdgeLine(line, lineNumber));
                break;
            default:
                throw new FormatException($"Unexpected line {lineNumber}: '{line}'.");
        }
    }

    private static void ParseResourceLine(
        string line,
        int lineNumber,
        Dictionary<string, IReadOnlyList<string>> resources)
    {
        int colonIndex = line.IndexOf(':');
        if (colonIndex <= 0)
        {
            throw new FormatException($"Invalid resource entry on line {lineNumber}: '{line}'.");
        }

        string nodeId = CleanToken(line[..colonIndex]);
        if (string.IsNullOrWhiteSpace(nodeId))
        {
            throw new FormatException($"Empty node identifier in resources on line {lineNumber}.");
        }

        string rawResources = line[(colonIndex + 1)..].Trim();
        if (rawResources.StartsWith('[') && rawResources.EndsWith(']') && rawResources.Length >= 2)
        {
            rawResources = rawResources[1..^1];
        }

        List<string> resourceList = rawResources
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(CleanToken)
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToList();

        resources[nodeId] = resourceList;
    }

    private static EdgeDefinition ParseEdgeLine(string line, int lineNumber)
    {
        string normalized = line.Trim();
        if (normalized.StartsWith('-'))
        {
            normalized = normalized[1..].Trim();
        }

        if (normalized.StartsWith('[') && normalized.EndsWith(']') && normalized.Length >= 2)
        {
            normalized = normalized[1..^1].Trim();
        }

        string[] parts = normalized
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(CleanToken)
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToArray();

        if (parts.Length != 2)
        {
            throw new FormatException($"Invalid edge entry on line {lineNumber}: '{line}'. Expected two node IDs.");
        }

        return new EdgeDefinition(parts[0], parts[1]);
    }

    private static string CleanToken(string value)
    {
        return value.Trim().Trim('"', '\'');
    }
}
