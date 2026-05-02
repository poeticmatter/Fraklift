namespace ForkliftGame.Input;

public class NetworkInput : IInputSource
{
    public InputFrame Poll()
    {
        return new InputFrame();
    }
}
