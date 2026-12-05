using System.Threading.Channels;
using P2PSearch.Core.Messaging;
using P2PSearch.Core.Observation;

namespace P2PSearch.App.Web;

public sealed class SseEventObserver : ISearchEventObserver
{
    private readonly Channel<SearchEvent> channel = Channel.CreateUnbounded<SearchEvent>(
        new UnboundedChannelOptions { SingleReader = true, SingleWriter = false });

    public ChannelReader<SearchEvent> Reader => channel.Reader;

    public void OnEvent(SearchEvent searchEvent)
    {
        channel.Writer.TryWrite(searchEvent);
    }

    public void Complete()
    {
        channel.Writer.TryComplete();
    }
}
