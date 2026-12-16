namespace Horror.Framework.Modules;

using Horror.Logic.Events;

/// <summary>
/// Registers the app-wide <see cref="EventBus"/> so any layer can publish or
/// observe gameplay events without knowing about the publisher.
/// </summary>
public sealed class EventsModule : GameModule
{
  private EventBus? _bus;

  public override string Name => "Шина событий";

  public override int Order => 15;

  public override void RegisterServices(ModuleContext context)
  {
    _bus = new EventBus();
    context.Bootstrap.Events = _bus;
    context.Services.RegisterApp<IEventBus>(_bus);
  }

  public override void Dispose()
  {
    _bus?.Dispose();
    _bus = null;
  }
}
