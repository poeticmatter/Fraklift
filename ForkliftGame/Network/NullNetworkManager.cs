using ForkliftGame.Core;

namespace ForkliftGame.Network;

public class NullNetworkManager : INetworkManager
{
    public bool IsConnected => false;

    public void Connect(string host, int port) { }

    public void Disconnect() { }

    public void SendState(GameState state) { }

    public bool TryReceiveState(out GameState state)
    {
        state = default;
        return false;
    }
}
