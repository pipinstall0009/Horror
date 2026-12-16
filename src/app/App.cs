namespace Horror.App;

using System.Threading.Tasks;
using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Player;
using Horror.Logic.World;

/// <summary>
/// Application root: owns the <see cref="AppRepo"/>, drives the app logic block
/// and translates its outputs into engine side effects (mouse capture, blackout,
/// quitting).
/// </summary>
public partial class App : Node, IStateInfo
{
  private readonly AppRepo _appRepo = new();
  private readonly AppLogic _logic = new();

  private AppLogic.IBinding _binding = null!;
  private bool _fading;

  public string StateLabel { get; private set; } = nameof(AppLogic.State);

  public override void _EnterTree()
  {
    // Declare the session dependencies owned by the child scenes. They are
    // registered by Game/World as those nodes enter the tree (children enter
    // before their parent), then checked once in _Ready.
    var services = Bootstrap.Instance.Services;
    services.Require<IGameRepo>();
    services.Require<IPlayerRepo>();
    services.Require<IWorldRepo>();
    services.Register<IAppRepo>(_appRepo);
  }

  public override void _Ready()
  {
    AddToGroup("state");

    _binding = _logic.Bind();
    _binding
      .Handle((in AppLogic.Output.SetMouseCaptured output) => ApplyMouseCapture(output.Captured))
      .Handle((in AppLogic.Output.SetBlackout output) => ApplyBlackout(output.On))
      .Handle((in AppLogic.Output.QuitApp output) => _ = Bootstrap.Instance.QuitGameAsync());

    _binding.When<AppLogic.State>(state => StateLabel = state.GetType().Name);

    _logic.Set(new AppLogic.Data());
    _logic.Set<IAppRepo>(_appRepo);
    _logic.Start();

    Bootstrap.Instance.Logger.Log("Приложение запущено.");
    Bootstrap.Instance.ValidateServices();
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
    _appRepo.Dispose();
  }

  private static void ApplyMouseCapture(bool captured)
    => Input.MouseMode = captured
      ? Input.MouseModeEnum.Captured
      : Input.MouseModeEnum.Visible;

  private void ApplyBlackout(bool on)
  {
    if (on)
    {
      _ = FadeToBlackAsync();
    }
    else
    {
      _ = Bootstrap.Instance.Blackout.FadeFromBlackAsync(0.35f);
    }
  }

  private async Task FadeToBlackAsync()
  {
    if (_fading)
    {
      return;
    }

    _fading = true;

    await Bootstrap.Instance.Blackout.FadeToBlackAsync(0.35f);

    _fading = false;
    _logic.Input(new AppLogic.Input.BlackoutFinished());
  }
}
