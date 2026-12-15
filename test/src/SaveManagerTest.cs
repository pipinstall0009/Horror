namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Logic.Save;
using Shouldly;

/// <summary>Verifies the JSON save slot round trip.</summary>
public class SaveManagerTest : TestClass
{
  private SaveManager _saves = null!;

  public SaveManagerTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup()
  {
    var logger = new GameLogger();
    _saves = new SaveManager(logger);
  }

  [Test]
  public void WriteReadDeleteRoundTrip()
  {
    const string slot = "unit_test_slot";
    var data = new SaveData
    {
      LevelName = "Level_01",
      PlayerX = 1.5f,
      PlayerY = 2f,
      PlayerZ = 3f,
      Health = 42,
      Battery = 88f,
    };

    try
    {
      _saves.Exists(slot).ShouldBeFalse();

      _saves.Write(slot, data);
      _saves.Exists(slot).ShouldBeTrue();

      var loaded = _saves.Read(slot);
      loaded.ShouldNotBeNull();
      loaded!.LevelName.ShouldBe("Level_01");
      loaded.Health.ShouldBe(42);
      loaded.Battery.ShouldBe(88f);

      _saves.Delete(slot);
      _saves.Exists(slot).ShouldBeFalse();
    }
    finally
    {
      if (_saves.Exists(slot))
      {
        _saves.Delete(slot);
      }
    }
  }

  [Test]
  public void MissingSlotReadsNull()
    => _saves.Read("definitely_missing_slot").ShouldBeNull();
}
