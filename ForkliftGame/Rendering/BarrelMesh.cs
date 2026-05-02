using System.Numerics;
using Raylib_cs;
using ForkliftGame.Core;

namespace ForkliftGame.Rendering;

public static class BarrelMesh
{
    public static void Draw(BarrelState state)
    {
        Rlgl.PushMatrix();

        Rlgl.Translatef(state.Position.X, state.Position.Y, state.Position.Z);

        var axis = Vector3.Zero;
        float angle = 0;
        Quaternion q = state.Rotation;
        float scale = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);
        if (scale > 0.0001f)
        {
            axis.X = q.X / scale;
            axis.Y = q.Y / scale;
            axis.Z = q.Z / scale;
            angle = 2.0f * MathF.Acos(q.W) * (180f / MathF.PI);
            Rlgl.Rotatef(angle, axis.X, axis.Y, axis.Z);
        }

        // Draw barrel as a tapered cylinder
        // Top radius, bottom radius
        float topRadius = 0.4f;
        float bottomRadius = 0.3f; // Tapered at base! Wait, tapered at top and middle? "wider at top and middle, narrower at base".
        // Let's use standard cylinder but slightly smaller bottom radius

        // Raylib DrawCylinder draws from origin upward (wait, usually it's from center).
        // Actually, DrawCylinder takes startPos, endPos, startRadius, endRadius, slices, color.

        // However, we rotated the entire transform matrix above.
        // So we can draw along the Y axis in local space.
        // A barrel of height 2 centered at origin means Y from -1 to 1.
        Vector3 startPos = new Vector3(0, -GameConfig.BarrelHeight / 2f, 0); // Bottom
        Vector3 endPos = new Vector3(0, GameConfig.BarrelHeight / 2f, 0);   // Top

        Raylib.DrawCylinderEx(startPos, endPos, bottomRadius, topRadius, 16, Color.Blue);
        Raylib.DrawCylinderWiresEx(startPos, endPos, bottomRadius, topRadius, 16, Color.DarkBlue);

        Rlgl.PopMatrix();
    }
}
