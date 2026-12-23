namespace Horror.Gameplay;

using System.Collections.Generic;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Objectives;
using Horror.Gameplay.Save;
using Horror.Logic;
using Horror.Logic.Combat;
using Horror.Logic.Game;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;
using Horror.Logic.Player;
using Horror.Logic.Save;
using Horror.Ui;
using Horror.UI;

/// <summary>
/// Owns the game repositories and the <see cref="GameLogic"/> state machine, and
/// wires its outputs to the world, menus and save system.
/// <para>
/// Saving is delegated to a <see cref="SaveSystem"/> filled with chunk providers,
/// so gameplay systems persist their own state without this node knowing about
/// them.
/// </para>
/// </summary>
public partial class Game : Node, IStateInfo
{
  private const double STUCK_LOADING_SECONDS = 12d;

  private readonly GameRepo _gameRepo = new() { CanQuickload = () => Bootstrap.Instance.QuickSaves.HasQuicksave };
  private SaveDocument? _checkpoint;
  private readonly PlayerRepo _playerRepo = new();
  private readonly GameLogic _logic = new();
  private readonly SaveSystem _saveSystem = new();
  private readonly SessionChunkProvider _sessionChunk = new();

  private InventoryRepo _inventoryRepo = null!;
  private ObjectiveRepo _objectiveRepo = null!;
  private InteractionRepo _interactionRepo = null!;
  private Horror.Logic.Narrative.NarrativeSession _narrative = null!;
  private CombatRepo _combatRepo = null!;

  private GameLogic.IBinding _binding = null!;
  private GameLogic.State _state = null!;

  [Export] private World _world = null!;
  [Export] private Hud _hud = null!;
  [Export] private MainMenu _mainMenu = null!;
  [Export] private PauseMenu _pauseMenu = null!;

  private double _stuckSeconds;
  private bool _captureThumbnailOnNextFrame;
  private string _pendingThumbnailSlot = string.Empty;
  private bool _hudRequestedVisible;

  public string StateLabel { get; private set; } = nameof(GameLogic.State.Standby);

  public override void _EnterTree()
  {
    var services = Bootstrap.Instance.Services;
    // Clear session flags before World instantiates pickups and doors.
    _gameRepo.Starting += OnNewRunStarting;
    var menu = new Horror.Logic.Menu.MainMenuRepo();
    var store = new Horror.UI.Menu.MenuSettingsStore();
    menu.Settings.CopyFrom(store.Load());
    services.Register(menu);
    services.Register(new Horror.UI.Menu.SettingsAutosave(store, menu.Settings));
    services.Register(_sessionChunk.Rules);
    services.Register<IGameRepo>(_gameRepo);
    services.Register<IPlayerRepo>(_playerRepo);
    services.Register<ISaveSystem>(_saveSystem);
    _narrative = new(services.Get<Horror.Gameplay.Narrative.NarrativeModule>().Catalog, Bootstrap.Instance.Events,
      () => _sessionChunk.Rules.Setup.Seed);
    services.RegisterScene(_narrative);

    // Session systems: created here so every child scene can resolve them, and
    // registered in the scene scope so they are dropped with the scene.
    _interactionRepo = new InteractionRepo();
    var items = services.Get<Items.ItemCatalog>();
    _inventoryRepo = new InventoryRepo(Bootstrap.Instance.Events, limit: id => items.Find(id)?.MaxStack ?? 0);
    _objectiveRepo = new ObjectiveRepo(Bootstrap.Instance.Events, _sessionChunk);
    _combatRepo = new CombatRepo();

    services.Register<IInteractionRepo>(_interactionRepo);
    services.Register<IInventoryRepo>(_inventoryRepo);
    services.Register<IObjectiveRepo>(_objectiveRepo);
    services.Register<ICombatRepo>(_combatRepo);
  }

