namespace Horror.Logic.Options;

using System;
using Chickensoft.Collections;

/// <summary>
/// Player-facing options. Values are plain data; the framework layer applies
/// them to the engine (window mode, audio buses) and persists them to disk.
/// </summary>
public interface IOptionsRepo : IDisposable
{
  event Action? Changed;

  IAutoProp<bool> OptionsVisible { get; }
  IAutoProp<bool> Fullscreen { get; }
  IAutoProp<bool> VSync { get; }
  IAutoProp<bool> ShowFps { get; }
  IAutoProp<float> MouseSensitivity { get; }
  IAutoProp<float> MasterVolume { get; }
  IAutoProp<float> MusicVolume { get; }
  IAutoProp<float> SfxVolume { get; }
  IAutoProp<float> AmbienceVolume { get; }

  // Gameplay / video options added for the extended settings menu.
  IAutoProp<float> FieldOfView { get; }
  IAutoProp<bool> InvertYAxis { get; }
  IAutoProp<bool> HeadBob { get; }
  IAutoProp<bool> ScreenShake { get; }
  IAutoProp<bool> ShowHud { get; }
  IAutoProp<int> Difficulty { get; }
  IAutoProp<bool> SpawnEnemies { get; }

  void SetOptionsVisible(bool visible);
  void SetFullscreen(bool fullscreen);
  void SetVSync(bool vsync);
  void SetShowFps(bool showFps);
  void SetMouseSensitivity(float sensitivity);
  void SetMasterVolume(float volume);
  void SetMusicVolume(float volume);
  void SetSfxVolume(float volume);
  void SetAmbienceVolume(float volume);

  void SetFieldOfView(float fieldOfView);
  void SetInvertYAxis(bool invert);
  void SetHeadBob(bool enabled);
  void SetScreenShake(bool enabled);
  void SetShowHud(bool enabled);
  void SetDifficulty(int difficulty);
  void SetSpawnEnemies(bool enabled);

  void Apply(OptionsSnapshot snapshot);
  OptionsSnapshot ToSnapshot();
}

/// <summary>Serializable mirror of the option values.</summary>
public sealed class OptionsSnapshot
{
  public bool Fullscreen { get; set; }
  public bool VSync { get; set; } = true;
  public bool ShowFps { get; set; }
  public float MouseSensitivity { get; set; } = 1f;
  public float MasterVolume { get; set; } = 1f;
  public float MusicVolume { get; set; } = 0.8f;
  public float SfxVolume { get; set; } = 1f;
  public float AmbienceVolume { get; set; } = 0.7f;

  public float FieldOfView { get; set; } = 75f;
  public bool InvertYAxis { get; set; }
  public bool HeadBob { get; set; } = true;
  public bool ScreenShake { get; set; } = true;
  public bool ShowHud { get; set; } = true;
  public int Difficulty { get; set; } = 1;
  public bool SpawnEnemies { get; set; }
}

public class OptionsRepo : IOptionsRepo
{
  private readonly AutoProp<bool> _optionsVisible = new(false);
  private readonly AutoProp<bool> _fullscreen = new(false);
  private readonly AutoProp<bool> _vsync = new(true);
  private readonly AutoProp<bool> _showFps = new(false);
  private readonly AutoProp<float> _mouseSensitivity = new(1f);
  private readonly AutoProp<float> _masterVolume = new(1f);
  private readonly AutoProp<float> _musicVolume = new(0.8f);
  private readonly AutoProp<float> _sfxVolume = new(1f);
  private readonly AutoProp<float> _ambienceVolume = new(0.7f);

  private readonly AutoProp<float> _fieldOfView = new(75f);
  private readonly AutoProp<bool> _invertYAxis = new(false);
  private readonly AutoProp<bool> _headBob = new(true);
  private readonly AutoProp<bool> _screenShake = new(true);
  private readonly AutoProp<bool> _showHud = new(true);
  private readonly AutoProp<int> _difficulty = new(1);

  /// <summary>
  /// Enemies spawn in the level by default: they are the game's content, and the
  /// combat system needs something to fight. The option stays for players who want
  /// to explore without being hunted.
  /// </summary>
  private readonly AutoProp<bool> _spawnEnemies = new(true);

  public event Action? Changed;

  public IAutoProp<bool> OptionsVisible => _optionsVisible;
  public IAutoProp<bool> Fullscreen => _fullscreen;
  public IAutoProp<bool> VSync => _vsync;
  public IAutoProp<bool> ShowFps => _showFps;
  public IAutoProp<float> MouseSensitivity => _mouseSensitivity;
  public IAutoProp<float> MasterVolume => _masterVolume;
  public IAutoProp<float> MusicVolume => _musicVolume;
  public IAutoProp<float> SfxVolume => _sfxVolume;

  public IAutoProp<float> AmbienceVolume => _ambienceVolume;

