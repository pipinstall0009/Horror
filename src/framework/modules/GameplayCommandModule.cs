namespace Horror.Framework.Modules;

using Horror.Gameplay;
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
    }, "enemies [on|off] — включить/выключить спавн тестовых врагов");
  }
}
