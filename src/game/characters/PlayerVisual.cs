namespace Horror.Gameplay;

using Godot;

/// <summary>Animates the player's skin from the actual controller state.</summary>
public sealed partial class PlayerVisual : Node3D
{
  [Export] public PackedScene Skin { get; set; } = null!;
  private const uint FirstPersonLayer = 1u << 19;
  private const float MovingSpeed = 0.1f;
  private const float HeroHeight = 1.8f;
  private static readonly StringName Idle = new("Idle");
  private static readonly StringName Walk = new("Walk");
  private static readonly StringName Run = new("Run");
  private static readonly StringName CrouchWalk = new("CrouchWalk");
  private static readonly StringName CrouchIdle = new("CrouchIdle");
  private static readonly StringName Jump = new("Jump");
  private static readonly StringName Wave = new("Wave");

  private Player _player = null!;
  private AnimationPlayer _animation = null!;
  private Camera3D _previewCamera = null!;
  private bool _preview;
  private bool _waving;

  public override void _Ready()
  {
    _player = GetParent<Player>();
    var hero = Skin.Instantiate<Node3D>();
    hero.Name = "Hero";
    AddChild(hero);
    _animation = hero.FindChild("AnimationPlayer", true, false) as AnimationPlayer
      ?? throw new System.InvalidOperationException("Hero.glb requires an AnimationPlayer.");
    var arm = _player.GetNode<SpringArm3D>("Head/PreviewArm");
    arm.AddExcludedObject(_player.GetRid());
    _previewCamera = arm.GetNode<Camera3D>("PreviewCamera");

    SetBodyLayer(hero);
    Scale = Vector3.One * ((_player.StandHeight + 0.12f) / HeroHeight);
    _animation.GetAnimation(Idle).LoopMode = Animation.LoopModeEnum.Linear;
    _animation.GetAnimation(Walk).LoopMode = Animation.LoopModeEnum.Linear;
    _animation.GetAnimation(Run).LoopMode = Animation.LoopModeEnum.Linear;
    _animation.GetAnimation(CrouchWalk).LoopMode = Animation.LoopModeEnum.Linear;
    _animation.GetAnimation(CrouchIdle).LoopMode = Animation.LoopModeEnum.Linear;
    _animation.Play(Idle);
  }

  private static void SetBodyLayer(Node node)
  {
    if (node is GeometryInstance3D geometry)
    {
      // Keep a single complete shadow while the headless skin follows the same bones.
      var firstPerson = geometry.Name.ToString().StartsWith("FirstPersonBody", System.StringComparison.Ordinal);
      geometry.Layers = firstPerson ? FirstPersonLayer : 2;
      if (firstPerson)
      {
        geometry.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
      }
    }
    foreach (var child in node.GetChildren())
    {
      SetBodyLayer(child);
    }
  }

  public override void _Process(double delta)
  {
    if (_waving && _animation.IsPlaying())
    {
      return;
    }
    _waving = false;

    var velocity = _player.GetRealVelocity();
    var speed = _player.InputEnabled ? new Vector2(velocity.X, velocity.Z).Length() : 0;
    var crouched = _player.Head.Position.Y < (_player.StandHeight + _player.CrouchHeight) * 0.5f;
    var clip = !_player.IsOnFloor() ? Jump : crouched ? speed > MovingSpeed ? CrouchWalk : CrouchIdle
      : speed > _player.WalkSpeed * 1.14f ? Run : speed > MovingSpeed ? Walk : Idle;
    var walking = clip == Walk || clip == Run || clip == CrouchWalk;
    var pace = walking ? Mathf.Clamp(speed / (_player.WalkSpeed * (clip == Run ? 1.6f : clip == CrouchWalk ? 0.55f : 1f)), 0.65f, 1.4f) : 1f;
    var reverse = walking && velocity.Dot(_player.GlobalBasis.Z) > MovingSpeed;
    _animation.SpeedScale = reverse ? -pace : pace;
    if (_animation.AssignedAnimation != clip)
    {
      _animation.Play(clip, 0.12f, 1f, reverse);
    }
  }

  public override void _UnhandledKeyInput(InputEvent @event)
  {
    if (!OS.IsDebugBuild() || !_player.InputEnabled
      || @event is not InputEventKey { Pressed: true, Echo: false } key)
    {
      return;
    }

    switch (key.PhysicalKeycode)
    {
      case Key.F6:
        SetPreview(!_preview);
        break;
      case Key.F7 when _preview:
        _animation.SpeedScale = 1f;
        _animation.Play(Wave, 0.12f);
        _waving = true;
        break;
      default:
        return;
    }
    GetViewport().SetInputAsHandled();
  }

  internal void SetPreview(bool enabled)
  {
    _preview = enabled;
    (enabled ? _previewCamera : _player.Camera).MakeCurrent();
  }
}
