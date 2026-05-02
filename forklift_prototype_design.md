# Forklift Prototype — Design Document
**Target reader:** AI implementation agent (Claude Code)
**Scope:** Single-player prototype establishing core forklift feel and physics

---

## Overview

A 3D physics sandbox where the player drives a single forklift around an arena, picking up and stacking barrels. This prototype validates core forklift mechanics, camera feel, and physics behaviour. It is explicitly architected to expand into a multi-player networked game in a subsequent phase without requiring structural refactoring.

---

## Tech Stack

| Concern | Library |
|---|---|
| Runtime | .NET 8 |
| Rendering + windowing | Raylib-CS |
| 3D physics | BepuPhysics2 |
| Networking (future) | LiteNetLib |
| Serialisation (future) | MessagePack-CSharp |

All libraries are available via NuGet. No other dependencies.

---

## Project Structure

Separate concerns strictly so networking can be inserted later without touching physics or rendering.

```
ForkliftGame/
├── Core/
│   ├── GameState.cs          # pure data, no engine references
│   ├── ForkliftState.cs      # position, rotation, fork height, velocity
│   ├── BarrelState.cs        # position, rotation, is-held flag
│   └── GameConfig.cs         # all tuning constants in one place
├── Physics/
│   ├── PhysicsWorld.cs       # BepuPhysics2 simulation owner
│   ├── ForkliftBody.cs       # forklift rigid body + fork constraint
│   └── BarrelBody.cs         # barrel rigid body
├── Rendering/
│   ├── Renderer.cs           # Raylib draw loop
│   ├── GameCamera.cs         # fixed camera, never moves
│   ├── ForkliftMesh.cs       # draw forklift from primitives
│   └── BarrelMesh.cs         # draw barrel from primitives
├── Input/
│   ├── IInputSource.cs       # interface: returns InputFrame each tick
│   ├── LocalKeyboardInput.cs # reads WASD + fork keys, implements IInputSource
│   └── NetworkInput.cs       # stub: implements IInputSource, currently returns empty frame
├── Network/
│   ├── INetworkManager.cs    # interface: send/receive state packets
│   ├── NullNetworkManager.cs # no-op implementation used in prototype
│   └── LiteNetLibManager.cs  # future: real implementation, not used yet
├── GameLoop.cs               # owns the tick: input → physics → sync → render
└── Program.cs                # entry point, wires everything together
```

### Wiring rule
`GameLoop` receives an `IInputSource` and an `INetworkManager` via constructor injection. In prototype mode, `Program.cs` passes `LocalKeyboardInput` and `NullNetworkManager`. Switching to networked mode means passing different implementations — nothing else changes.

---

## Game Loop

Fixed timestep physics at 60Hz, decoupled from render rate.

```
each frame:
  1. InputSource.Poll() → InputFrame
  2. PhysicsWorld.Step(InputFrame, fixedDelta)
  3. NetworkManager.Sync(GameState)   ← no-op in prototype
  4. Renderer.Draw(GameState)
```

`GameState` is a plain data snapshot extracted from BepuPhysics2 after each step. Rendering reads only from `GameState`, never from physics objects directly. This is the seam that networking slots into later — the host sends its `GameState` snapshot and the client renders it.

---

## Camera

Fixed, never moves. The player rotates their understanding of the world, not the camera.

| Property | Value |
|---|---|
| Type | Perspective |
| Position | Elevated and offset — roughly above and behind the arena |
| Target | Arena centre |
| Horizontal angle | 45° from one corner |
| Vertical angle | 40° downward tilt |
| Field of view | 50° |
| Up vector | World Y |

The camera is set once at startup and never touched again. Do not implement zoom, pan, or any dynamic camera behaviour in this prototype.

Reference feel: BombSquad. The camera watches the whole arena like a fixed spectator.

---

## Arena

Flat square floor, 20×20 units. No ramps, no ledges in the prototype. Solid invisible walls on all four sides prevent the forklift and barrels from leaving the arena. Floor and walls are static BepuPhysics2 bodies (infinite mass, no sleep).

Render the floor as a simple flat plane with a subtle grid texture so the player can read their own movement and rotation clearly. Walls are invisible — no geometry, only colliders.

---

## Forklift

### Shape
Approximate with Raylib primitives — no model file required. The body is a low rectangular box. The mast is a thin vertical slab attached to the front. The forks are two thin flat prisms extending forward from the mast base.

### Physics body
BepuPhysics2 dynamic rigid body. The body is a box collider. Forks are kinematic — they do not have independent physics bodies. The fork height is a constraint that moves a detection volume up and down along the mast. Anything the fork detection volume intersects while moving upward becomes constrained to the fork (picked up).

