namespace Horror.Framework;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Audio;

/// <summary>
/// Owns music, one-shot SFX, 3D spatial audio and looping ambience players.
/// Tracks are loaded lazily from <c>res://assets/audio</c>; a missing asset is
/// reported once and then ignored so gameplay never crashes because of missing content.
/// <para>
/// Every one-shot SFX gets a small random pitch offset so repeated sounds
/// (shots, steps, hits) do not sound like a machine gun — critical for horror
/// readability.
/// </para>
/// </summary>
public sealed class AudioManager : IDisposable
{
  private const string MUSIC_ROOT = "res://assets/audio/music";
  private const string SFX_ROOT = "res://assets/audio/sfx";

  /// <summary>
  /// Formats a sound file may use. Content can be dropped in as .wav, .ogg or
  /// .mp3 without touching code; the first one that exists wins.
  /// </summary>
  private static readonly string[] SoundExtensions = { "wav", "ogg", "mp3" };

  /// <summary>Maximum pitch deviation applied to one-shot SFX (1.0 ± value).</summary>
  private const float PITCH_VARIATION = 0.04f;
  internal const int VOICES_PER_BUS = 8;

  private readonly Node _host;
  private readonly GameLogger _logger;
  private readonly IAudioRepo _audioRepo;
  private readonly Random _random = new();
  private readonly AudioStreamPlayer _musicPlayer;
  private readonly List<AudioStreamPlayer> _sfxPlayers = new();
  private readonly List<AudioStreamPlayer3D> _sfx3DPlayers = new();
  private readonly AudioStreamPlayer _ambiencePlayer;
  private readonly Dictionary<string, AudioStream?> _cache = new();
  private readonly HashSet<string> _missing = new();

  private bool _disposed;
  private bool _fadingOut;
  private Tween? _musicTween;
  private int _nextSfxPlayer;
  private int _nextSfx3DPlayer;

  public AudioManager(Node host, GameLogger logger, IAudioRepo audioRepo)
  {
    _host = host;
    _logger = logger;
    _audioRepo = audioRepo;

    _musicPlayer = new AudioStreamPlayer { Name = "MusicPlayer", Bus = "Music" };
    _host.AddChild(_musicPlayer);

    _ambiencePlayer = new AudioStreamPlayer { Name = "AmbiencePlayer", Bus = "Ambience" };
    _host.AddChild(_ambiencePlayer);

    for (var i = 0; i < VOICES_PER_BUS; i++)
    {
      var player = new AudioStreamPlayer { Name = $"SfxPlayer{i}", Bus = "Sfx" };
      _host.AddChild(player);
      _sfxPlayers.Add(player);
    }

    // 3D проигрыватели для звуков, привязанных к точке в мире (шаги monsters,
    // удары, окружение). Масштабируются под камеру через MaxDistance.
    for (var i = 0; i < VOICES_PER_BUS; i++)
    {
      var player = new AudioStreamPlayer3D
      {
        Name = $"Sfx3DPlayer{i}",
        Bus = "Sfx",
        MaxDistance = 25f,
        AttenuationModel = AudioStreamPlayer3D.AttenuationModelEnum.InverseDistance,
      };
      _host.AddChild(player);
      _sfx3DPlayers.Add(player);
    }

    audioRepo.MusicRequested += PlayMusic;
    audioRepo.MusicStopRequested += OnMusicStopRequested;
    audioRepo.SfxRequested += PlaySfx;
    audioRepo.Sfx3DRequested += PlaySfx3D;
    audioRepo.AmbienceRequested += PlayAmbience;
    audioRepo.AmbienceStopRequested += StopAmbience;
  }

  public void ApplyVolumes(float master, float music, float sfx, float ambience)
  {
    SetBusVolume("Master", master);
    SetBusVolume("Music", music);
    SetBusVolume("Sfx", sfx);
    SetBusVolume("Ambience", ambience);
  }

  public void PlayMusic(string trackName, float fadeSeconds = 1f)
  {
    var stream = LoadStream($"{MUSIC_ROOT}/{trackName}");
    if (stream is null)
    {
      return;
    }

    if (!_fadingOut && _musicPlayer.Stream == stream && _musicPlayer.Playing)
    {
      return;
    }

    CancelMusicFade();
    _musicPlayer.Stream = stream;
    _musicPlayer.VolumeDb = -40f;
    _musicPlayer.Play();

    if (fadeSeconds <= 0f)
    {
      _musicPlayer.VolumeDb = 0f;
      return;
    }

    _musicTween = _host.CreateTween();
    _musicTween.TweenProperty(_musicPlayer, "volume_db", 0f, fadeSeconds);
  }

  public void StopMusic(float fadeSeconds = 1f)
  {
    if (!_musicPlayer.Playing)
    {
      return;
    }

    CancelMusicFade();

    if (fadeSeconds <= 0f)
    {
      _musicPlayer.Stop();
      return;
    }

    _musicTween = _host.CreateTween();
    _musicTween.TweenProperty(_musicPlayer, "volume_db", -40f, fadeSeconds);
    _musicTween.Finished += FinishMusicFade;
    _fadingOut = true;
  }

