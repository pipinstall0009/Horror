namespace Horror.Framework.Modules;

/// <summary>Creates the F1 debug overlay.</summary>
public sealed class DebugModule : GameModule
{
  public override string Name => "Отладочная панель";

  public override int Order => 80;

  public override void RegisterServices(ModuleContext context)
  {
    var panel = new DebugPanel { Name = "DebugPanel" };
    context.Host.AddChild(panel);
    context.Bootstrap.DebugPanel = panel;
    context.Services.RegisterApp(panel);
  }
}
