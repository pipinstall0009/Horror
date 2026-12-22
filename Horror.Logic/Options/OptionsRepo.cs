namespace Horror.Logic.Options;

using System;

/// <summary>
/// Player-facing options. Values are plain data; the framework layer applies
/// them to the engine (window mode, audio buses) and persists them to disk.
/// </summary>
public interface IOptionsRepo : IDisposable
{
  event Action? Changed;

  IReadOnlyValue<bool> OptionsVisible { get; }
  IReadOnlyValue<bool> Fullscreen { get; }
  IReadOnlyValue<bool> VSync { get; }
  IReadOnlyValue<bool> ShowFps { get; }
  IReadOnlyValue<float> MouseSensitivity { get; }
  IReadOnlyValue<float> MasterVolume { get; }
  IReadOnlyValue<float> MusicVolume { get; }
  IReadOnlyValue<float> SfxVolume { get; }
  IReadOnlyValue<float> AmbienceVolume { get; }

  // Gameplay / video options added for the extended settings menu.
  IReadOnlyValue<float> FieldOfView { get; }
  IReadOnlyValue<bool> InvertYAxis { get; }
  IReadOnlyValue<bool> HeadBob { get; }
  IReadOnlyValue<bool> ScreenShake { get; }
  IReadOnlyValue<bool> ShowHud { get; }
  IReadOnlyValue<bool> SoftenLanguage { get; }
  IReadOnlyValue<int> Difficulty { get; }
  IReadOnlyValue<bool> SpawnEnemies { get; }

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
  void SetSoftenLanguage(bool enabled);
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
  public bool SoftenLanguage { get; set; }
  public int Difficulty { get; set; } = 1;
  public bool SpawnEnemies { get; set; }
}

public class OptionsRepo : IOptionsRepo
{
  private readonly ObservableValue<bool> _optionsVisible = new(false);
  private readonly ObservableValue<bool> _fullscreen = new(false);
  private readonly ObservableValue<bool> _vsync = new(true);
  private readonly ObservableValue<bool> _showFps = new(false);
  private readonly ObservableValue<float> _mouseSensitivity = new(1f);
  private readonly ObservableValue<float> _masterVolume = new(1f);
  private readonly ObservableValue<float> _musicVolume = new(0.8f);
  private readonly ObservableValue<float> _sfxVolume = new(1f);
  private readonly ObservableValue<float> _ambienceVolume = new(0.7f);

  private readonly ObservableValue<float> _fieldOfView = new(75f);
  private readonly ObservableValue<bool> _invertYAxis = new(false);
  private readonly ObservableValue<bool> _headBob = new(true);
  private readonly ObservableValue<bool> _screenShake = new(true);
  private readonly ObservableValue<bool> _showHud = new(true);
  private readonly ObservableValue<bool> _softenLanguage = new(false);
  private readonly ObservableValue<int> _difficulty = new(1);

  /// <summary>
  /// Enemies spawn in the level by default: they are the game's content, and the
  /// combat system needs something to fight. The option stays for players who want
  /// to explore without being hunted.
  /// </summary>
  private readonly ObservableValue<bool> _spawnEnemies = new(true);

  public event Action? Changed;

  public IReadOnlyValue<bool> OptionsVisible => _optionsVisible;
  public IReadOnlyValue<bool> Fullscreen => _fullscreen;
  public IReadOnlyValue<bool> VSync => _vsync;
  public IReadOnlyValue<bool> ShowFps => _showFps;
  public IReadOnlyValue<float> MouseSensitivity => _mouseSensitivity;
  public IReadOnlyValue<float> MasterVolume => _masterVolume;
  public IReadOnlyValue<float> MusicVolume => _musicVolume;
  public IReadOnlyValue<float> SfxVolume => _sfxVolume;

  public IReadOnlyValue<float> AmbienceVolume => _ambienceVolume;

