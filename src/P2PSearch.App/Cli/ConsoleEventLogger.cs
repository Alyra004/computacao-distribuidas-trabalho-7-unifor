using P2PSearch.Core.Messaging;
using P2PSearch.Core.Observation;

namespace P2PSearch.App.Cli;

public sealed class ConsoleEventLogger : ISearchEventObserver
{
    private readonly object consoleLock = new();

    public void OnEvent(SearchEvent searchEvent)
    {
        string detail = string.IsNullOrWhiteSpace(searchEvent.FoundAtNodeId)
            ? string.Empty
            : $" foundAt={searchEvent.FoundAtNodeId}";

        lock (consoleLock)
        {
            Console.WriteLine(
                $"[{searchEvent.SequenceNumber,3}] +{searchEvent.ElapsedMs,7:F2}ms {searchEvent.Kind,-26} {searchEvent.FromNodeId} -> {searchEvent.ToNodeId} ttl={searchEvent.RemainingTtl}{detail}");
        }
    }
}
