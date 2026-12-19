namespace Horror.Framework;

using Godot;
using Horror.Logic.Options;

/// <summary>
/// Applies option values to the engine: window mode, vsync and audio buses.
/// </summary>
public sealed class OptionsApplier
{
  private readonly AudioManager _audio;

  public OptionsApplier(AudioManager audio)
  {
    _audio = audio;
  }

  public void Apply(OptionsSnapshot snapshot)
  {
    DisplayServer.WindowSetMode(
      snapshot.Fullscreen
        ? DisplayServer.WindowMode.Fullscreen
        : DisplayServer.WindowMode.Windowed
    );

    DisplayServer.WindowSetVsyncMode(
      snapshot.VSync
        ? DisplayServer.VSyncMode.Enabled
        : DisplayServer.VSyncMode.Disabled
    );

    _audio.ApplyVolumes(
      snapshot.MasterVolume,
      snapshot.MusicVolume,
      snapshot.SfxVolume,
      snapshot.AmbienceVolume
    );
  }
}
