namespace Horror.Gameplay.Content;

using System.Collections.Generic;
using System.IO;
using Godot;
using Horror.Framework.Modules;
using Horror.Gameplay.Items;
using Horror.Gameplay.Objectives;
using Horror.Gameplay.Weapons;
using Horror.Logic.Combat;
using Horror.Logic.Content;

public sealed class ContentModule : GameModule
{
  public const string ITEM_CATALOG_PATH = "uid://dt37o1eim327l";
  public const string OBJECTIVE_CATALOG_PATH = "uid://cwj2gxfjmh1l6";
  public const string WEAPON_CATALOG_PATH = "uid://cfbpf6t8hugt";

  public override string Name => "Контент";
  public override int Order => 25;

  public override void RegisterServices(ModuleContext context)
  {
    var items = Load<ItemCatalog>(ITEM_CATALOG_PATH);
    var objectives = Load<ObjectiveCatalog>(OBJECTIVE_CATALOG_PATH);
    var weapons = Load<WeaponCatalog>(WEAPON_CATALOG_PATH);

    // Publish only after every cross-reference resolves.
    Validate(items, objectives, weapons);
    context.Services.RegisterApp(items);
    context.Services.RegisterApp(objectives);
    context.Services.RegisterApp(weapons);
  }

  private static T Load<T>(string uid) where T : Resource
    => GD.Load<T>(uid) ?? throw new InvalidDataException($"{typeof(T).Name}: {uid}");

  internal static void Validate(ItemCatalog items, ObjectiveCatalog objectives, WeaponCatalog weapons)
  {
    var itemIndex = items.Index;
    foreach (var item in items.Items)
    {
      if (item.MaxStack < 1)
      {
        throw new InvalidDataException($"{items.ResourcePath}[{item.Id}].MaxStack: {item.MaxStack}");
      }
    }

    var objectiveIds = new HashSet<string>(System.StringComparer.Ordinal);
    foreach (var objective in objectives.Objectives)
    {
      if (objective is null || string.IsNullOrWhiteSpace(objective.Id) || !objectiveIds.Add(objective.Id))
      {
        throw new InvalidDataException($"{objectives.ResourcePath}[{objectiveIds.Count}].Id is missing or duplicated");
      }

      var rules = (string.IsNullOrWhiteSpace(objective.RequiredItemId) ? 0 : 1)
        + (string.IsNullOrWhiteSpace(objective.RequiredEnemyKind) ? 0 : 1)
        + (string.IsNullOrWhiteSpace(objective.RequiredFlag) ? 0 : 1);
      Check(rules == 1, objectives.ResourcePath, objective.Id);
      if (!string.IsNullOrEmpty(objective.RequiredItemId))
      {
        itemIndex.Require(new(objective.RequiredItemId), $"{objectives.ResourcePath}[{objective.Id}].RequiredItemId");
      }
    }

    var loadout = new ContentIndex<WeaponDefinition>(weapons.ResourcePath, weapons.Weapons, entry => entry.Id);
    loadout.Require(new(weapons.StartingWeaponId), $"{weapons.ResourcePath}.StartingWeaponId");
    foreach (var weapon in weapons.Weapons)
    {
      var source = $"{weapons.ResourcePath}[{weapon.Id}]";
      var melee = weapon.Melee ?? weapons.Unarmed;
      if (melee is not null)
      {
        ValidateMelee(melee);
      }

      Check(System.Enum.IsDefined(weapon.Mode), source, nameof(weapon.Mode));
      Check(double.IsFinite(weapon.EquipSeconds) && weapon.EquipSeconds >= 0, source, nameof(weapon.EquipSeconds));
      if (weapon.Mode == EFireMode.None)
      {
        continue;
      }

      Check(weapon.Damage > 0 && weapon.ReserveAmmo >= 0, source, nameof(weapon.Damage));
      Check(double.IsFinite(weapon.ReloadSeconds) && weapon.ReloadSeconds > 0, source, nameof(weapon.ReloadSeconds));
      Check(weapon.MagazineSize > 0, source, nameof(weapon.MagazineSize));
      Check(weapon.Pellets > 0, source, nameof(weapon.Pellets));
      Check(weapon.JamChance is >= 0 and <= 1, source, nameof(weapon.JamChance));
      Check(float.IsFinite(weapon.Range) && weapon.Range > 0, source, nameof(weapon.Range));
      Check(float.IsFinite(weapon.FireInterval) && weapon.FireInterval > 0, source, nameof(weapon.FireInterval));
    }
  }

  internal static void ValidateMelee(MeleeDefinition melee)
  {
    var source = $"{melee.ResourcePath}[{melee.Id}]";
    Check(float.IsFinite(melee.Range) && melee.Range > 0, source, nameof(melee.Range));
    Check(melee.ArcDegrees is > 0 and <= 360, source, nameof(melee.ArcDegrees));
    Check(melee.LightDamage > 0 && melee.HeavyDamage > 0, source, nameof(melee.LightDamage));
    Check(melee.ComboSteps > 0, source, nameof(melee.ComboSteps));
    Check(melee.BlockDamageFactor is >= 0 and <= 1, source, nameof(melee.BlockDamageFactor));
    foreach (var value in new[] { melee.LightWindup, melee.HeavyWindup, melee.LightRecovery, melee.HeavyRecovery,
      melee.StaminaLight, melee.StaminaHeavy, melee.ComboWindow, melee.StaggerSeconds, melee.ParrySeconds })
    {
      Check(double.IsFinite(value) && value >= 0, source, "TimingOrCost");
    }
  }

  private static void Check(bool valid, string source, string field)
  {
    if (!valid)
    {
      throw new InvalidDataException($"{source}.{field} is invalid");
    }
  }
}
