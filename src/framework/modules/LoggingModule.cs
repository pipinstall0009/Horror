namespace Horror.Framework.Modules;

/// <summary>Registers the shared <see cref="GameLogger"/> and its console switch.</summary>
public sealed class LoggingModule : GameModule
{
  public override string Name => "Логирование";

  public override int Order => 0;

  public override void RegisterServices(ModuleContext context)
    => context.Services.RegisterApp(context.Bootstrap.Logger);

  public override void RegisterCommands(GameConsole console, ModuleContext context)
  {
    console.RegisterCommand("debug_output", args =>
    {
      if (args.Length > 0)
      {
        DebugOutput.Enabled = args[0] is "on" or "1" or "true" or "вкл";
      }
      else
      {
        DebugOutput.Enabled = !DebugOutput.Enabled;
      }

      context.Logger.Log($"Отладочный вывод: {(DebugOutput.Enabled ? "ВКЛ" : "ВЫКЛ")}");
    }, "debug_output [on|off] — включить/выключить отладочный вывод");

    console.RegisterCommand("trace", args =>
    {
      if (args.Length > 0)
      {
        DebugOutput.Verbose = args[0] is "on" or "1" or "true" or "вкл";
      }
      else
      {
        DebugOutput.Verbose = !DebugOutput.Verbose;
      }

      context.Logger.Log($"Трассировка по кадрам: {(DebugOutput.Verbose ? "ВКЛ" : "ВЫКЛ")}");
    }, "trace [on|off] — трассировка горячих путей по кадрам");
  }
}
