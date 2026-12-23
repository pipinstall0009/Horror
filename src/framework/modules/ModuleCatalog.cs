namespace Horror.Framework.Modules;

using System.Collections.Generic;
using Horror.Gameplay.Content;

/// <summary>
/// The one place that lists the framework modules. Adding a system means adding
/// a module here (and nowhere else in the boot path).
/// </summary>
public static class ModuleCatalog
{
  public static IReadOnlyList<IGameModule> CreateDefaults() => new List<IGameModule>
  {
    new LoggingModule(),
    new SceneModule(),
    new InputModule(),
    new EventsModule(),
    new AudioModule(),
    new ContentModule(),
    new Horror.Gameplay.Narrative.NarrativeModule(),
    new OptionsModule(),
    new SaveModule(),
    new BlackoutModule(),
    new ConsoleModule(),
    new DebugModule(),
    new GameplayCommandModule(),
#if RUN_TESTS
    new Horror.Tests.SessionSmokeModule(),
    new Horror.Tests.CharacterLabModule(),
#endif
  };
}
