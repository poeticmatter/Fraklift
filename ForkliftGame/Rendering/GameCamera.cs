using System.Numerics;
using Raylib_cs;
using ForkliftGame.Core;

namespace ForkliftGame.Rendering;

public class GameCamera
{
    public Camera3D Camera;

    public GameCamera()
    {
        // Elevated and offset — roughly above and behind the arena
        // Horizontal angle: 45° from one corner.
        // Vertical angle: 40° downward tilt.

        // Let's figure out a position given the target is Arena Center (0,0,0)
        // A distance of roughly 25 units.
        float distance = 25f;
        // 45 degrees horizontal = (1, y, 1) normalized roughly
        // 40 degrees downward means angle from up vector. Wait, elevation angle is 40 degrees.
        // y = distance * sin(40), x/z = distance * cos(40)
        float elevation = distance * MathF.Sin(40f * MathF.PI / 180f);
        float hDist = distance * MathF.Cos(40f * MathF.PI / 180f);
        float x = hDist * MathF.Sin(45f * MathF.PI / 180f);
        float z = hDist * MathF.Cos(45f * MathF.PI / 180f);

        Camera = new Camera3D
        {
            Position = new Vector3(x, elevation, z),
            Target = new Vector3(0, 0, 0),
            Up = new Vector3(0, 1, 0),
            FovY = GameConfig.CameraFov,
            Projection = CameraProjection.Perspective
        };
    }
}
