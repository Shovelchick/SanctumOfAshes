using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SanctumOfAshes.Core;
using SanctumOfAshes.Gameplay;
using SanctumOfAshes.Graphics;
using SanctumOfAshes.World;

namespace SanctumOfAshes;

public sealed class ArpgGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly InputState _input = new();

    private AudioSynth? _audio;
    private ArenaMap? _map;
    private IsometricCamera? _camera;
    private CombatSystem? _combat;
    private WorldRenderer? _worldRenderer;
    private HudRenderer? _hudRenderer;

    private GameScreenState _screenState = GameScreenState.Title;
    private bool _inventoryOpen;
    private float _totalTime;

    public ArpgGame()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = GameConfig.DefaultWidth,
            PreferredBackBufferHeight = GameConfig.DefaultHeight,
            PreferMultiSampling = true,
            SynchronizeWithVerticalRetrace = true
        };

        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = GameConfig.WindowTitle;
    }

    protected override void Initialize()
    {
        _audio = new AudioSynth();
        _map = new ArenaMap();
        _camera = new IsometricCamera(GraphicsDevice.Viewport);
        _combat = new CombatSystem(_map, _audio);
        _camera.SnapTo(_combat.Player.Position);

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _worldRenderer = new WorldRenderer(GraphicsDevice);
        _hudRenderer = new HudRenderer(GraphicsDevice);
    }

    protected override void Update(GameTime gameTime)
    {
        float dt = MathF.Min((float)gameTime.ElapsedGameTime.TotalSeconds, 0.05f);
        _totalTime += dt;

        if (_camera is null || _combat is null || _map is null || _hudRenderer is null)
        {
            base.Update(gameTime);
            return;
        }

        float groundY = _map.GetGroundHeight(_combat.Player.Position.X, _combat.Player.Position.Z);
        _input.Update(_camera, GraphicsDevice.Viewport, groundY);

        switch (_screenState)
        {
            case GameScreenState.Title:
                // Slowly orbit/breathe camera over the flaming sanctuary on the title screen
                _camera.Update(dt, new Vector3(MathF.Sin(_totalTime * 0.35f) * 3.5f, 0f, MathF.Cos(_totalTime * 0.35f) * 3.5f), GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.Space) || _input.IsLeftMousePressed)
                {
                    _screenState = GameScreenState.Playing;
                }
                break;

            case GameScreenState.Playing:
                if (_input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Paused;
                    break;
                }

                if (_input.IsKeyPressed(Keys.Tab) || _input.IsKeyPressed(Keys.I))
                {
                    _inventoryOpen = !_inventoryOpen;
                }

                if (_input.ScrollDelta != 0)
                {
                    _camera.AdjustZoom(_input.ScrollDelta / 120f);
                }

                bool uiConsumedMouse = false;
                if (_inventoryOpen && _input.IsLeftMousePressed)
                {
                    uiConsumedMouse = _hudRenderer.TryHandleInventoryClick(_input.MousePosition, _combat);
                }

                bool alive = _combat.Update(dt, _input, _camera, uiConsumedMouse);
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);

                if (!alive)
                {
                    _screenState = GameScreenState.Dead;
                }
                break;

            case GameScreenState.Paused:
                if (_input.IsKeyPressed(Keys.Escape))
                {
                    _screenState = GameScreenState.Playing;
                }
                else if (_input.IsKeyPressed(Keys.R))
                {
                    _combat.ResetRun();
                    _camera.SnapTo(_combat.Player.Position);
                    _screenState = GameScreenState.Playing;
                }
                break;

            case GameScreenState.Dead:
                _camera.Update(dt, _combat.Player.Position, GraphicsDevice.Viewport);
                if (_input.IsKeyPressed(Keys.Enter) || _input.IsKeyPressed(Keys.R) || _input.IsKeyPressed(Keys.Space))
                {
                    _combat.ResetRun();
                    _camera.SnapTo(_combat.Player.Position);
                    _screenState = GameScreenState.Playing;
                }
                break;
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(ClearOptions.Target | ClearOptions.DepthBuffer, GameConfig.FogColor, 1f, 0);

        if (_worldRenderer is not null && _hudRenderer is not null && _camera is not null && _map is not null && _combat is not null)
        {
            _worldRenderer.DrawWorld(_camera, _map, _combat, _totalTime);
            _hudRenderer.Draw(_screenState, _combat, _map, _camera, _inventoryOpen, _totalTime);
        }

        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _worldRenderer?.Dispose();
        _hudRenderer?.Dispose();
        _audio?.Dispose();
        base.UnloadContent();
    }
}
