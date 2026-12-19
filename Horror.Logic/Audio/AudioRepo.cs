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

  /// <summary>One-shot sound anchored to a world point (x, y, z).</summary>
  event Action<string, float, float, float, float>? Sfx3DRequested;

  /// <summary>Looping background ambience on the Ambience bus.</summary>
  event Action<string, float>? AmbienceRequested;

  event Action? AmbienceStopRequested;

  void PlayMusic(string trackName, float fadeSeconds = 1f);
  void StopMusic();

  /// <summary>Play a one-shot SFX.</summary>
  void PlaySfx(string soundName, float volumeDb = 0f);

  /// <summary>Play a one-shot SFX at a world position.</summary>
  void PlaySfx3D(string soundName, float x, float y, float z, float volumeDb = 0f);

  /// <summary>Start looping ambience.</summary>
  void PlayAmbience(string trackName, float volumeDb = 0f);

  /// <summary>Stop looping ambience.</summary>
  void StopAmbience();
}

public class AudioRepo : IAudioRepo
{
  public event Action<string, float>? MusicRequested;
  public event Action? MusicStopRequested;
  public event Action<string, float>? SfxRequested;
  public event Action<string, float, float, float, float>? Sfx3DRequested;
  public event Action<string, float>? AmbienceRequested;
  public event Action? AmbienceStopRequested;

  public void PlayMusic(string trackName, float fadeSeconds = 1f)
    => MusicRequested?.Invoke(trackName, fadeSeconds);

  public void StopMusic() => MusicStopRequested?.Invoke();

  public void PlaySfx(string soundName, float volumeDb = 0f)
    => SfxRequested?.Invoke(soundName, volumeDb);

  public void PlaySfx3D(string soundName, float x, float y, float z, float volumeDb = 0f)
    => Sfx3DRequested?.Invoke(soundName, x, y, z, volumeDb);

  public void PlayAmbience(string trackName, float volumeDb = 0f)
    => AmbienceRequested?.Invoke(trackName, volumeDb);

  public void StopAmbience() => AmbienceStopRequested?.Invoke();
}
