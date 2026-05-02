using ForkliftGame.Input;
using ForkliftGame.Network;

namespace ForkliftGame;

class Program
{
    static void Main(string[] args)
    {
        var inputSource = new LocalKeyboardInput();
        var networkManager = new NullNetworkManager();

        var gameLoop = new GameLoop(inputSource, networkManager);
        gameLoop.Run();
    }
}
