namespace Horror.Framework.Modules;

/// <summary>Creates the full-screen fade overlay used for level loads and quitting.</summary>
public sealed class BlackoutModule : GameModule
{
  public override string Name => "Затемнение";

  public override int Order => 60;

  public override void RegisterServices(ModuleContext context)
  {
    var overlay = new BlackoutOverlay { Name = "BlackoutOverlay" };
    context.Host.AddChild(overlay);
    context.Bootstrap.Blackout = overlay;
    context.Services.RegisterApp(overlay);
  }
}
