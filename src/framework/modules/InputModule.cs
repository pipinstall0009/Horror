namespace Horror.Framework.Modules;

/// <summary>Loads persisted key bindings on top of the project defaults.</summary>
public sealed class InputModule : GameModule
{
  public override string Name => "Ввод";

  public override int Order => 20;

  public override void RegisterServices(ModuleContext context)
  {
    context.Bootstrap.InputBindings = new InputBindingStore(context.Logger);
    context.Services.RegisterApp(context.Bootstrap.InputBindings);
  }

  public override void Initialize(ModuleContext context)
    => context.Bootstrap.InputBindings.Apply();
}