  public override void _Ready()
  {
    AddToGroup("state");

    if (_world is null || _hud is null || _mainMenu is null || _pauseMenu is null)
    {
      throw new System.InvalidOperationException("Game.tscn requires World, Hud, MainMenu and PauseMenu references");
    }

    RegisterSaveChunks();
    _world.LoadFailed += OnWorldFailed;
    _gameRepo.Ready += CaptureCheckpoint;

    _binding = _logic.Bind();
    _binding
      .Handle((in GameLogic.Output.QuitGame output) => OnQuitGame())
      .Handle((in GameLogic.Output.UpdateVisibility output) => OnHudVisibilityChanged(output.Visible))
      .Handle((in GameLogic.Output.SetPauseMode output) => OnPauseModeChanged(output.Paused))
      .Handle((in GameLogic.Output.SaveGame output) => OnSave(output.SaveName))
      .Handle((in GameLogic.Output.LoadGame output) => OnLoad(output.SaveName))
      .Handle((in GameLogic.Output.DeleteSave output) => OnDelete(output.SaveName))
      .Handle((in GameLogic.Output.Autosave output) => OnSave(SaveManager.AutosaveSlot))
      .Handle((in GameLogic.Output.Autoload output) => Restore(_checkpoint, true))
      .Handle((in GameLogic.Output.Quicksave output) => OnQuicksave())
      .Handle((in GameLogic.Output.Quickload output) => OnQuickload())
      .Handle((in GameLogic.Output.GameOver output) => OnGameOver());

    _binding.When<GameLogic.State>(state =>
    {
      _state = state;
      StateLabel = state.GetType().Name;
      Bootstrap.Instance.Logger.Log($"Состояние игры: {StateLabel}");
      DebugOutput.Log("[DEBUG] Game state changed: " + StateLabel);
      ApplyMenuVisibility(state is GameLogic.State.Standby);
      if (state is GameLogic.State.InGame.Paused { IsPlayerPause: true })
      {
        _pauseMenu.Open();
      }
      else
      {
        _pauseMenu.Close();
      }
    });

    _logic.Set(new GameLogic.Data());
    _logic.Set<IGameRepo>(_gameRepo);
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Start();

    Bootstrap.Instance.Options.Changed += ApplyHudVisibility;
  }

  /// <summary>
  /// Publishes this session's save chunks to the container, then fills the save
  /// system from everything published. A system that publishes its own provider —
  /// <see cref="World"/> does, for the level it owns — is picked up without this file
  /// changing, which is what <c>AGENTS.md</c> rule 3 asks for. Capture order comes
  /// from the providers themselves.
  /// </summary>
  private void RegisterSaveChunks()
  {
    var services = Bootstrap.Instance.Services;

    services.Contribute<ISaveChunkProvider>(new PlayerChunkProvider(_playerRepo, _world));
    services.Contribute<ISaveChunkProvider>(_sessionChunk);
    services.Contribute<ISaveChunkProvider>(_narrative);
    services.Contribute<ISaveChunkProvider>(new InventoryChunkProvider(_inventoryRepo));
    services.Contribute<ISaveChunkProvider>(new ObjectiveChunkProvider(_objectiveRepo));
    services.Contribute<ISaveChunkProvider>(new WeaponChunkProvider(_combatRepo, ConfigureWeapons));

    foreach (var provider in services.GetAll<ISaveChunkProvider>())
    {
      _saveSystem.Register(provider);
    }

    // One line at level load, not per frame: if a system's chunk stops being
    // registered, this is where it shows up.
    var chunkIds = new List<string>();
    foreach (var provider in _saveSystem.Providers)
    {
      chunkIds.Add(provider.ChunkId);
    }

    Bootstrap.Instance.Logger.Log($"Чанки сохранения: {string.Join(", ", chunkIds)}");

    InstallObjectives();
  }

