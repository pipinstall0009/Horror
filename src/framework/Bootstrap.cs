namespace Horror.Framework;

using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Horror.Framework.Components;
using Horror.Gameplay;
using Horror.Logic;
using Horror.Logic.Audio;
using Horror.Logic.Game;
using Horror.Logic.Options;
using Horror.Logic.Player;
using Horror.Logic.Save;
using Horror.Logic.World;
/// <summary>
/// Autoload that boots the framework: services, logging, audio, options, saves,
/// console, debug overlay and the blackout layer. It outlives scene changes, so
/// everything registered here is global for the whole application run.
/// </summary>
public partial class Bootstrap : Node
{
  public static Bootstrap Instance { get; private set; } = null!;

  public Services Services { get; } = new();
  public GameLogger Logger { get; private set; } = null!;
  public SceneManager Scenes { get; private set; } = null!;
  public SaveManager Saves { get; private set; } = null!;
  public QuickSaveStore QuickSaves { get; } = new();
  public OptionsStore OptionsStore { get; private set; } = null!;
  public OptionsRepo Options { get; private set; } = null!;
  public OptionsApplier OptionsApplier { get; private set; } = null!;
  public AudioManager Audio { get; private set; } = null!;
  public AudioRepo AudioRepo { get; } = new();
  public GameConsole Console { get; private set; } = null!;
  public InputBindingStore InputBindings { get; private set; } = null!;
  public DebugPanel DebugPanel { get; private set; } = null!;
  public BlackoutOverlay Blackout { get; private set; } = null!;
  public GameComponentManager Components { get; private set; } = null!;

  private const double OPTIONS_SAVE_DELAY = 0.3;

  private bool _quitting;
  private bool _optionsSavePending;
  private double _optionsSaveElapsed;

  public override void _EnterTree()
  {
    Instance = this;
    ProcessMode = ProcessModeEnum.Always;

    Logger = new GameLogger();
    Components = GetNode<GameComponentManager>("Components");
    Scenes = new SceneManager(this);
    Saves = new SaveManager(Logger);

    InputBindings = new InputBindingStore(Logger);
    InputBindings.Apply();

    Options = new OptionsRepo();
    OptionsStore = new OptionsStore(Logger);
    Options.Apply(OptionsStore.Load());

    Audio = new AudioManager(this, Logger, AudioRepo);
    OptionsApplier = new OptionsApplier(Audio);
    OptionsApplier.Apply(Options.ToSnapshot());

    Console = new GameConsole();
    AddChild(Console);

    DebugPanel = new DebugPanel();
    AddChild(DebugPanel);

    Blackout = new BlackoutOverlay();
    AddChild(Blackout);

    RegisterServices();

    Scenes.PreSceneChanged += OnPreSceneChanged;
    Options.Changed += OnOptionsChanged;

    Logger.Log("Фреймворк Horror готов.");
  }

  /// <summary>
  /// Registers the global services. Interfaces are used as keys so systems can
  /// resolve dependencies without knowing the concrete implementations.
  /// </summary>
  private void RegisterServices()
  {
    Services.Register(Logger);
    Services.Register(Scenes);
    Services.Register(Saves);
    Services.Register<Horror.Logic.Save.IQuickSaveStore>(QuickSaves);
    Services.Register<IOptionsRepo>(Options);
    Services.Register(OptionsApplier);
    Services.Register(Audio);
    Services.Register<IAudioRepo>(AudioRepo);
    Services.Register(Console);
  }

  public override void _Ready()
  {
    SetProcess(true);
    Console.Initialize(Logger);
    RegisterCommands();
    GetTree().AutoAcceptQuit = false;

    // Headless smoke check: jump straight into a new game once the app scene is ready.
    if (OS.GetCmdlineUserArgs().Contains("--autostart"))
    {
      _ = AutostartAsync();
    }
  }

  private async Task AutostartAsync()
  {
    for (var frame = 0; frame < 60; frame++)
    {
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
      if (Services.TryGet<IGameRepo>(out var game))
      {
        Logger.Log("Автозапуск: запрос новой игры.");
        game!.RequestStart();
        return;
      }
    }

    Logger.Warn("Автозапуск: репозиторий игры так и не появился.");
  }

  public override void _Process(double delta)
  {
    if (!_optionsSavePending)
    {
      return;
    }

    _optionsSaveElapsed += delta;
    if (_optionsSaveElapsed < OPTIONS_SAVE_DELAY)
    {
      return;
    }

    FlushOptionsSave();
  }

  public override void _Notification(int what)
  {
    if (what == NotificationWMCloseRequest)
    {
      _ = QuitGameAsync();
    }
  }

  public override void _ExitTree()
  {
    Scenes.PreSceneChanged -= OnPreSceneChanged;
    Options.Changed -= OnOptionsChanged;
    if (_optionsSavePending)
    {
      FlushOptionsSave();
    }

    Audio.Dispose();
    Options.Dispose();
  }

