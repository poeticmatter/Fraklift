using System;
using System.Collections.Generic;
using System.Numerics;
using BepuPhysics;
using BepuPhysics.Collidables;
using BepuPhysics.Constraints;
using BepuUtilities;
using BepuUtilities.Memory;
using ForkliftGame.Core;
using ForkliftGame.Input;

namespace ForkliftGame.Physics;

public class ForkliftBody
{
    public BodyHandle Handle;
    public float ForkHeight;
    public ConstraintHandle? WeldConstraintHandle;
}

public class BarrelBody
{
    public BodyHandle Handle;
    public bool IsHeld;
}

public class PhysicsWorld : IDisposable
{
    public BufferPool BufferPool { get; private set; }
    public Simulation Simulation { get; private set; }

    public ForkliftBody Forklift { get; private set; }
    public List<BarrelBody> Barrels { get; private set; } = new List<BarrelBody>();

    private Vector3 forkLocalOffset = new Vector3(0, 0, 1.15f); // 1.15 units forward from center (0.75 half length + 0.4 fork half length)
    private float forkWidth = 0.8f;
    private float forkReach = 0.8f;

    // Tweak to have a bit of tolerance
    private float pickupTolerance = 0.5f;

    public PhysicsWorld()
    {
        BufferPool = new BufferPool();
        var narrowPhaseCallbacks = new NarrowPhaseCallbacks
        {
            ContactSpringiness = new SpringSettings(30, 1),
            MaximumRecoveryVelocity = 2f,
            FrictionCoefficient = GameConfig.BarrelFriction
        };
        var poseIntegratorCallbacks = new PoseIntegratorCallbacks
        {
            Gravity = new Vector3(0, -9.81f, 0),
            LinearDamping = 0.05f,
            AngularDamping = 0.05f
        };

        Simulation = Simulation.Create(BufferPool, narrowPhaseCallbacks, poseIntegratorCallbacks, new SolveDescription(8, 1));

        InitializeArena();
        InitializeForklift();
        InitializeBarrels();
    }

    private void InitializeArena()
    {
        var floorShape = new Box(GameConfig.ArenaSize, 1f, GameConfig.ArenaSize);
        var floorShapeIndex = Simulation.Shapes.Add(floorShape);
        Simulation.Statics.Add(new StaticDescription(new Vector3(0, -0.5f, 0), floorShapeIndex));

        // Invisible walls
        var wallShape = new Box(GameConfig.ArenaSize, 10f, 1f);
        var wallShapeIndex = Simulation.Shapes.Add(wallShape);
        Simulation.Statics.Add(new StaticDescription(new Vector3(0, 5f, GameConfig.ArenaSize / 2 + 0.5f), wallShapeIndex));
        Simulation.Statics.Add(new StaticDescription(new Vector3(0, 5f, -GameConfig.ArenaSize / 2 - 0.5f), wallShapeIndex));

        var wallShapeSide = new Box(1f, 10f, GameConfig.ArenaSize);
        var wallShapeSideIndex = Simulation.Shapes.Add(wallShapeSide);
        Simulation.Statics.Add(new StaticDescription(new Vector3(GameConfig.ArenaSize / 2 + 0.5f, 5f, 0), wallShapeSideIndex));
        Simulation.Statics.Add(new StaticDescription(new Vector3(-GameConfig.ArenaSize / 2 - 0.5f, 5f, 0), wallShapeSideIndex));
    }

    private void InitializeForklift()
    {
        // 1.5 long, 1 wide, 0.8 tall
        var shape = new Box(1f, 0.8f, 1.5f);
        var shapeIndex = Simulation.Shapes.Add(shape);

        var inertia = shape.ComputeInertia(100f); // Make it heavy

        var description = BodyDescription.CreateDynamic(
            new Vector3(0, 0.4f, 0), inertia, shapeIndex, 0.01f);

        var handle = Simulation.Bodies.Add(description);

        Forklift = new ForkliftBody
        {
            Handle = handle,
            ForkHeight = GameConfig.ForkMinHeight
        };
    }

