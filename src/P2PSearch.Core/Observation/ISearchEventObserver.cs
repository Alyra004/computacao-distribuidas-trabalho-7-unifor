using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Observation;

public interface ISearchEventObserver
{
    void OnEvent(SearchEvent searchEvent);
}
