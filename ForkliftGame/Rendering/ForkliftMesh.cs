using System.Numerics;
using Raylib_cs;
using ForkliftGame.Core;

namespace ForkliftGame.Rendering;

public static class ForkliftMesh
{
    public static void Draw(ForkliftState state)
    {
        Rlgl.PushMatrix();

        // Apply position and rotation
        // Raylib expects rotation angle + axis or just matrix
        // We'll use a translation and then a rotation matrix or quaternion
        Rlgl.Translatef(state.Position.X, state.Position.Y, state.Position.Z);

        // Raylib uses angle/axis for easy rotation
        var axis = Vector3.Zero;
        float angle = 0;
        // Simple quaternion to axis angle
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

        // Draw chassis (1 wide, 0.8 tall, 1.5 long)
        Raylib.DrawCube(Vector3.Zero, 1f, 0.8f, 1.5f, Color.Yellow);
        Raylib.DrawCubeWires(Vector3.Zero, 1f, 0.8f, 1.5f, Color.Black);

        // Draw mast (thin vertical slab attached to front)
        // Chassis front is at Z = +0.75
        Vector3 mastPos = new Vector3(0, 1.5f - 0.4f, 0.75f + 0.1f);
        Raylib.DrawCube(mastPos, 1f, 3f, 0.2f, Color.DarkGray);

        // Draw forks
        // Fork height goes from 0 to 3 relative to ground, meaning relative to mast base
        // Wait, mast base is around Y = -0.4 relative to chassis center
        float forkY = state.ForkHeight - 0.4f;

        // Fork base attached to mast
        Vector3 forkBasePos = new Vector3(0, forkY, 0.75f + 0.2f);
        Raylib.DrawCube(forkBasePos, 1f, 0.1f, 0.2f, Color.Black);

        // Two forks extending forward
        Vector3 forkLeftPos = new Vector3(-0.4f, forkY, 0.75f + 0.2f + 0.4f);
        Vector3 forkRightPos = new Vector3(0.4f, forkY, 0.75f + 0.2f + 0.4f);

        Raylib.DrawCube(forkLeftPos, 0.1f, 0.05f, 0.8f, Color.Gray);
        Raylib.DrawCube(forkRightPos, 0.1f, 0.05f, 0.8f, Color.Gray);

        Rlgl.PopMatrix();
    }
}
