namespace Horror.Framework;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Audio;

/// <summary>
/// Owns music and one-shot sound players. Tracks are loaded lazily from
/// <c>res://assets/audio</c>; a missing asset is reported once and then ignored so
/// gameplay never crashes because of missing content.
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

  private readonly Node _host;
  private readonly GameLogger _logger;
  private readonly IAudioRepo _audioRepo;
  private readonly AudioStreamPlayer _musicPlayer;
  private readonly List<AudioStreamPlayer> _sfxPlayers = new();
  private readonly Dictionary<string, AudioStream?> _cache = new();
  private readonly HashSet<string> _missing = new();

  private Tween? _musicTween;
  private int _nextSfxPlayer;

  public AudioManager(Node host, GameLogger logger, IAudioRepo audioRepo)
  {
    _host = host;
    _logger = logger;
    _audioRepo = audioRepo;

    _musicPlayer = new AudioStreamPlayer { Name = "MusicPlayer", Bus = "Music" };
    _host.AddChild(_musicPlayer);

    for (var i = 0; i < 8; i++)
    {
      var player = new AudioStreamPlayer { Name = $"SfxPlayer{i}", Bus = "Sfx" };
      _host.AddChild(player);
      _sfxPlayers.Add(player);
    }

    audioRepo.MusicRequested += PlayMusic;
    audioRepo.MusicStopRequested += OnMusicStopRequested;
    audioRepo.SfxRequested += PlaySfx;
  }

  public void ApplyVolumes(float master, float music, float sfx)
  {
    SetBusVolume("Master", master);
    SetBusVolume("Music", music);
    SetBusVolume("Sfx", sfx);
  }

  public void PlayMusic(string trackName, float fadeSeconds = 1f)
  {
    var stream = LoadStream($"{MUSIC_ROOT}/{trackName}");
    if (stream is null)
    {
      return;
    }

    if (_musicPlayer.Stream == stream && _musicPlayer.Playing)
    {
      return;
    }

    _musicTween?.Kill();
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

    _musicTween?.Kill();

    if (fadeSeconds <= 0f)
    {
      _musicPlayer.Stop();
      return;
    }

    _musicTween = _host.CreateTween();
    _musicTween.TweenProperty(_musicPlayer, "volume_db", -40f, fadeSeconds);
    _musicTween.Finished += () => _musicPlayer.Stop();
  }

  private void OnMusicStopRequested() => StopMusic();

  public void PlaySfx(string soundName, float volumeDb = 0f)
  {
    var stream = LoadStream($"{SFX_ROOT}/{soundName}");
    if (stream is null)
    {
      return;
    }

    var player = _sfxPlayers[_nextSfxPlayer];
    _nextSfxPlayer = (_nextSfxPlayer + 1) % _sfxPlayers.Count;
    player.Stream = stream;
    player.VolumeDb = volumeDb;
    player.Play();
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

  private void SetBusVolume(string busName, float linear)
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
    _musicTween?.Kill();
    _musicTween = null;

    _audioRepo.MusicRequested -= PlayMusic;
    _audioRepo.MusicStopRequested -= OnMusicStopRequested;
    _audioRepo.SfxRequested -= PlaySfx;

    _missing.Clear();
    _cache.Clear();
  }
}
