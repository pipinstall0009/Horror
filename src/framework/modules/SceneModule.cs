namespace Horror.Framework.Modules;

/// <summary>
/// Owns <see cref="SceneManager"/> and clears scene-scoped services before a new
/// scene replaces the current one, so stale repositories can never leak across.
/// </summary>
public sealed class SceneModule : GameModule
{
  private SceneManager? _scenes;
  private IServiceRegistry? _services;

  public override string Name => "Сцены";

  public override int Order => 10;

  public override void RegisterServices(ModuleContext context)
  {
    context.Bootstrap.Scenes = new SceneManager(context.Host, context.Logger);
    context.Services.RegisterApp(context.Bootstrap.Scenes);
  }

  public override void Initialize(ModuleContext context)
  {
    _scenes = context.Bootstrap.Scenes;
    _services = context.Services;
    _scenes.SceneChangeAccepted += _services.ClearScene;
  }

  public override void Dispose()
  {
    base.Dispose();
    if (_scenes is not null && _services is not null)
    {
      _scenes.SceneChangeAccepted -= _services.ClearScene;
    }

    _scenes = null;
    _services = null;
  }
}