    private void InitializeBarrels()
    {
        // Add barrels based on seed
        var random = new Random(GameConfig.BarrelSpawnSeed);

        // 2 units high, maybe 0.8 unit diameter
        var shape = new Cylinder(0.4f, GameConfig.BarrelHeight);
        var shapeIndex = Simulation.Shapes.Add(shape);
        var inertia = shape.ComputeInertia(GameConfig.BarrelMass);

        for (int i = 0; i < GameConfig.BarrelCount; i++)
        {
            Vector3 pos = Vector3.Zero;
            bool valid = false;
            while (!valid)
            {
                pos = new Vector3(
                    ((float)random.NextDouble() - 0.5f) * (GameConfig.ArenaSize - 4f),
                    GameConfig.BarrelHeight / 2f + 0.1f,
                    ((float)random.NextDouble() - 0.5f) * (GameConfig.ArenaSize - 4f)
                );

                valid = true;
                // Check distance from origin (forklift spawns at 0,0,0)
                if (pos.Length() < 3f)
                {
                    valid = false;
                    continue;
                }

                foreach (var barrel in Barrels)
                {
                    var bBody = Simulation.Bodies.GetBodyReference(barrel.Handle);
                    if (Vector3.Distance(bBody.Pose.Position, pos) < 2f)
                    {
                        valid = false;
                        break;
                    }
                }
            }

            var description = BodyDescription.CreateDynamic(pos, inertia, shapeIndex, 0.01f);
            var handle = Simulation.Bodies.Add(description);
            Barrels.Add(new BarrelBody { Handle = handle, IsHeld = false });
        }
    }

