namespace Horror.Tests;

using System.Linq;
using Godot;
using Horror.Framework.Modules;
using Horror.Gameplay;
using Horror.Gameplay.Levels;
using Horror.Logic.World;

public sealed class CharacterLabModule : GameModule
{
  private ModuleContext? _context;

  public override string Name => "Character lab";

  public override void Initialize(ModuleContext context)
  {
    if (OS.GetCmdlineUserArgs().Contains("--character-lab"))
    {
      _context = context;
    }
  }

  public override void Process(double delta)
  {
    if (_context is not { } context
      || context.Host.GetTree().Root.FindChild("World", true, false) is not World { HasPlayer: true, Catalog: { } source } world
      || string.IsNullOrEmpty(world.CurrentLevelName))
    {
      return;
    }

    var catalog = new LevelCatalog { DefaultLevelId = source.DefaultLevelId };
    foreach (var level in source.Levels)
    {
      catalog.Levels.Add(level);
    }
    catalog.Levels.Add(new LevelDefinition
    {
      Id = "CharacterLab",
      DisplayName = "Проверка персонажа",
      ScenePath = "res://test/characters/CharacterLab.tscn"
    });
    catalog.Validate();
    world.Catalog = catalog;
    _context = null;
    context.Services.Get<IWorldRepo>().Transition("CharacterLab");
  }
}
