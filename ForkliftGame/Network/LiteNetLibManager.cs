using System;
using ForkliftGame.Core;

namespace ForkliftGame.Network;

public class LiteNetLibManager : INetworkManager
{
    public bool IsConnected => false;

    public void Connect(string host, int port)
    {
        throw new NotImplementedException("LiteNetLibManager is a stub for future use.");
    }

    public void Disconnect()
    {
        throw new NotImplementedException("LiteNetLibManager is a stub for future use.");
    }

    public void SendState(GameState state)
    {
        throw new NotImplementedException("LiteNetLibManager is a stub for future use.");
    }

    public bool TryReceiveState(out GameState state)
    {
        throw new NotImplementedException("LiteNetLibManager is a stub for future use.");
    }
}
