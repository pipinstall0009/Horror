namespace Horror.Framework.Modules;

using Horror.Logic.Audio;

/// <summary>Owns the music/sfx players and publishes the audio repository.</summary>
public sealed class AudioModule : GameModule
{
  private AudioManager? _audio;

  public override string Name => "Аудио";

  public override int Order => 30;

  public override void RegisterServices(ModuleContext context)
  {
    _audio = new AudioManager(context.Host, context.Logger, context.Bootstrap.AudioRepo);
    context.Bootstrap.Audio = _audio;
    context.Services.RegisterApp(_audio);
    context.Services.RegisterApp<IAudioRepo>(context.Bootstrap.AudioRepo);
  }

  public override void Dispose()
  {
    base.Dispose();
    _audio?.Dispose();
    _audio = null;
  }
}
