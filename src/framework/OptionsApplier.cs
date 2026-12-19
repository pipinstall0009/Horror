namespace Horror.Framework;

using Horror.Logic.Options;

/// <summary>
/// Applies game bus levels. Menu settings own the master bus and display.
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
    _audio.ApplyVolumes(
      snapshot.MusicVolume,
      snapshot.SfxVolume,
      snapshot.AmbienceVolume
    );
  }
}
