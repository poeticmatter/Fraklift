namespace ForkliftGame.Core;

public static class GameConfig
{
    // Forklift
    public static float ForkliftDriveForce   = 18f;
    public static float ForkliftTurnTorque   = 12f;
    public static float ForkliftLinearDamping = 4f;
    public static float ForkliftAngularDamping = 6f;

    // Forks
    public static float ForkMinHeight = 0.05f;
    public static float ForkMaxHeight = 3f;
    public static float ForkMoveSpeed = 1.5f;

    // Barrels
    public static float BarrelHeight   = 2f;
    public static float BarrelMass     = 40f;
    public static float BarrelFriction = 0.8f;

    // Arena
    public static float ArenaSize = 20f;

    // Camera
    public static float CameraFov = 50f;

    // Physics
    public static float FixedTimestep = 1f / 60f;

    // Barrels
    public static int  BarrelCount     = 8;
    public static int  BarrelSpawnSeed = 42;
}
