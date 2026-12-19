namespace Horror.Framework.Modules;

using Horror.Logic.Options;

/// <summary>
/// Owns the options repository, its disk store and the applier that pushes
/// values into the engine. Applies immediately, but debounces disk writes so
/// dragging a slider does not rewrite options.json on every tick.
/// </summary>
public sealed class OptionsModule : GameModule
{
  private const double SAVE_DELAY = 0.3;

  private OptionsRepo? _options;
  private OptionsStore? _store;
  private OptionsApplier? _applier;
  private GameLogger? _logger;

  private bool _savePending;
  private bool _persistBlocked;
  private double _elapsed;

  public override string Name => "Настройки";

  public override int Order => 40;

  public override void RegisterServices(ModuleContext context)
  {
    var options = new OptionsRepo();
    var store = new OptionsStore(context.Logger);
    var applier = new OptionsApplier(context.Bootstrap.Audio);

    context.Bootstrap.Options = options;
    context.Bootstrap.OptionsStore = store;
    context.Bootstrap.OptionsApplier = applier;

    context.Services.RegisterApp<IOptionsRepo>(options);
    context.Services.RegisterApp(store);
    context.Services.RegisterApp(applier);
  }

  public override void Initialize(ModuleContext context)
  {
    _options = context.Bootstrap.Options;
    _store = context.Bootstrap.OptionsStore;
    _applier = context.Bootstrap.OptionsApplier;
    _logger = context.Logger;

    var stored = _store.Load();
    if (stored is null)
    {
      // The file is there but unreadable. Defaults are used for this run, but they
      // must never be written over it — that is how a player's settings vanish.
      _persistBlocked = true;
      context.Logger.Warn("Настройки не прочитаны — файл оставлен без изменений.");
    }
    else
    {
      _options.Apply(stored);
    }

    _applier.Apply(_options.ToSnapshot());
    _options.Changed += OnChanged;
  }

  public override void RegisterCommands(GameConsole console, ModuleContext context)
  {
    console.RegisterCommand("fov", args =>
    {
      if (_options is null)
      {
        return;
      }

      if (args.Length == 0 || !float.TryParse(args[0], out var fov))
      {
        context.Logger.Log($"Угол обзора: {_options.FieldOfView.Value:0}.");
        return;
      }

      _options.SetFieldOfView(fov);
      context.Logger.Log($"Угол обзора: {_options.FieldOfView.Value:0}.");
    }, "fov <градусы> — угол обзора");

    console.RegisterCommand("fullscreen", _ =>
    {
      var settings = context.Services.Get<Horror.Logic.Menu.MainMenuRepo>().Settings;
      settings.Window = settings.Window == Horror.Logic.Menu.MenuWindowMode.Fullscreen
        ? Horror.Logic.Menu.MenuWindowMode.Windowed : Horror.Logic.Menu.MenuWindowMode.Fullscreen;
      Horror.UI.Menu.MenuSettingsApplier.Apply(settings, context.Host.GetViewport());
      context.Services.Get<Horror.UI.Menu.SettingsAutosave>().MarkDirty();
    });
  }

  public override void Process(double delta)
  {
    if (!_savePending)
    {
      return;
    }

    _elapsed += delta;
    if (_elapsed >= SAVE_DELAY)
    {
      Flush();
    }
  }

  /// <summary>Writes the current options to disk immediately.</summary>
  public void Flush()
  {
    _savePending = false;
    _elapsed = 0d;

    if (_persistBlocked)
    {
      // Never overwrite a settings file that could not be read.
      return;
    }

    if (_options is not null && _store is not null && !_store.Save(_options.ToSnapshot()))
    {
      _savePending = true;
      _logger?.Warn("Настройки не записаны — изменения будут потеряны при выходе.");
    }
  }

  private void OnChanged()
  {
    if (_options is null || _applier is null)
    {
      return;
    }

    // Apply immediately (volumes, window mode); persist later.
    _applier.Apply(_options.ToSnapshot());
    _savePending = true;
    _elapsed = 0d;
  }

  public override void Dispose()
  {
    base.Dispose();
    _options?.Changed -= OnChanged;

    Flush();
    _options?.Dispose();
    _options = null;
    _store = null;
    _applier = null;
  }
}
