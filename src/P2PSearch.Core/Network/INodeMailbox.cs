using P2PSearch.Core.Messaging;

namespace P2PSearch.Core.Network;

public interface INodeMailbox
{
    string NodeId { get; }
    bool IsOnline { get; }
    bool TryDeliver(NetworkMessage message);
}