### Scale
Forklift body approximately 1.5 units long, 1 unit wide, 0.8 units tall. Forks extend 0.8 units forward from the mast face. This scale should feel chunky and readable from the fixed camera distance.

### Controls

| Key | Action |
|---|---|
| W | Drive forward |
| S | Drive backward |
| A | Turn left (yaw) |
| D | Turn right (yaw) |
| Up arrow / E | Raise forks |
| Down arrow / Q | Lower forks |

Movement is applied as forces and torques on the rigid body, not by setting position directly. This ensures real collision response. Tune drag values in `GameConfig` so the forklift feels immediate but not twitchy — it should feel heavy.

### Fork height
- Minimum height: ground level (forks rest just above floor)
- Maximum height: 3 units above ground
- Movement speed: configurable in `GameConfig`, start at 1.5 units/sec
- Fork height is a single float in `ForkliftState`, clamped to [0, 3]

---

## Barrels

### Shape and proportions
Barrel height: 2 units (approximately 2/3 of maximum fork height of 3 units). This ensures the forks can always get under a barrel even when the barrel is sitting on the floor.

The barrel is tapered — wider at the top and middle, narrower at the base. This is the critical property: because the base is narrower than the fork width, the forks slide under successfully from any approach angle. The player does not need to align precisely. Implement as a BepuPhysics2 cylinder or a compound shape approximating a taper. Visual taper can be achieved with a DrawCylinder call using different top and bottom radii.

### Physics
Dynamic rigid body. Relatively high mass so barrels feel weighty and do not fly around from gentle contact. High friction coefficient. When stacked, barrels should be stable at rest but tip and roll realistically when hit.

### Quantity
Spawn 8 barrels in the arena at startup at random positions, no closer than 2 units to each other or to the walls. Use a fixed random seed so the layout is reproducible across runs during development.

### Pickup behaviour
When the forks are at or below barrel base height and the forklift drives forward until the forks are under the barrel's centre of mass, the barrel registers as picked up. Implement pickup as a BepuPhysics2 weld constraint between the barrel body and the fork position. Raising the forks lifts the barrel. Lowering returns it. Driving with a barrel on the forks is allowed — the barrel moves with the forklift.

A barrel placed on top of another barrel should rest and stack. No explicit stacking logic is required — physics handles it.

---

## Networking Architecture (Prototype Stub)

The networking layer is built as a stub so it compiles and wires cleanly, but does nothing.

### `INetworkManager`
```csharp
public interface INetworkManager
{
    void Connect(string host, int port);
    void Disconnect();
    void SendState(GameState state);
    bool TryReceiveState(out GameState state);
    bool IsConnected { get; }
}
```

### `NullNetworkManager`
Implements `INetworkManager`. All methods are no-ops. `IsConnected` returns false. `TryReceiveState` always returns false. This is what the prototype uses.

### `IInputSource`
```csharp
public interface IInputSource
{
    InputFrame Poll();
}

public struct InputFrame
{
    public float MoveForward;   // -1 to 1
    public float TurnRight;     // -1 to 1
    public float ForkDelta;     // -1 to 1
}
```

### `LocalKeyboardInput`
Reads WASD and fork keys from Raylib, produces an `InputFrame`. This is the prototype implementation.

### `NetworkInput` (stub)
Implements `IInputSource`. Returns an empty `InputFrame` always. In the networked version this will decode received packets into `InputFrame` values.

### Future networking approach
When networking is added: one player is host. The host runs physics authoritatively. Each tick the host sends a full `GameState` snapshot to the client via LiteNetLib UDP. The client renders the received state. Client input is sent to the host and applied on the host's next tick. No client-side prediction in the first networked version — accept the latency, fix it later if needed. LiteNetLib provides reliable and unreliable channels; state snapshots go unreliable (latest wins), critical events go reliable.

---

## GameConfig

All tuning values live here as public static fields. Nothing is hardcoded elsewhere.

```csharp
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
```

---

## Prototype Success Criteria

The prototype is complete when all of the following are true:

1. The forklift drives around the arena under WASD control and feels physically weighty
2. The forks raise and lower smoothly
3. The forklift can drive under a barrel from any angle and pick it up by raising the forks
4. A carried barrel can be placed on top of another barrel and remain stacked
5. Barrels fall over and roll realistically when hit
6. The camera angle makes all of the above readable without causing disorientation
7. The project compiles and runs with `NullNetworkManager` in place with no errors

Everything else — second forklift, split controls, networking, art, UI — is out of scope.
