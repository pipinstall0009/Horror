namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using Godot;

// Procedural UI sound design with real-file override. Volumes are owned by MenuSettingsApplier.
public sealed class MenuSoundBank : IDisposable
{
  private readonly Dictionary<string, AudioStream> _streams = new();
  private readonly List<AudioStreamPlayer> _players = new();
  private const int VoiceCount = 6;
  private AudioStreamPlayer? _ambience;
  private int _nextVoice;
  private bool _active = true;
  public bool UiSoundsEnabled = true;
  public event Action<string>? SoundPlayed;

  public void Init(Node owner, bool withAmbience = true)
  {
    EnsureBus("MenuAmbience");
    EnsureBus("MenuUI");
    LoadOrCreate("menu_hover", () => Synth(0.035f, t => MathF.Sin(t * 1250f * MathF.Tau) * MathF.Exp(-t * 60f) * 0.25f));
    LoadOrCreate("menu_select", () => Synth(0.09f, t => ((MathF.Sin(t * 170f * MathF.Tau) * 0.5f) + (Noise(t) * 0.2f)) * MathF.Exp(-t * 28f)));
    LoadOrCreate("menu_back", () => Synth(0.07f, t => MathF.Sin((900f - (t * 6000f)) * t * MathF.Tau) * MathF.Exp(-t * 40f) * 0.22f));
    LoadOrCreate("menu_open", () => Synth(0.14f, t => ((MathF.Sin(t * 220f * MathF.Tau) * 0.3f) + (Noise(t) * 0.12f)) * MathF.Sin(MathF.Min(1f, t / 0.14f) * MathF.PI)));
    LoadOrCreate("menu_error", () => Synth(0.12f, t => (MathF.Sin(t * 196f * MathF.Tau) + MathF.Sin(t * 207f * MathF.Tau)) * 0.2f * MathF.Exp(-t * 20f)));
    LoadOrCreate("menu_sting", () => Synth(1.6f, t =>
    {
      var swell = MathF.Min(1f, t / 0.9f);
      var body = (MathF.Sin(t * 41f * MathF.Tau) * 0.30f) + (MathF.Sin(t * 61.5f * MathF.Tau) * 0.16f);
      return body * swell * 0.4f * MathF.Exp(-MathF.Max(0f, t - 0.9f) * 2.2f);
    }));
    for (var index = 0; index < VoiceCount; index++)
    {
      var voice = new AudioStreamPlayer { Bus = "MenuUI", ProcessMode = Node.ProcessModeEnum.Always };
      owner.AddChild(voice);
      _players.Add(voice);
    }

    if (withAmbience)
    {
      _ambience = new AudioStreamPlayer
      {
        Bus = "MenuAmbience",
        ProcessMode = Node.ProcessModeEnum.Always,
        Stream = BuildAmbience(),
      };
      owner.AddChild(_ambience);
      _ambience.Play();
    }
  }

  public void SetActive(bool active)
  {
    if (active == _active)
    {
      return;
    }

    _active = active;
    if (active)
    {
      _ambience?.Play();
      return;
    }

    _ambience?.Stop();
    foreach (var voice in _players)
    {
      voice.Stop();
      voice.Stream = null;
    }
  }

  private static int EnsureBus(string name)
  {
    var idx = AudioServer.GetBusIndex(name);
    if (idx < 0)
    { AudioServer.AddBus(); idx = AudioServer.BusCount - 1; AudioServer.SetBusName(idx, name); AudioServer.SetBusSend(idx, "Master"); }
    return idx;
  }

  private void LoadOrCreate(string name, Func<AudioStream> make)
  {
    foreach (var ext in new[] { "wav", "ogg", "mp3" })
    {
      var path = $"res://assets/audio/sfx/{name}.{ext}";
      if (ResourceLoader.Exists(path))
      { _streams[name] = ResourceLoader.Load<AudioStream>(path); return; }
    }
    _streams[name] = make();
  }

  public void Play(string name)
  {
    if (!_active || _players.Count == 0)
    {
      return;
    }

    if (!UiSoundsEnabled && name != "menu_sting")
    {
      return;
    }

    if (!_streams.TryGetValue(name, out var s))
    {
      return;
    }

    SoundPlayed?.Invoke(name);
    var voice = _players[_nextVoice];
    _nextVoice = (_nextVoice + 1) % _players.Count;
    voice.Stream = s;
    voice.Play();
  }

  private static float Noise(float t)
  {
    var sample = MathF.Sin(t * 12345.678f) * 43758.5453f;
    return ((sample - MathF.Floor(sample)) * 2f) - 1f;
  }

  private static AudioStreamWav Synth(float dur, Func<float, float> f)
  {
    int rate = 22050, n = (int)(rate * dur);
    var data = new byte[n * 2];
    for (var i = 0; i < n; i++)
    {
      var v = Math.Clamp(f(i / (float)rate), -1f, 1f);
      var s = (short)(v * short.MaxValue);
      data[i * 2] = (byte)(s & 0xFF);
      data[(i * 2) + 1] = (byte)(s >> 8);
    }
    return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false, Data = data };
  }

  private static AudioStreamWav BuildAmbience()
  {
    int rate = 22050, n = rate * 12;
    var data = new byte[n * 2];
    var wind = 0f;
    var leaves = 0f;
    var random = new Random(7041);
    for (var i = 0; i < n; i++)
    {
      var t = i / (float)rate;
      var sample = (random.NextSingle() * 2f) - 1f;
      wind += (sample - wind) * 0.021f;
      leaves += (sample - leaves) * 0.17f;
      var gust = 0.44f + (0.25f * MathF.Sin(t * MathF.Tau / 6f)) + (0.1f * MathF.Sin(t * MathF.Tau / 4f));
      var edge = MathF.Min(1f, MathF.Min(i, n - 1 - i) / (rate * 0.10f));
      var v = ((wind * 0.23f) + (leaves * gust * 0.10f)) * edge;
      var s = (short)(v * short.MaxValue);
      data[i * 2] = (byte)(s & 0xFF);
      data[(i * 2) + 1] = (byte)(s >> 8);
    }
    return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = rate, Stereo = false, Data = data, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopEnd = n };
  }

  public void Dispose()
  {
    SetActive(false);
    _ambience = null;
    _players.Clear();
    _streams.Clear();
    SoundPlayed = null;
  }
}
