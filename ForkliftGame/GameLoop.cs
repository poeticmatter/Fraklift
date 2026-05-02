using System;
using System.Diagnostics;
using ForkliftGame.Core;
using ForkliftGame.Input;
using ForkliftGame.Network;
using ForkliftGame.Physics;
using ForkliftGame.Rendering;

namespace ForkliftGame;

public class GameLoop
{
    private readonly IInputSource _inputSource;
    private readonly INetworkManager _networkManager;
    private readonly PhysicsWorld _physicsWorld;
    private readonly Renderer _renderer;

    public GameLoop(IInputSource inputSource, INetworkManager networkManager)
    {
        _inputSource = inputSource;
        _networkManager = networkManager;
        _physicsWorld = new PhysicsWorld();
        _renderer = new Renderer();
    }

    public void Run()
    {
        // Fixed timestep loop
        double t = 0.0;
        double dt = GameConfig.FixedTimestep;

        Stopwatch stopwatch = Stopwatch.StartNew();
        double currentTime = stopwatch.Elapsed.TotalSeconds;
        double accumulator = 0.0;

        while (!_renderer.ShouldClose())
        {
            double newTime = stopwatch.Elapsed.TotalSeconds;
            double frameTime = newTime - currentTime;
            // Cap frame time to prevent spiral of death
            if (frameTime > 0.25)
                frameTime = 0.25;

            currentTime = newTime;
            accumulator += frameTime;

            InputFrame input = _inputSource.Poll();

            while (accumulator >= dt)
            {
                _physicsWorld.Step(input, (float)dt);
                t += dt;
                accumulator -= dt;
            }

            GameState state = _physicsWorld.GetState();

            _networkManager.SendState(state);

            _renderer.Draw(state);
        }

        _renderer.Close();
        _physicsWorld.Dispose();
    }
}