  /// <summary>Fades out and quits the application.</summary>
  public async Task QuitGameAsync()
  {
    if (_quitting)
    {
      return;
    }

    _quitting = true;
    FlushOptionsSave();
    await Blackout.FadeToBlackAsync(0.35f);
    GetTree().Quit();
  }

  private void OnPreSceneChanged()
  {
    Services.Clear();
    RegisterServices();
  }

  private void OnOptionsChanged()
  {
    // Apply immediately (volumes, window mode), but debounce disk writes so
    // dragging a slider does not rewrite options.json on every tick.
    OptionsApplier.Apply(Options.ToSnapshot());
    _optionsSavePending = true;
    _optionsSaveElapsed = 0d;
  }

  private void FlushOptionsSave()
  {
    _optionsSavePending = false;
    _optionsSaveElapsed = 0d;
    OptionsStore.Save(Options.ToSnapshot());
  }

  private void RegisterCommands()
  {
    Console.RegisterCommand("quit", args => { _ = QuitGameAsync(); }, "выйти из игры");

    Console.RegisterCommand("heal", _ =>
    {
      if (Services.TryGet<IPlayerRepo>(out var player))
      {
        player!.Heal(100);
        Logger.Log("Игрок исцелён.");
      }
    }, "восстановить здоровье игрока");

    Console.RegisterCommand("hurt", args =>
    {
      if (!Services.TryGet<IPlayerRepo>(out var player))
      {
        return;
      }

      var amount = args.Length > 0 && int.TryParse(args[0], out var parsed) ? parsed : 10;
      player!.Damage(amount);
      Logger.Log($"Игрок получил урон: {amount}.");
    }, "hurt <количество>");

    Console.RegisterCommand("god", _ =>
    {
      if (Services.TryGet<IPlayerRepo>(out var player))
      {
        player!.SetMaxHealth(9999);
        player.SetHealth(9999);
        Logger.Log("Режим бога включён.");
      }
    }, "сделать игрока бессмертным");

    Console.RegisterCommand("save", args =>
    {
      if (Services.TryGet<IGameRepo>(out var game))
      {
        game!.Save(args.Length > 0 ? args[0] : "manual");
      }
    }, "save [слот] — сохранить игру");

    Console.RegisterCommand("load", args =>
    {
      if (Services.TryGet<IGameRepo>(out var game))
      {
        game!.Load(args.Length > 0 ? args[0] : SaveManager.AutosaveSlot);
      }
    }, "load [слот] — загрузить игру");

    Console.RegisterCommand("saves", _ =>
    {
      foreach (var slot in Saves.List())
      {
        Logger.Log($"  {slot.Name} — {slot.LevelName} — {slot.SavedAt}");
      }
    }, "список сохранений");

    Console.RegisterCommand("level", args =>
    {
      if (!Services.TryGet<IWorldRepo>(out var world) || args.Length == 0)
      {
        Logger.Log("Использование: level <название уровня>");
        return;
      }

      world!.Transition(args[0]);
    }, "level <название> — перейти на уровень");

    Console.RegisterCommand("fps", _ =>
      Logger.Log($"FPS: {Engine.GetFramesPerSecond()}"));

    Console.RegisterCommand("enemies", args =>
    {
      var enable = args.Length == 0
        || args[0] is "on" or "1" or "вкл" or "true";

      if (Services.TryGet<IEnemySpawnController>(out var spawner))
      {
        spawner!.SetEnemiesEnabled(enable);
      }
      else
      {
        Options.SetSpawnEnemies(enable);
      }

      Logger.Log(enable ? "Спавн врагов включён." : "Спавн врагов выключен.");
    }, "enemies [on|off] — включить/выключить спавн тестовых врагов");

    Console.RegisterCommand("fov", args =>
    {
      if (args.Length == 0 || !float.TryParse(args[0], out var fov))
      {
        Logger.Log($"Угол обзора: {Options.FieldOfView.Value:0}.");
        return;
      }

      Options.SetFieldOfView(fov);
      Logger.Log($"Угол обзора: {Options.FieldOfView.Value:0}.");
    }, "fov <градусы> — угол обзора");

    Console.RegisterCommand("fullscreen", _ =>
      Options.SetFullscreen(!Options.Fullscreen.Value));

    Console.RegisterCommand("debug", _ =>
    {
      Input.ParseInputEvent(new InputEventAction
      {
        Action = "debug_toggle",
        Pressed = true,
      });
    }, "переключить отладочную панель");

    Console.RegisterCommand("debug_output", args =>
    {
      if (args.Length > 0)
      {
        DebugOutput.Enabled = args[0] is "on" or "1" or "true" or "вкл";
      }
      else
      {
        DebugOutput.Enabled = !DebugOutput.Enabled;
      }
      Logger.Log($"Отладочный вывод: {(DebugOutput.Enabled ? "ВКЛ" : "ВЫКЛ")}");
    }, "debug_output [on|off] — включить/выключить отладочный вывод в консоль");

    Console.RegisterCommand("helpme", _ =>
    {
      Logger.Log("Команды: " + string.Join(", ", Console.CommandNames));
    });
  }
}
