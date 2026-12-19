namespace Horror.Tests;

using System.Threading.Tasks;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Logic.Audio;
using Shouldly;

public sealed class AudioManagerTest : TestClass
{
  private readonly Node _scene;

  public AudioManagerTest(Node scene) : base(scene)
  {
    _scene = scene;
  }

  [Test]
  public void EnemyCuesAreImported()
  {
    foreach (var cue in new[] { "enemy_head_hit", "enemy_hurt", "enemy_death" })
    {
      GD.Load<AudioStream>($"res://assets/audio/sfx/{cue}.wav").GetLength().ShouldBeGreaterThan(0);
    }
  }

  [Test]
  public async Task VoicesAreBoundedAndReleasedOnShutdown()
  {
    var host = new Node();
    _scene.AddChild(host);
    try
    {
      var repo = new AudioRepo();
      using var audio = new AudioManager(host, new GameLogger(), repo);
      for (var index = 0; index < AudioManager.VOICES_PER_BUS + 1; index++)
      {
        repo.PlaySfx("weapon_switch");
        repo.PlaySfx3D("weapon_switch", index, 0, 0);
      }

      host.GetChildCount().ShouldBe((2 * AudioManager.VOICES_PER_BUS) + 2);
      var flat = host.GetNode<AudioStreamPlayer>("SfxPlayer0");
      var positional = host.GetNode<AudioStreamPlayer3D>("Sfx3DPlayer0");
      flat.Stream.ShouldNotBeNull();
      positional.Stream.ShouldNotBeNull();
      positional.GlobalPosition.X.ShouldBe((float)AudioManager.VOICES_PER_BUS);
      audio.Dispose();
      repo.PlaySfx("weapon_switch");
      repo.PlaySfx3D("weapon_switch", 0, 0, 0);
      flat.Stream.ShouldBeNull();
      positional.Stream.ShouldBeNull();

      // The audio thread releases stopped playbacks on a subsequent mix.
      await _scene.ToSignal(_scene.GetTree().CreateTimer(0.15), SceneTreeTimer.SignalName.Timeout);
    }
    finally
    {
      host.QueueFree();
    }
  }
}
