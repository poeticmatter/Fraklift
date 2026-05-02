using System.Numerics;

namespace ForkliftGame.Core;

public struct ForkliftState
{
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector3 Velocity;
    public Vector3 AngularVelocity;
    public float ForkHeight; // clamped to [0, 3] based on GameConfig
}