  /// <summary>
  /// Registers the objectives from the content catalog and activates the ones
  /// marked as auto-start.
  /// </summary>
  private void InstallObjectives()
  {
    if (!Bootstrap.Instance.Services.TryGet<ObjectiveCatalog>(out var catalog) || catalog is null)
    {
      return;
    }

    foreach (var definition in catalog.Objectives)
    {
      if (definition is null)
      {
        continue;
      }

      if (!string.IsNullOrWhiteSpace(definition.RequiredEnemyKind) &&
          Bootstrap.Instance.Services.Get<Enemies.IEnemyFactory>().Resolve(definition.RequiredEnemyKind) is null)
      {
        throw new System.IO.InvalidDataException($"Unknown enemy: {definition.RequiredEnemyKind}");
      }

      _objectiveRepo.Register(definition.ToInfo());

      if (definition.AutoActivate)
      {
        _objectiveRepo.Activate(definition.Id);
      }
    }
  }

  /// <summary>Resets the session systems when a brand-new run starts.</summary>
  private void OnNewRunStarting()
  {
    Bootstrap.Instance.QuickSaves.Clear();
    _checkpoint = null;
    _sessionChunk.Rules.BeginStory((uint)System.Random.Shared.NextInt64(1, (long)uint.MaxValue + 1));
    _narrative.SetDefaultNextProfile();
    _saveSystem.ResetForNewGame();
    ConfigureWeapons();
  }

  private void ConfigureWeapons()
  {
    var catalog = Bootstrap.Instance.Services.Get<Weapons.WeaponCatalog>();
    _combatRepo.Configure(catalog.ToStats(_sessionChunk.Rules.Profile.AmmoMul), catalog.StartingWeaponId);
  }

  private void CaptureCheckpoint()
  {
    if (_world.HasPlayer)
    {
      _hud.SetExplorationMode(_world.ExplorationOnly);
      _checkpoint = _saveSystem.Capture();
    }
  }

  private void OnWorldFailed() => _logic.Input(new GameLogic.Input.LoadFailed(false));

  public override void _ExitTree()
  {
    Bootstrap.Instance.Options.Changed -= ApplyHudVisibility;
    _world.LoadFailed -= OnWorldFailed;
    _gameRepo.Ready -= CaptureCheckpoint;
    _gameRepo.Starting -= OnNewRunStarting;
    GetTree().Paused = false;
    _logic.Stop();
    _binding.Dispose();
    _interactionRepo.Dispose();
    _inventoryRepo.Dispose();
    _objectiveRepo.Dispose();
    _combatRepo.Dispose();
    _playerRepo.Dispose();
    _gameRepo.Dispose();
  }

  private void ApplyMenuVisibility(bool visible)
  {
    _mainMenu.Visible = visible;
    _mainMenu.ProcessMode = visible ? ProcessModeEnum.Always : ProcessModeEnum.Disabled;
    if (visible)
    {
      _world.UnloadAll();
      _hudRequestedVisible = false;
      _hud.Visible = false;
      GetViewport().GuiReleaseFocus();
    }
  }

  private void OnHudVisibilityChanged(bool visible)
  {
    _hudRequestedVisible = visible;
    ApplyHudVisibility();
  }

  private void ApplyHudVisibility()
    => _hud.Visible = _hudRequestedVisible && Bootstrap.Instance.Options.ShowHud.Value;

  public override void _UnhandledInput(InputEvent @event)
  {
    if (@event.IsActionPressed("pause")
      && _state is GameLogic.State.InGame.Playing)
    {
      _gameRepo.RequestPause();
      GetViewport().SetInputAsHandled();
      return;
    }

    if (_state is not GameLogic.State.InGame.Playing)
    {
      return;
    }

    if (@event.IsActionPressed("quicksave"))
    {
      _gameRepo.Quicksave();
      GetViewport().SetInputAsHandled();
    }
    else if (@event.IsActionPressed("quickload"))
    {
      _gameRepo.Quickload();
      GetViewport().SetInputAsHandled();
    }
  }

  private void OnPauseModeChanged(bool paused)
  {
    DebugOutput.Log("[DEBUG] OnPauseModeChanged: paused=" + paused + ", GetTree().Paused=" + GetTree().Paused);
    GetTree().Paused = paused;
  }

