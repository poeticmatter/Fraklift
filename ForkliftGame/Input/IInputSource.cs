namespace ForkliftGame.Input;

public struct InputFrame
{
    public float MoveForward;   // -1 to 1
    public float TurnRight;     // -1 to 1
    public float ForkDelta;     // -1 to 1
}

public interface IInputSource
{
    InputFrame Poll();
}
