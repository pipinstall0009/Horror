namespace Horror.Framework;

using System.Linq;
using System.Threading.Tasks;
using Godot;
using Horror.Framework.Components;
using Horror.Framework.Modules;
using Horror.Logic.Audio;
using Horror.Logic.Events;
using Horror.Logic.Game;
using Horror.Logic.Options;
using Horror.Logic.Save;

/// <summary>
/// Autoload that boots the framework. It no longer knows how each subsystem
/// works: it builds the <see cref="ModuleHost"/> from <see cref="ModuleCatalog"/>
/// and drives the module lifecycle. Everything registered here (app-scoped
/// services) outlives scene changes for the whole application run.
/// </summary>
public partial class Bootstrap : Node
{
  public static Bootstrap Instance { get; private set; } = null!;

  // App-scoped services owned directly by the composition root.
  public Services Services { get; } = new();
  public GameLogger Logger { get; } = new();
  public QuickSaveStore QuickSaves { get; } = new();
  public AudioRepo AudioRepo { get; } = new();

  // Populated by the modules during RegisterServices.
  public SceneManager Scenes { get; internal set; } = null!;
  public SaveManager Saves { get; internal set; } = null!;
  public OptionsStore OptionsStore { get; internal set; } = null!;
  public OptionsRepo Options { get; internal set; } = null!;
  public OptionsApplier OptionsApplier { get; internal set; } = null!;
  public AudioManager Audio { get; internal set; } = null!;
  public GameConsole Console { get; internal set; } = null!;
  public InputBindingStore InputBindings { get; internal set; } = null!;
  public DebugPanel DebugPanel { get; internal set; } = null!;
  public BlackoutOverlay Blackout { get; internal set; } = null!;
  public GameComponentManager Components { get; internal set; } = null!;
  public IEventBus Events { get; internal set; } = null!;

  private ModuleHost _modules = null!;
  private ModuleContext _context = null!;
  private bool _quitting;

  public bool AutostartRequested { get; private set; }

  public override void _EnterTree()
  {
    Instance = this;
    AutostartRequested = OS.GetCmdlineUserArgs().Contains("--autostart");
    ProcessMode = ProcessModeEnum.Always;
    Components = GetNode<GameComponentManager>("Components");

    _modules = new ModuleHost(ModuleCatalog.CreateDefaults());
    _context = new ModuleContext(this);

    // Phase 1: every module creates and registers its services.
    _modules.RegisterServices(_context);
    // Phase 2: every module wires up side effects (subscriptions, files, nodes).
    _modules.Initialize(_context);

    Logger.Log("Фреймворк Horror готов.");
  }

  public override void _Ready()
  {
    SetProcess(true);

    // Phase 3: console surface. Runs after _EnterTree so the console node exists
    // and has finished its own _Ready.
    _modules.RegisterCommands(Console, _context);

    GetTree().AutoAcceptQuit = false;

    // Headless smoke check: jump straight into a new game once the app scene is ready.
    if (AutostartRequested)
    {
      _ = AutostartAsync();
    }
  }

  public override void _Process(double delta) => _modules.Process(delta);

  public override void _Notification(int what)
  {
    if (what == NotificationWMCloseRequest)
    {
      _ = QuitGameAsync();
    }
  }

  public override void _ExitTree()
  {
    // Flush before disposing so nothing pending is lost on a hard quit.
    _modules.Get<OptionsModule>().Flush();
    _modules.Dispose();
    Services.ClearAll();
    Instance = null!;
  }

  /// <summary>
  /// Reports every dependency declared with <see cref="IServiceRegistry.Require{T}"/>
  /// that is not registered yet. Call once the active scene has finished booting
  /// so a missing service is a clear log line instead of a mid-game exception.
  /// </summary>
  public void ValidateServices()
  {
    var missing = Services.Validate();
    if (missing.Count == 0)
    {
      Logger.Log("Проверка сервисов: все зависимости на месте.");
      return;
    }

    Logger.Error($"Не зарегистрированы обязательные сервисы: {string.Join(", ", missing)}");
  }

  private async Task AutostartAsync()
  {
    for (var frame = 0; frame < 60; frame++)
    {
      await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
      if (!IsInstanceValid(this) || !IsInsideTree())
      {
        return;
      }

      if (Services.TryGet<IGameRepo>(out var game))
      {
        Logger.Log("Автозапуск: запрос новой игры.");
        game!.RequestStart();
        return;
      }
    }

    Logger.Warn("Автозапуск: репозиторий игры так и не появился.");
  }

  /// <summary>Fades out and quits the application.</summary>
  public async Task QuitGameAsync()
  {
    if (_quitting)
    {
      return;
    }

    _quitting = true;
    _modules.Get<OptionsModule>().Flush();
    Audio.StopEffects();
    try
    {
      await Blackout.FadeToBlackAsync(0.35f);
    }
    catch (System.Exception exception)
    {
      Logger.Error(exception, "Ошибка затемнения при выходе.");
    }

    if (IsInstanceValid(this) && IsInsideTree())
    {
      GetTree().Quit();
    }
  }
}
