using System.Text.Json;

namespace P2PSearch.Core.Configuration;

public sealed class JsonTopologyParser : ITopologyParser
{
    public bool CanParse(string content, string? fileName = null)
    {
        if (!string.IsNullOrWhiteSpace(fileName) &&
            fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        string trimmed = content.TrimStart();
        return trimmed.StartsWith("{", StringComparison.Ordinal);
    }

    public NetworkTopologyConfig Parse(string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new FormatException("Topology JSON content cannot be empty.");
        }

        using JsonDocument document = ParseJsonDocument(content);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("Topology JSON root must be an object.");
        }

        int numNodes = ReadRequiredInt(root, "num_nodes");
        int minNeighbors = ReadRequiredInt(root, "min_neighbors");
        int maxNeighbors = ReadRequiredInt(root, "max_neighbors");
        IReadOnlyDictionary<string, IReadOnlyList<string>> resources = ReadResources(root);
        IReadOnlyList<EdgeDefinition> edges = ReadEdges(root);

        return new NetworkTopologyConfig(numNodes, minNeighbors, maxNeighbors, resources, edges);
    }

    private static JsonDocument ParseJsonDocument(string content)
    {
        try
        {
            return JsonDocument.Parse(content);
        }
        catch (JsonException exception)
        {
            throw new FormatException($"Invalid topology JSON: {exception.Message}", exception);
        }
    }

    private static int ReadRequiredInt(JsonElement root, string propertyName)
    {
        if (!root.TryGetProperty(propertyName, out JsonElement element) ||
            element.ValueKind != JsonValueKind.Number ||
            !element.TryGetInt32(out int value))
        {
            throw new FormatException($"Missing or invalid integer property '{propertyName}'.");
        }

        return value;
    }

    private static IReadOnlyDictionary<string, IReadOnlyList<string>> ReadResources(JsonElement root)
    {
        if (!root.TryGetProperty("resources", out JsonElement resourcesElement) ||
            resourcesElement.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("Missing or invalid 'resources' object.");
        }

        var resources = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (JsonProperty entry in resourcesElement.EnumerateObject())
        {
            string nodeId = entry.Name.Trim();
            if (string.IsNullOrWhiteSpace(nodeId))
            {
                throw new FormatException("Resource node identifier cannot be empty.");
            }

            resources[nodeId] = ReadNodeResourceList(entry.Value, nodeId);
        }

        return resources;
    }

    private static IReadOnlyList<string> ReadNodeResourceList(JsonElement value, string nodeId)
    {
        if (value.ValueKind == JsonValueKind.Array)
        {
            var list = new List<string>();
            foreach (JsonElement item in value.EnumerateArray())
            {
                string? text = item.ValueKind == JsonValueKind.String ? item.GetString() : item.ToString();
                if (!string.IsNullOrWhiteSpace(text))
                {
                    list.Add(text.Trim());
                }
            }

            return list;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            string raw = value.GetString() ?? string.Empty;
            return raw
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
        }

        throw new FormatException($"Invalid resource list for node '{nodeId}'.");
    }

    private static IReadOnlyList<EdgeDefinition> ReadEdges(JsonElement root)
    {
        if (!root.TryGetProperty("edges", out JsonElement edgesElement) ||
            edgesElement.ValueKind != JsonValueKind.Array)
        {
            throw new FormatException("Missing or invalid 'edges' array.");
        }

        var edges = new List<EdgeDefinition>();
        foreach (JsonElement entry in edgesElement.EnumerateArray())
        {
            edges.Add(ParseEdgeElement(entry));
        }

        return edges;
    }

    private static EdgeDefinition ParseEdgeElement(JsonElement entry)
    {
        if (entry.ValueKind == JsonValueKind.Array)
        {
            string[] pair = entry.EnumerateArray()
                .Select(item => item.GetString()?.Trim() ?? string.Empty)
                .ToArray();

            if (pair.Length != 2 || string.IsNullOrWhiteSpace(pair[0]) || string.IsNullOrWhiteSpace(pair[1]))
            {
                throw new FormatException("Array edge entry must contain exactly two non-empty node identifiers.");
            }

            return new EdgeDefinition(pair[0], pair[1]);
        }

        if (entry.ValueKind == JsonValueKind.Object)
        {
            string? source = TryReadStringProperty(entry, "from") ?? TryReadStringProperty(entry, "source");
            string? target = TryReadStringProperty(entry, "to") ?? TryReadStringProperty(entry, "target");

            if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(target))
            {
                throw new FormatException("Object edge entry must define 'from'/'to' or 'source'/'target'.");
            }

            return new EdgeDefinition(source.Trim(), target.Trim());
        }

        throw new FormatException("Each edge must be a 2-element array or an object with 'from'/'to' or 'source'/'target'.");
    }

    private static string? TryReadStringProperty(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out JsonElement property) &&
            property.ValueKind == JsonValueKind.String)
        {
            return property.GetString();
        }

        return null;
    }
}
