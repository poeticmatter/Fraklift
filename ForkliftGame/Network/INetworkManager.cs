using ForkliftGame.Core;

namespace ForkliftGame.Network;

public interface INetworkManager
{
    void Connect(string host, int port);
    void Disconnect();
    void SendState(GameState state);
    bool TryReceiveState(out GameState state);
    bool IsConnected { get; }
}
