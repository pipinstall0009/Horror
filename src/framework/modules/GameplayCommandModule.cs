namespace Horror.Framework.Modules;

using Horror.Gameplay;
using Horror.Gameplay.Combat;
using Horror.Logic.Combat;
using Horror.Logic.Game;
using Horror.Logic.Player;
using Horror.Logic.World;

/// <summary>
/// Console commands that poke at live gameplay repositories (player health, level
/// changes, test enemies). Kept apart from the framework modules because it is
/// the one place allowed to know about gameplay interfaces.
/// </summary>
public sealed class GameplayCommandModule : GameModule
{
  public override string Name => "Игровые команды";

  public override int Order => 90;

  public override void RegisterCommands(GameConsole console, ModuleContext context)
  {
    console.RegisterCommand("heal", _ =>
    {
      if (context.Services.TryGet<IPlayerRepo>(out var player))
      {
        player!.Heal(100);
        context.Logger.Log("Игрок исцелён.");
      }
    }, "восстановить здоровье игрока");

    console.RegisterCommand("hurt", args =>
    {
      if (!context.Services.TryGet<IPlayerRepo>(out var player))
      {
        return;
      }

      var amount = args.Length > 0 && int.TryParse(args[0], out var parsed) ? parsed : 10;
      player!.Damage(amount);
      context.Logger.Log($"Игрок получил урон: {amount}.");
    }, "hurt <количество>");

    console.RegisterCommand("god", _ =>
    {
      if (context.Services.TryGet<IPlayerRepo>(out var player))
      {
        player!.SetMaxHealth(9999);
        player.SetHealth(9999);
        context.Logger.Log("Режим бога включён.");
      }
    }, "сделать игрока бессмертным");

    console.RegisterCommand("level", args =>
    {
      if (!context.Services.TryGet<IWorldRepo>(out var world) || args.Length == 0)
      {
        context.Logger.Log("Использование: level <название уровня>");
        return;
      }

      world!.Transition(args[0]);
    }, "level <название> — перейти на уровень");

    console.RegisterCommand("fps", _ => context.Logger.Log($"FPS: {Godot.Engine.GetFramesPerSecond()}"));

    console.RegisterCommand("enemies", args =>
    {
      var enable = args.Length == 0 || args[0] is "on" or "1" or "вкл" or "true";

      if (context.Services.TryGet<IEnemySpawnController>(out var spawner))
      {
        spawner!.SetEnemiesEnabled(enable);
      }
      else
      {
        context.Bootstrap.Options.SetSpawnEnemies(enable);
      }

      context.Logger.Log(enable ? "Спавн врагов включён." : "Спавн врагов выключен.");
    }, "enemies [on|off] — включить/выключить врагов в уровне");

    console.RegisterCommand("weapon", args =>
    {
      if (!context.Services.TryGet<ICombatRepo>(out var combat) || combat is null)
      {
        return;
      }

      if (args.Length == 0)
      {
        foreach (var slot in combat.Slots)
        {
          var marker = slot == combat.Current ? "*" : " ";
          context.Logger.Log(
            $"{marker} {slot.Stats.Id} — {slot.Stats.DisplayName} ({slot.Ammo.Ammo.Value}/{slot.Ammo.Reserve.Value})"
          );
        }

        return;
      }

      context.Logger.Log(
        combat.Equip(args[0]) ? $"Взято оружие: {args[0]}" : $"Такого оружия нет: {args[0]}"
      );
    }, "weapon [id] — показать список оружия или взять оружие по id");

    console.RegisterCommand("ammo", args =>
    {
      if (!context.Services.TryGet<ICombatRepo>(out var combat) || combat?.Current is null)
      {
        return;
      }

      var reserve = args.Length > 0 && int.TryParse(args[0], out var parsed) ? parsed : 999;
      var magazine = combat.Current.Ammo.MagazineSize.Value;
      combat.Current.Ammo.Configure(magazine, magazine, reserve);
      context.Logger.Log($"Патроны выданы: {magazine} + {reserve}.");
    }, "ammo [запас] — полный магазин и запас патронов");

    console.RegisterCommand("kill", _ =>
    {
      var tree = context.Bootstrap.GetTree();
      if (tree is null)
      {
        return;
      }

      var killed = 0;

      foreach (var node in tree.GetNodesInGroup("enemy"))
      {
        if (node is IDamageable { IsAlive: true } target)
        {
          target.ApplyDamage(new DamageInfo(9999, "console", Godot.Vector3.Zero));
          killed++;
        }
      }

      context.Logger.Log($"Убито врагов: {killed}.");
    }, "убить всех врагов на уровне");
  }
}
