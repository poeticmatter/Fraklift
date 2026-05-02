using System.Numerics;
using Raylib_cs;
using ForkliftGame.Core;

namespace ForkliftGame.Rendering;

public class Renderer
{
    private GameCamera _camera;

    public Renderer()
    {
        Raylib.InitWindow(1280, 720, "Forklift Prototype");
        Raylib.SetTargetFPS(60);
        _camera = new GameCamera();
    }

    public void Draw(GameState state)
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.SkyBlue);

        Raylib.BeginMode3D(_camera.Camera);

        // Draw arena floor
        Raylib.DrawPlane(Vector3.Zero, new Vector2(GameConfig.ArenaSize, GameConfig.ArenaSize), Color.LightGray);

        // Draw grid
        // Raylib DrawGrid draws centered at 0,0,0
        Raylib.DrawGrid((int)GameConfig.ArenaSize, 1.0f);

        // Draw forklift
        ForkliftMesh.Draw(state.Forklift);

        // Draw barrels
        foreach (var barrel in state.Barrels)
        {
            BarrelMesh.Draw(barrel);
        }

        Raylib.EndMode3D();

        // Optional: Draw UI
        Raylib.DrawText("Controls: WASD to drive, Up/Down to move forks", 10, 10, 20, Color.DarkGray);

        Raylib.EndDrawing();
    }

    public bool ShouldClose()
    {
        return Raylib.WindowShouldClose();
    }

    public void Close()
    {
        Raylib.CloseWindow();
    }
}
