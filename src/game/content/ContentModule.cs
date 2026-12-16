namespace Horror.Gameplay.Content;

using Godot;
using Horror.Framework.Modules;
using Horror.Gameplay.Items;
using Horror.Gameplay.Objectives;
using Horror.Gameplay.Weapons;

/// <summary>
/// Loads the data-driven content catalogs (items, objectives, weapons) and
/// registers them as app services. Adding content is a new entry in a .tres file;
/// no code here changes.
/// </summary>
public sealed class ContentModule : GameModule
{
  public const string ITEM_CATALOG_PATH = "res://src/game/items/ItemCatalog.tres";
  public const string OBJECTIVE_CATALOG_PATH = "res://src/game/objectives/ObjectiveCatalog.tres";
  public const string WEAPON_CATALOG_PATH = "res://src/game/weapons/WeaponCatalog.tres";

  public override string Name => "Контент";

  public override int Order => 25;

  public override void RegisterServices(ModuleContext context)
  {
    var items = GD.Load<ItemCatalog>(ITEM_CATALOG_PATH);
    if (items is not null)
    {
      context.Services.RegisterApp(items);
    }
    else
    {
      context.Logger.Warn($"Каталог предметов не найден: {ITEM_CATALOG_PATH}");
    }

    var objectives = GD.Load<ObjectiveCatalog>(OBJECTIVE_CATALOG_PATH);
    if (objectives is not null)
    {
      context.Services.RegisterApp(objectives);
    }
    else
    {
      context.Logger.Warn($"Каталог целей не найден: {OBJECTIVE_CATALOG_PATH}");
    }

    var weapons = GD.Load<WeaponCatalog>(WEAPON_CATALOG_PATH);
    if (weapons is not null)
    {
      context.Services.RegisterApp(weapons);
    }
    else
    {
      context.Logger.Warn($"Каталог оружия не найден: {WEAPON_CATALOG_PATH}");
    }
  }
}
