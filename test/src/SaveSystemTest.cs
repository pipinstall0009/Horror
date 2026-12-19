namespace Horror.Tests;

using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Save;
using Shouldly;

/// <summary>
/// Verifies that the save system drives every registered chunk provider, which is
/// what lets a new system persist state without editing the save code.
/// </summary>
public class SaveSystemTest : TestClass
{
  private sealed class FakeProvider : ISaveChunkProvider
  {
    public string ChunkId { get; }
    public int Order { get; }

    public int CaptureCalls { get; private set; }
    public int RestoreCalls { get; private set; }
    public int ResetCalls { get; private set; }

    public FakeProvider(string chunkId, int order)
    {
      ChunkId = chunkId;
      Order = order;
    }

    public void Capture(SaveDocument document)
    {
      CaptureCalls++;
      document.SetChunk(ChunkId, new WeaponSaveChunk { Ammo = Order });
    }

    public void Restore(SaveDocument document)
    {
      RestoreCalls++;
      document.GetChunk<WeaponSaveChunk>(ChunkId)?.Ammo.ShouldBe(Order);
    }

    public void ResetForNewGame() => ResetCalls++;
  }

  private SaveSystem _system = null!;

  public SaveSystemTest(Node testScene) : base(testScene) { }

  [Setup]
  public void Setup() => _system = new SaveSystem();

  private sealed class Counter(string id, int order) : ISaveChunkProvider
  {
    public string ChunkId => id;
    public int Order => order;
    public int Value { get; set; }
    public void Capture(SaveDocument document) => document.SetChunk(id, Value);
    public void ResetForNewGame() => Value = 0;
    public void Restore(SaveDocument document)
    {
      Value = document.GetChunk<int>(id);
      if (Value < 0)
      {
        throw new System.InvalidOperationException();
      }
    }
  }

  [Test]
  public void FailedRestoreRollsBackIncludingTheThrowingProvider()
  {
    var first = new Counter("a", 1) { Value = 1 };
    var second = new Counter("b", 2) { Value = 2 };
    _system.Register(first);
    _system.Register(second);
    var document = new SaveDocument();
    document.SetChunk("a", 7);
    document.SetChunk("b", -1);
    Should.Throw<System.AggregateException>(() => _system.Restore(document));
    first.Value.ShouldBe(1);
    second.Value.ShouldBe(2);
  }

  [Test]
  public void UnknownChunksSurvivePlayButNotANewRun()
  {
    var document = new SaveDocument();
    document.SetChunk("external", 7);
    _system.Restore(document);
    _system.Capture().GetChunk<int>("external").ShouldBe(7);
    _system.ResetForNewGame();
    _system.Capture().Chunks.ShouldBeEmpty();
  }

  [Test]
  public void CaptureAsksEveryProviderAndOrdersThem()
  {
    var late = new FakeProvider("late", 50);
    var early = new FakeProvider("early", 10);

    _system.Register(late);
    _system.Register(early);

    _system.Providers[0].ShouldBeSameAs(early);
    _system.Providers[1].ShouldBeSameAs(late);

    var document = _system.Capture();

    early.CaptureCalls.ShouldBe(1);
    late.CaptureCalls.ShouldBe(1);
    document.GetChunk<WeaponSaveChunk>("early")!.Ammo.ShouldBe(10);
  }

  [Test]
  public void RestoreAsksEveryProvider()
  {
    var provider = new FakeProvider("player", 10);
    _system.Register(provider);

    var document = _system.Capture();
    _system.Restore(document);

    provider.RestoreCalls.ShouldBe(1);
  }

  [Test]
  public void ResetForNewGameAsksEveryProvider()
  {
    var first = new FakeProvider("a", 10);
    var second = new FakeProvider("b", 20);

    _system.Register(first);
    _system.Register(second);

    _system.ResetForNewGame();

    first.ResetCalls.ShouldBe(1);
    second.ResetCalls.ShouldBe(1);
  }

  [Test]
  public void RegisteringTheSameChunkIdReplacesTheProvider()
  {
    var first = new FakeProvider("player", 10);
    var replacement = new FakeProvider("player", 20);

    _system.Register(first);
    _system.Register(replacement);

    _system.Providers.Count.ShouldBe(1);
    _system.Providers[0].ShouldBeSameAs(replacement);
  }

  [Test]
  public void UnregisterRemovesTheProvider()
  {
    var provider = new FakeProvider("player", 10);
    _system.Register(provider);

    _system.Unregister(provider);

    _system.Providers.ShouldBeEmpty();
  }

  [Test]
  public void CapturedDocumentKeepsTheChunkId()
  {
    _system.Register(new FakeProvider("inventory", 40));

    var document = _system.Capture();

    document.Chunks.ContainsKey("inventory").ShouldBeTrue();
  }
}
