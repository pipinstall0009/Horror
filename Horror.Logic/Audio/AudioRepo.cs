namespace Horror.Logic.Audio;

using System;

/// <summary>
/// Audio requests emitted by gameplay code. The framework layer owns the actual
/// players, so logic stays engine-agnostic.
/// </summary>
public interface IAudioRepo
{
  event Action<string, float>? MusicRequested;
  event Action? MusicStopRequested;
  event Action<string, float>? SfxRequested;

  void PlayMusic(string trackName, float fadeSeconds = 1f);
  void StopMusic();
  void PlaySfx(string soundName, float volumeDb = 0f);
}

public class AudioRepo : IAudioRepo
{
  public event Action<string, float>? MusicRequested;
  public event Action? MusicStopRequested;
  public event Action<string, float>? SfxRequested;

  public void PlayMusic(string trackName, float fadeSeconds = 1f)
    => MusicRequested?.Invoke(trackName, fadeSeconds);

  public void StopMusic() => MusicStopRequested?.Invoke();

  public void PlaySfx(string soundName, float volumeDb = 0f)
    => SfxRequested?.Invoke(soundName, volumeDb);
}