  private void OnSave(string slot)
  {
    if (!_sessionChunk.Rules.TrySpendSave())
    {
      Bootstrap.Instance.Logger.Warn("Лимит сохранений исчерпан.");
      return;
    }

    var document = _saveSystem.Capture();
    if (!Bootstrap.Instance.Saves.Write(slot, document))
    {
      _sessionChunk.Rules.RefundSave();
      return;
    }

    // The thumbnail is grabbed on the next idle frame: the viewport texture is
    // safe to read only after rendering has finished.
    _captureThumbnailOnNextFrame = true;
    _pendingThumbnailSlot = slot;

    _logic.Input(new GameLogic.Input.OnSaved(slot));
  }

  private void OnLoad(string slot)
  {
    var document = Bootstrap.Instance.Saves.Read(slot);
    if (Restore(document))
    {
      Bootstrap.Instance.QuickSaves.Clear();
    }
  }

  private bool Restore(SaveDocument? document, bool sameRun = false)
  {
    try
    {
      if (document?.GetChunk<WorldSaveChunk>("world") is { } world && _world.CanLoad(world.LevelName))
      {
        var spent = _sessionChunk.Rules.SavesUsed;
        _saveSystem.Restore(document);
        if (sameRun)
        {
          _sessionChunk.Rules.RetainUsage(spent);
        }

        return true;
      }

      Bootstrap.Instance.Logger.Warn("Сохранение недоступно.");
    }
    catch (System.Exception exception)
    {
      Bootstrap.Instance.Logger.Warn($"Ошибка восстановления: {exception.Message}");
    }

    _logic.Input(new GameLogic.Input.LoadFailed(_world.HasPlayer));
    return false;
  }

  private void OnQuicksave()
  {
    if (!_sessionChunk.Rules.TrySpendSave())
    {
      Bootstrap.Instance.Logger.Warn("Лимит сохранений исчерпан.");
      return;
    }

    Bootstrap.Instance.QuickSaves.Store(_saveSystem.Capture());
    Bootstrap.Instance.Logger.Log("Быстрое сохранение создано.");
  }

  private void OnQuickload() => Restore(Bootstrap.Instance.QuickSaves.Document, true);

  private void OnDelete(string slot)
  {
    if (Bootstrap.Instance.Saves.Delete(slot))
    {
      _gameRepo.BroadcastSaveDeleted(slot);
    }
  }

  public override void _Process(double delta)
  {
    if (_state is GameLogic.State.InGame.Playing && !GetTree().Paused)
    {
      _sessionChunk.PlayedSeconds += delta;
    }
    TrackStuckLoading(delta);

    if (!_captureThumbnailOnNextFrame)
    {
      return;
    }

    _captureThumbnailOnNextFrame = false;
    CaptureThumbnail(_pendingThumbnailSlot);
  }

  /// <summary>
  /// Watchdog: a level that never reports "ready" would leave the tree paused
  /// behind the blackout forever, so return to the menu after a
  /// generous timeout.
  /// </summary>
  private void TrackStuckLoading(double delta)
  {
    if (_state is not GameLogic.State.Loading)
    {
      _stuckSeconds = 0d;
      return;
    }

    _stuckSeconds += delta;
    if (_stuckSeconds < STUCK_LOADING_SECONDS)
    {
      return;
    }

    _stuckSeconds = 0d;
    Bootstrap.Instance.Logger.Warn("Загрузка уровня затянулась — прерываем её.");
    OnWorldFailed();
  }

  /// <summary>Stores a viewport screenshot as the slot thumbnail (best effort).</summary>
  private void CaptureThumbnail(string slot)
  {
    var viewport = GetViewport();
    using var image = viewport?.GetTexture()?.GetImage();
    if (image is null)
    {
      return;
    }

    image.Resize(320, 180);
    Bootstrap.Instance.Saves.WriteThumbnail(slot, image);
  }

  private void OnQuitGame()
  {
    _world.UnloadAll();
    OnHudVisibilityChanged(false);
    _playerRepo.Reset();
  }

  private void OnGameOver()
  {
    OnHudVisibilityChanged(false);
    if (_sessionChunk.Rules.Setup.Permadeath)
    {
      _checkpoint = null;
      Bootstrap.Instance.QuickSaves.Clear();
    }
  }
}
