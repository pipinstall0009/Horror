namespace Horror.Framework.Modules;

/// <summary>
/// Creates the developer console and registers the framework-level commands that
/// do not belong to a gameplay system (quit, debug overlay, help).
/// </summary>
public sealed class ConsoleModule : GameModule
{
  public override string Name => "Консоль";

  public override int Order => 70;

  public override void RegisterServices(ModuleContext context)
  {
    var console = new GameConsole { Name = "GameConsole" };
    context.Host.AddChild(console);
    console.Initialize(context.Logger);

    context.Bootstrap.Console = console;
    context.Services.RegisterApp(console);
  }

  public override void RegisterCommands(GameConsole console, ModuleContext context)
  {
    console.RegisterCommand("quit", _args => { _ = context.Bootstrap.QuitGameAsync(); }, "выйти из игры");

    console.RegisterCommand("debug", _ =>
    {
      Godot.Input.ParseInputEvent(new Godot.InputEventAction
      {
        Action = "debug_toggle",
        Pressed = true,
      });
    }, "переключить отладочную панель");

    console.RegisterCommand("helpme", _ =>
      context.Logger.Log("Команды: " + string.Join(", ", console.CommandNames)));
  }
}