  public IAutoProp<float> FieldOfView => _fieldOfView;
  public IAutoProp<bool> InvertYAxis => _invertYAxis;
  public IAutoProp<bool> HeadBob => _headBob;
  public IAutoProp<bool> ScreenShake => _screenShake;
  public IAutoProp<bool> ShowHud => _showHud;
  public IAutoProp<int> Difficulty => _difficulty;
  public IAutoProp<bool> SpawnEnemies => _spawnEnemies;

  public void SetOptionsVisible(bool visible) => _optionsVisible.OnNext(visible);

  public void SetFullscreen(bool fullscreen)
  {
    _fullscreen.OnNext(fullscreen);
    Changed?.Invoke();
  }

  public void SetVSync(bool vsync)
  {
    _vsync.OnNext(vsync);
    Changed?.Invoke();
  }

  public void SetShowFps(bool showFps)
  {
    _showFps.OnNext(showFps);
    Changed?.Invoke();
  }

  public void SetMouseSensitivity(float sensitivity)
  {
    _mouseSensitivity.OnNext(Math.Clamp(sensitivity, 0.1f, 4f));
    Changed?.Invoke();
  }

  public void SetMasterVolume(float volume)
  {
    _masterVolume.OnNext(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetMusicVolume(float volume)
  {
    _musicVolume.OnNext(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetSfxVolume(float volume)
  {
    _sfxVolume.OnNext(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetAmbienceVolume(float volume)
  {
    _ambienceVolume.OnNext(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetFieldOfView(float fieldOfView)
  {
    _fieldOfView.OnNext(Math.Clamp(fieldOfView, 60f, 110f));
    Changed?.Invoke();
  }

  public void SetInvertYAxis(bool invert)
  {
    _invertYAxis.OnNext(invert);
    Changed?.Invoke();
  }

  public void SetHeadBob(bool enabled)
  {
    _headBob.OnNext(enabled);
    Changed?.Invoke();
  }

  public void SetScreenShake(bool enabled)
  {
    _screenShake.OnNext(enabled);
    Changed?.Invoke();
  }

  public void SetShowHud(bool enabled)
  {
    _showHud.OnNext(enabled);
    Changed?.Invoke();
  }

  public void SetDifficulty(int difficulty)
  {
    _difficulty.OnNext(Math.Clamp(difficulty, 0, 2));
    Changed?.Invoke();
  }

  public void SetSpawnEnemies(bool enabled)
  {
    _spawnEnemies.OnNext(enabled);
    Changed?.Invoke();
  }

  public void Apply(OptionsSnapshot snapshot)
  {
    _fullscreen.OnNext(snapshot.Fullscreen);
    _vsync.OnNext(snapshot.VSync);
    _showFps.OnNext(snapshot.ShowFps);
    _mouseSensitivity.OnNext(Math.Clamp(snapshot.MouseSensitivity, 0.1f, 4f));
    _masterVolume.OnNext(Math.Clamp(snapshot.MasterVolume, 0f, 1f));
    _musicVolume.OnNext(Math.Clamp(snapshot.MusicVolume, 0f, 1f));
    _sfxVolume.OnNext(Math.Clamp(snapshot.SfxVolume, 0f, 1f));
    _ambienceVolume.OnNext(Math.Clamp(snapshot.AmbienceVolume, 0f, 1f));
    _fieldOfView.OnNext(Math.Clamp(snapshot.FieldOfView, 60f, 110f));
    _invertYAxis.OnNext(snapshot.InvertYAxis);
    _headBob.OnNext(snapshot.HeadBob);
    _screenShake.OnNext(snapshot.ScreenShake);
    _showHud.OnNext(snapshot.ShowHud);
    _difficulty.OnNext(Math.Clamp(snapshot.Difficulty, 0, 2));
    _spawnEnemies.OnNext(snapshot.SpawnEnemies);
    Changed?.Invoke();
  }

  public OptionsSnapshot ToSnapshot() => new()
  {
    Fullscreen = _fullscreen.Value,
    VSync = _vsync.Value,
    ShowFps = _showFps.Value,
    MouseSensitivity = _mouseSensitivity.Value,
    MasterVolume = _masterVolume.Value,
    MusicVolume = _musicVolume.Value,
    SfxVolume = _sfxVolume.Value,
    AmbienceVolume = _ambienceVolume.Value,
    FieldOfView = _fieldOfView.Value,
    InvertYAxis = _invertYAxis.Value,
    HeadBob = _headBob.Value,
    ScreenShake = _screenShake.Value,
    ShowHud = _showHud.Value,
    Difficulty = _difficulty.Value,
    SpawnEnemies = _spawnEnemies.Value,
  };

  public void Dispose()
  {
    foreach (var prop in new IDisposable[]
    {
      _optionsVisible, _fullscreen, _vsync, _showFps,
      _mouseSensitivity, _masterVolume, _musicVolume, _sfxVolume,
      _ambienceVolume,
      _fieldOfView, _invertYAxis, _headBob, _screenShake,
      _showHud, _difficulty, _spawnEnemies,
    })
    {
      prop.Dispose();
    }

    GC.SuppressFinalize(this);
  }
}
