namespace Horror.Framework.Modules;

using Horror.Logic.Game;
using Horror.Logic.Save;

/// <summary>
/// Owns save slots and the in-memory quicksave, and exposes the save/load console
/// commands.
/// </summary>
public sealed class SaveModule : GameModule
{
  public override string Name => "Сохранения";

  public override int Order => 50;

  public override void RegisterServices(ModuleContext context)
  {
    context.Bootstrap.Saves = new SaveManager(context.Logger);
    context.Services.RegisterApp(context.Bootstrap.Saves);
    context.Services.RegisterApp<IQuickSaveStore>(context.Bootstrap.QuickSaves);
  }

  public override void RegisterCommands(GameConsole console, ModuleContext context)
  {
    console.RegisterCommand("save", args =>
    {
      if (context.Services.TryGet<IGameRepo>(out var game))
      {
        game!.Save(args.Length > 0 ? args[0] : "manual");
      }
      else
      {
        context.Logger.Warn("Сохранять нечего: игра не запущена.");
      }
    }, "save [слот] — сохранить игру");

    console.RegisterCommand("load", args =>
    {
      if (context.Services.TryGet<IGameRepo>(out var game))
      {
        game!.Load(args.Length > 0 ? args[0] : SaveManager.AutosaveSlot);
      }
      else
      {
        context.Logger.Warn("Загружать некуда: игра не запущена.");
      }
    }, "load [слот] — загрузить игру");

    console.RegisterCommand("saves", _ =>
    {
      foreach (var slot in context.Bootstrap.Saves.List())
      {
        context.Logger.Log($"  {slot.Name} — {slot.LevelName} — {slot.SavedAt}");
      }
    }, "список сохранений");
  }
}