  public IReadOnlyValue<float> FieldOfView => _fieldOfView;
  public IReadOnlyValue<bool> InvertYAxis => _invertYAxis;
  public IReadOnlyValue<bool> HeadBob => _headBob;
  public IReadOnlyValue<bool> ScreenShake => _screenShake;
  public IReadOnlyValue<bool> ShowHud => _showHud;
  public IReadOnlyValue<bool> SoftenLanguage => _softenLanguage;
  public IReadOnlyValue<int> Difficulty => _difficulty;
  public IReadOnlyValue<bool> SpawnEnemies => _spawnEnemies;

  public void SetOptionsVisible(bool visible) => _optionsVisible.Set(visible);

  public void SetFullscreen(bool fullscreen)
  {
    _fullscreen.Set(fullscreen);
    Changed?.Invoke();
  }

  public void SetVSync(bool vsync)
  {
    _vsync.Set(vsync);
    Changed?.Invoke();
  }

  public void SetShowFps(bool showFps)
  {
    _showFps.Set(showFps);
    Changed?.Invoke();
  }

  public void SetMouseSensitivity(float sensitivity)
  {
    _mouseSensitivity.Set(Math.Clamp(sensitivity, 0.1f, 4f));
    Changed?.Invoke();
  }

  public void SetMasterVolume(float volume)
  {
    _masterVolume.Set(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetMusicVolume(float volume)
  {
    _musicVolume.Set(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetSfxVolume(float volume)
  {
    _sfxVolume.Set(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetAmbienceVolume(float volume)
  {
    _ambienceVolume.Set(Math.Clamp(volume, 0f, 1f));
    Changed?.Invoke();
  }

  public void SetFieldOfView(float fieldOfView)
  {
    _fieldOfView.Set(Math.Clamp(fieldOfView, 60f, 110f));
    Changed?.Invoke();
  }

  public void SetInvertYAxis(bool invert)
  {
    _invertYAxis.Set(invert);
    Changed?.Invoke();
  }

  public void SetHeadBob(bool enabled)
  {
    _headBob.Set(enabled);
    Changed?.Invoke();
  }

  public void SetScreenShake(bool enabled)
  {
    _screenShake.Set(enabled);
    Changed?.Invoke();
  }

  public void SetShowHud(bool enabled)
  {
    _showHud.Set(enabled);
    Changed?.Invoke();
  }

  public void SetSoftenLanguage(bool enabled)
  {
    _softenLanguage.Set(enabled);
    Changed?.Invoke();
  }

  public void SetDifficulty(int difficulty)
  {
    _difficulty.Set(Math.Clamp(difficulty, 0, 2));
    Changed?.Invoke();
  }

  public void SetSpawnEnemies(bool enabled)
  {
    _spawnEnemies.Set(enabled);
    Changed?.Invoke();
  }

  public void Apply(OptionsSnapshot snapshot)
  {
    _fullscreen.Set(snapshot.Fullscreen);
    _vsync.Set(snapshot.VSync);
    _showFps.Set(snapshot.ShowFps);
    _mouseSensitivity.Set(Math.Clamp(snapshot.MouseSensitivity, 0.1f, 4f));
    _masterVolume.Set(Math.Clamp(snapshot.MasterVolume, 0f, 1f));
    _musicVolume.Set(Math.Clamp(snapshot.MusicVolume, 0f, 1f));
    _sfxVolume.Set(Math.Clamp(snapshot.SfxVolume, 0f, 1f));
    _ambienceVolume.Set(Math.Clamp(snapshot.AmbienceVolume, 0f, 1f));
    _fieldOfView.Set(Math.Clamp(snapshot.FieldOfView, 60f, 110f));
    _invertYAxis.Set(snapshot.InvertYAxis);
    _headBob.Set(snapshot.HeadBob);
    _screenShake.Set(snapshot.ScreenShake);
    _showHud.Set(snapshot.ShowHud);
    _softenLanguage.Set(snapshot.SoftenLanguage);
    _difficulty.Set(Math.Clamp(snapshot.Difficulty, 0, 2));
    _spawnEnemies.Set(snapshot.SpawnEnemies);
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
    SoftenLanguage = _softenLanguage.Value,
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
      _showHud, _softenLanguage, _difficulty, _spawnEnemies,
    })
    {
      prop.Dispose();
    }

    GC.SuppressFinalize(this);
  }
}
