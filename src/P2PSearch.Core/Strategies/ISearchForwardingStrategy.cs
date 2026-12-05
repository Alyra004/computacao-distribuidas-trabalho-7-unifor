namespace P2PSearch.Core.Strategies;

public interface ISearchForwardingStrategy
{
    IReadOnlyList<string> SelectNextHops(ForwardingContext context);
}
