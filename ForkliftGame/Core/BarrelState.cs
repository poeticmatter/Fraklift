using System.Numerics;

namespace ForkliftGame.Core;

public struct BarrelState
{
    public Vector3 Position;
    public Quaternion Rotation;
    public bool IsHeld; // True if attached to the forks
}
