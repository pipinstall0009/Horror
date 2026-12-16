namespace Horror.Tests;

using System.Collections.Generic;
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
