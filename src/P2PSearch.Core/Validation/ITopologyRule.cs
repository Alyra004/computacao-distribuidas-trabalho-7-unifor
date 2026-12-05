using P2PSearch.Core.Configuration;

namespace P2PSearch.Core.Validation;

public interface ITopologyRule
{
    IReadOnlyList<string> Validate(NetworkTopologyConfig config);
}
