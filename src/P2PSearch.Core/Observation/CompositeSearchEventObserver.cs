using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Observation;

public sealed class CompositeSearchEventObserver : ISearchEventObserver
{
    private readonly IReadOnlyList<ISearchEventObserver> observers;

    public CompositeSearchEventObserver(params ISearchEventObserver[] observers)
        : this((IEnumerable<ISearchEventObserver>)observers)
    {
    }

    public CompositeSearchEventObserver(IEnumerable<ISearchEventObserver> observers)
    {
        this.observers = observers.Where(observer => observer is not null).ToList();
    }

    public void OnEvent(SearchEvent searchEvent)
    {
        foreach (ISearchEventObserver observer in observers)
        {
            observer.OnEvent(searchEvent);
        }
    }
}