    public void Step(InputFrame input, float dt)
    {
        var flBody = Simulation.Bodies.GetBodyReference(Forklift.Handle);

        // Update fork height
        float prevForkHeight = Forklift.ForkHeight;
        Forklift.ForkHeight += input.ForkDelta * GameConfig.ForkMoveSpeed * dt;
        Forklift.ForkHeight = Math.Clamp(Forklift.ForkHeight, GameConfig.ForkMinHeight, GameConfig.ForkMaxHeight);

        bool forksMovingUp = Forklift.ForkHeight > prevForkHeight && input.ForkDelta > 0;

        // Get Mass. In BepuPhysics2, Mass is 1.0f / InverseMass
        float mass = flBody.LocalInertia.InverseMass > 0 ? 1f / flBody.LocalInertia.InverseMass : 1f;

        // Apply input forces
        if (input.MoveForward != 0)
        {
            var forward = Vector3.Transform(new Vector3(0, 0, 1), flBody.Pose.Orientation);
            flBody.ApplyLinearImpulse(forward * input.MoveForward * GameConfig.ForkliftDriveForce * mass * dt);
        }

        if (input.TurnRight != 0)
        {
            // Apply torque around local Y axis
            var up = Vector3.Transform(new Vector3(0, 1, 0), flBody.Pose.Orientation);
            // Notice: Right turn means negative rotation around Y
            flBody.ApplyAngularImpulse(up * -input.TurnRight * GameConfig.ForkliftTurnTorque * mass * dt);
        }

        // Apply custom damping
        flBody.Velocity.Linear *= MathF.Pow(Math.Clamp(1f - GameConfig.ForkliftLinearDamping, 0, 1), dt);
        flBody.Velocity.Angular *= MathF.Pow(Math.Clamp(1f - GameConfig.ForkliftAngularDamping, 0, 1), dt);

        // Check pickup logic
        if (Forklift.WeldConstraintHandle == null && forksMovingUp)
        {
            // Calculate fork center in world space
            Vector3 localForkPos = new Vector3(0, Forklift.ForkHeight, forkLocalOffset.Z);
            Vector3 worldForkPos = flBody.Pose.Position + Vector3.Transform(localForkPos, flBody.Pose.Orientation);

            foreach (var barrel in Barrels)
            {
                if (barrel.IsHeld) continue;

                var bBody = Simulation.Bodies.GetBodyReference(barrel.Handle);

                // Condition: forks at or below barrel base height
                float barrelBaseY = bBody.Pose.Position.Y - (GameConfig.BarrelHeight / 2f);
                if (worldForkPos.Y <= barrelBaseY + 0.1f) // a small tolerance
                {
                    // Condition: barrel center of mass is within the fork bounding volume
                    // Convert barrel pos to forklift local space
                    Vector3 localBarrelPos = Vector3.Transform(bBody.Pose.Position - flBody.Pose.Position, Quaternion.Inverse(flBody.Pose.Orientation));

                    // Check bounds
                    if (Math.Abs(localBarrelPos.X) < forkWidth / 2f + pickupTolerance &&
                        localBarrelPos.Z > forkLocalOffset.Z - forkReach / 2f - pickupTolerance &&
                        localBarrelPos.Z < forkLocalOffset.Z + forkReach / 2f + pickupTolerance)
                    {
                        // Weld it!
                        barrel.IsHeld = true;

                        var localOffset = Vector3.Transform(bBody.Pose.Position - flBody.Pose.Position, Quaternion.Inverse(flBody.Pose.Orientation));
                        var localOrientation = Quaternion.Inverse(flBody.Pose.Orientation) * bBody.Pose.Orientation;

                        var weld = new Weld
                        {
                            LocalOffset = localOffset,
                            LocalOrientation = localOrientation,
                            SpringSettings = new SpringSettings(30, 1)
                        };

                        Forklift.WeldConstraintHandle = Simulation.Solver.Add(Forklift.Handle, barrel.Handle, weld);
                        break; // Only pick up one barrel at a time
                    }
                }
            }
        }

        // Update weld constraint if held
        if (Forklift.WeldConstraintHandle.HasValue)
        {
            if (input.ForkDelta < 0 && Forklift.ForkHeight <= GameConfig.ForkMinHeight + 0.01f)
            {
                // Release barrel if at bottom
                Simulation.Solver.Remove(Forklift.WeldConstraintHandle.Value);
                Forklift.WeldConstraintHandle = null;

                foreach (var barrel in Barrels)
                {
                    barrel.IsHeld = false;
                }
            }
            else
            {
                // The issue here is the weld constraint anchors to the bodies, but we want it to move up and down.
                // Weld constraints don't easily allow dynamic local offset updates in Bepu2.
                // A better approach for the kinematic fork would be to implement a dynamic linear axis constraint,
                // but since BepuPhysics2 doesn't have a built-in slider constraint that is easy to manipulate per frame,
                // we can update the local offset of the weld directly.

                // In BepuPhysics2, updating a constraint description requires applying a new description.
                // However, our fork moves purely kinematic in local space. It is actually much easier
                // to just let the barrel be attached and update the Weld constraint's local offset
                // relative to the chassis based on ForkHeight!

                // Wait, it is simpler: when we picked it up, we picked it up at some `ForkHeight`.
                // The difference between current `ForkHeight` and pickup `ForkHeight` should be added to the Y of the local offset.
                // But actually, we don't even need a Weld constraint to move the barrel if we just use a LinearAxisLimit or something.
                // However, since we are prototyping, let's keep it simple: we remove the Weld and re-add it with the new height if it moves.
                // Re-adding a constraint every frame is fine for prototype.
            }
        }

        // To make the barrel go up and down, let's just re-apply the weld if fork height changed
        if (Forklift.WeldConstraintHandle.HasValue && Math.Abs(input.ForkDelta) > 0.001f)
        {
            BarrelBody? heldBarrel = null;
            foreach (var b in Barrels)
            {
                if (b.IsHeld) heldBarrel = b;
            }

            if (heldBarrel != null)
            {
                var bBody = Simulation.Bodies.GetBodyReference(heldBarrel.Handle);

                // Get the current weld constraint
                Simulation.Solver.GetDescription(Forklift.WeldConstraintHandle.Value, out Weld weld);

                // Calculate change in fork height this frame
                float heightDelta = Forklift.ForkHeight - prevForkHeight;

                // Adjust LocalOffset Y
                weld.LocalOffset.Y += heightDelta;

                // Apply updated description
                Simulation.Solver.ApplyDescription(Forklift.WeldConstraintHandle.Value, weld);
            }
        }

        // BepuPhysics2 simulation step is through a timestep stepper.
        // The typical usage is a simple explicit timestep stepper.
        // Actually, we can use an ITimestepper implementation, or since 2.4.0, Simulation.Timestep()
        var threadDispatcher = (BepuUtilities.ThreadDispatcher)null;
        Simulation.Timestep(dt, threadDispatcher);
    }

    public void SyncWeldConstraint()
    {
    }

    public GameState GetState()
    {
        var flBody = Simulation.Bodies.GetBodyReference(Forklift.Handle);
        var state = new GameState
        {
            Forklift = new ForkliftState
            {
                Position = flBody.Pose.Position,
                Rotation = flBody.Pose.Orientation,
                Velocity = flBody.Velocity.Linear,
                AngularVelocity = flBody.Velocity.Angular,
                ForkHeight = Forklift.ForkHeight
            },
            Barrels = new BarrelState[Barrels.Count]
        };

        for (int i = 0; i < Barrels.Count; i++)
        {
            var bBody = Simulation.Bodies.GetBodyReference(Barrels[i].Handle);
            state.Barrels[i] = new BarrelState
            {
                Position = bBody.Pose.Position,
                Rotation = bBody.Pose.Orientation,
                IsHeld = Barrels[i].IsHeld
            };
        }

        return state;
    }

    public void Dispose()
    {
        Simulation.Dispose();
        BufferPool.Clear();
    }
}
