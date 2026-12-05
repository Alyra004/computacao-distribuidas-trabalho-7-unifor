namespace P2PSearch.Core.Configuration;

public interface ITopologyParser
{
    bool CanParse(string content, string? fileName = null);
    NetworkTopologyConfig Parse(string content);
}
