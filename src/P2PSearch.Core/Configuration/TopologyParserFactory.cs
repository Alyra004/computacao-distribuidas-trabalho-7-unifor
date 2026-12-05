namespace P2PSearch.Core.Configuration;

public sealed class TopologyParserFactory
{
    private readonly IReadOnlyList<ITopologyParser> parsers;

    public TopologyParserFactory()
        : this(new ITopologyParser[] { new JsonTopologyParser(), new CustomTopologyParser() })
    {
    }

    public TopologyParserFactory(IEnumerable<ITopologyParser> parsers)
    {
        this.parsers = parsers.ToList();
    }

    public NetworkTopologyConfig ParseFromFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Topology file path cannot be empty.", nameof(filePath));
        }

        string content = File.ReadAllText(filePath);
        return ParseContent(content, Path.GetFileName(filePath));
    }

    public NetworkTopologyConfig ParseContent(string content, string? fileName = null)
    {
        ITopologyParser? parser = parsers.FirstOrDefault(candidate => candidate.CanParse(content, fileName));
        if (parser is null)
        {
            throw new FormatException("No registered parser can handle the provided topology configuration.");
        }

        return parser.Parse(content);
    }
}
