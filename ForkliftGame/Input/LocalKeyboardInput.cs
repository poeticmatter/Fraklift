using Raylib_cs;

namespace ForkliftGame.Input;

public class LocalKeyboardInput : IInputSource
{
    public InputFrame Poll()
    {
        float moveForward = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.W)) moveForward += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.S)) moveForward -= 1f;

        float turnRight = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.D)) turnRight -= 1f; // In Raylib coordinates, right might need to be inverted depending on camera, let's keep it simple: D = Right, A = Left. We'll tune signs in physics if needed. Let's make it standard: Right is positive. Wait, physics turns are usually counter-clockwise. Let's adjust in Physics. For now, D=1, A=-1
        // Let's standardise D = 1, A = -1
        turnRight = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.D)) turnRight += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.A)) turnRight -= 1f;

        float forkDelta = 0f;
        if (Raylib.IsKeyDown(KeyboardKey.Up) || Raylib.IsKeyDown(KeyboardKey.E)) forkDelta += 1f;
        if (Raylib.IsKeyDown(KeyboardKey.Down) || Raylib.IsKeyDown(KeyboardKey.Q)) forkDelta -= 1f;

        return new InputFrame
        {
            MoveForward = moveForward,
            TurnRight = turnRight,
            ForkDelta = forkDelta
        };
    }
}