  private void FinishMusicFade()
  {
    _musicPlayer.Stop();
    _fadingOut = false;
    _musicTween = null;
  }

  private void CancelMusicFade()
  {
    if (_musicTween is not null)
    {
      if (_fadingOut)
      {
        _musicTween.Finished -= FinishMusicFade;
        _fadingOut = false;
      }

      _musicTween.Kill();
      _musicTween = null;
    }
  }

  private void OnMusicStopRequested() => StopMusic();

  /// <summary>Одноразовый звук с небольшим случайным pitch.</summary>
  public void PlaySfx(string soundName, float volumeDb = 0f)
  {
    var stream = LoadStream($"{SFX_ROOT}/{soundName}");
    if (stream is null)
    {
      return;
    }

    var player = _sfxPlayers[_nextSfxPlayer];
    _nextSfxPlayer = (_nextSfxPlayer + 1) % _sfxPlayers.Count;

    // Рандомный pitch чтобы выстрелы/шаги не были клонами друг друга.
    player.PitchScale = 1f + ((((float)_random.NextDouble() * 2f) - 1f) * PITCH_VARIATION);
    player.Stream = stream;
    player.VolumeDb = volumeDb;
    player.Play();
  }

  /// <summary>Звук привязанный к точке в мире (3D-позиция, затухание по дистанции).</summary>
  public void PlaySfx3D(string soundName, float x, float y, float z, float volumeDb = 0f)
  {
    var stream = LoadStream($"{SFX_ROOT}/{soundName}");
    if (stream is null)
    {
      return;
    }

    var player = _sfx3DPlayers[_nextSfx3DPlayer];
    _nextSfx3DPlayer = (_nextSfx3DPlayer + 1) % _sfx3DPlayers.Count;

    player.PitchScale = 1f + ((((float)_random.NextDouble() * 2f) - 1f) * PITCH_VARIATION);
    player.Stream = stream;
    player.VolumeDb = volumeDb;
    player.GlobalPosition = new Vector3(x, y, z);
    player.Play();
  }

  /// <summary>Циклический амбиент на шине Ambience (ветер, дрон, скрип пола).</summary>
  public void PlayAmbience(string trackName, float volumeDb = 0f)
  {
    var stream = LoadStream($"{MUSIC_ROOT}/{trackName}");
    if (stream is null)
    {
      return;
    }

    _ambiencePlayer.Stream = stream;
    _ambiencePlayer.VolumeDb = volumeDb;
    _ambiencePlayer.Play();
  }

  public void StopAmbience()
  {
    _ambiencePlayer.Stop();
    _ambiencePlayer.Stream = null;
  }

  /// <summary>
  /// Loads a sound by name, trying every supported format. A name that exists in
  /// no format is reported once and then ignored, so missing content never breaks
  /// gameplay.
  /// </summary>
  private AudioStream? LoadStream(string path)
  {
    foreach (var extension in SoundExtensions)
    {
      var fullPath = $"{path}.{extension}";

      if (_cache.TryGetValue(fullPath, out var cached))
      {
        if (cached is not null)
        {
          return cached;
        }

        continue;
      }

      if (!ResourceLoader.Exists(fullPath))
      {
        _cache[fullPath] = null;
        continue;
      }

      var stream = GD.Load<AudioStream>(fullPath);
      _cache[fullPath] = stream;
      return stream;
    }

    if (_missing.Add(path))
    {
      _logger.Warn($"Звук не найден: {path} (.wav/.ogg/.mp3)");
    }

    return null;
  }

  private static void SetBusVolume(string busName, float linear)
  {
    var index = AudioServer.GetBusIndex(busName);
    if (index < 0)
    {
      return;
    }

    AudioServer.SetBusVolumeDb(index, Mathf.LinearToDb(Math.Max(linear, 0.0001f)));
    AudioServer.SetBusMute(index, linear <= 0.0001f);
  }

  public void Dispose()
  {
    if (_disposed)
    {
      return;
    }

    _disposed = true;
    CancelMusicFade();

    _audioRepo.MusicRequested -= PlayMusic;
    _audioRepo.MusicStopRequested -= OnMusicStopRequested;
    _audioRepo.SfxRequested -= PlaySfx;
    _audioRepo.Sfx3DRequested -= PlaySfx3D;
    _audioRepo.AmbienceRequested -= PlayAmbience;
    _audioRepo.AmbienceStopRequested -= StopAmbience;

    _musicPlayer.Stop();
    _musicPlayer.Stream = null;
    _ambiencePlayer.Stop();
    _ambiencePlayer.Stream = null;
    StopEffects();
    _missing.Clear();
    _cache.Clear();
  }

  public void StopEffects()
  {
    foreach (var voice in _sfxPlayers)
    {
      voice.Stop();
      voice.Stream = null;
    }

    foreach (var voice in _sfx3DPlayers)
    {
      voice.Stop();
      voice.Stream = null;
    }

  }
}
