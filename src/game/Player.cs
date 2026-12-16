namespace Horror.Gameplay;

using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Combat;
using Horror.Gameplay.Components;
using Horror.Gameplay.Interaction;
using Horror.Gameplay.Weapons;
using Horror.Logic.Events;
using Horror.Logic.Game;
using Horror.Logic.Player;

/// <summary>
/// First-person player: a thin Godot shell around <see cref="PlayerLogic"/>.
/// Movement and mouse look live in components (see
/// <see cref="PlayerMovementComponent"/> and <see cref="MouseLookComponent"/>).
/// Damage arrives through <see cref="IDamageable"/> and is forwarded to the
/// player repository, which keeps the logic block in charge of death.
/// </summary>
public partial class Player : CharacterBody3D, IStateInfo, IDamageable
{
  [Export] public float WalkSpeed { get; set; } = 3.4f;
  [Export] public float JumpVelocity { get; set; } = 4.6f;
  [Export] public float Gravity { get; set; } = 14f;
  [Export] public float StandHeight { get; set; } = 1.65f;
  [Export] public float CrouchHeight { get; set; } = 0.95f;
  [Export] public float BatteryDrainPerSecond { get; set; } = 0.5f;

  public PlayerLogic Logic { get; } = new();
  public IPlayerRepo Repo { get; private set; } = null!;
  public Node3D Head { get; private set; } = null!;
  public Camera3D Camera { get; private set; } = null!;
  public SpotLight3D Flashlight { get; private set; } = null!;

  public float SpeedMultiplier { get; set; } = 1f;
  public bool InputEnabled { get; private set; }
  public Vector2 MoveInput { get; set; }
  public bool WantsToJump { get; set; }
  public float Yaw { get; set; }
  public float Pitch { get; set; }
  public bool FlashlightOn { get; private set; }

  public string StateLabel { get; private set; } = nameof(PlayerLogic.State.Disabled);

  private PlayerLogic.IBinding _binding = null!;
  private CapsuleShape3D? _capsule;
  private bool _crouched;

  public override void _Ready()
  {
    AddToGroup("state");
    AddToGroup("player");

    // Resolve children defensively: a broken player must not take the whole run
    // down with an exception inside _Ready.
    Head = GetNodeOrNull<Node3D>("Head");
    Camera = Head?.GetNodeOrNull<Camera3D>("Camera");
    Flashlight = Head?.GetNodeOrNull<SpotLight3D>("Flashlight");
    _capsule = GetNodeOrNull<CollisionShape3D>("Collision")?.Shape as CapsuleShape3D;

    if (Head is null || Camera is null || Flashlight is null)
    {
      Bootstrap.Instance.Logger.Error(
        "Сцена игрока повреждена: нет узла Head/Camera/Flashlight.");
      return;
    }

    Repo = Bootstrap.Instance.Services.Get<IPlayerRepo>();
    Yaw = Rotation.Y;
    Repo.OutOfHealth += OnOutOfHealth;

    _binding = Logic.Bind();
    _binding
      .Handle((in PlayerLogic.Output.SetEnabled output) => OnSetEnabled(output.Enabled))
      .Handle((in PlayerLogic.Output.SetSpeedMultiplier output) => SpeedMultiplier = output.Multiplier)
      .Handle((in PlayerLogic.Output.SetCrouched output) => OnSetCrouched(output.Crouched))
      .Handle((in PlayerLogic.Output.SetFlashlight output) => OnSetFlashlight(output.On))
      .Handle((in PlayerLogic.Output.PlayFootstep output) => OnFootstep())
      .Handle((in PlayerLogic.Output.Damaged output) => OnDamaged())
      .Handle((in PlayerLogic.Output.Died output) => OnDied());

    _binding.When<PlayerLogic.State>(state => StateLabel = state.GetType().Name);

    Logic.Set(new PlayerLogic.Data());
    Logic.Set<IPlayerRepo>(Repo);
    Logic.Set<IGameRepo>(Bootstrap.Instance.Services.Get<IGameRepo>());
    Logic.Start();

    _ = new PlayerMovementComponent(this);
    _ = new MouseLookComponent(this);
    _ = new CameraEffectsComponent(this);
    _ = new InteractionComponent(this);
    _ = new WeaponComponent(this);

    Flashlight.Visible = false;
    Logic.Input(new PlayerLogic.Input.Enable());

    DebugOutput.Log($"[DEBUG] Player._Ready completed. InputEnabled={InputEnabled}, StateLabel={StateLabel}, Pos={GlobalPosition}");
  }

  public override void _PhysicsProcess(double delta)
  {
    if (Camera is null || !InputEnabled)
    {
      if (Camera is not null && DebugOutput.Verbose)
      {
        DebugOutput.Trace($"[DEBUG] Player._PhysicsProcess: InputEnabled={InputEnabled}, skipping. Pos={GlobalPosition}");
      }

      return;
    }

    ReadInput();
    Logic.Input(new PlayerLogic.Input.PhysicsTick(delta));

    if (FlashlightOn)
    {
      Repo.DrainBattery(BatteryDrainPerSecond * (float)delta);
      if (Repo.Battery.Value <= 0f)
      {
        Logic.Input(new PlayerLogic.Input.ToggleFlashlight());
      }
    }
  }

  public override void _UnhandledInput(InputEvent @event)
  {
    if (!InputEnabled)
    {
      if (DebugOutput.Verbose)
      {
        DebugOutput.Trace($"[DEBUG] Player._UnhandledInput: InputEnabled=false, skipping. Event={@event}");
      }

      return;
    }

    if (@event.IsActionPressed("flashlight"))
    {
      Logic.Input(new PlayerLogic.Input.ToggleFlashlight());
      GetViewport().SetInputAsHandled();
    }
  }

  public override void _ExitTree()
  {
    if (Repo is not null)
    {
      Repo.OutOfHealth -= OnOutOfHealth;
    }

    Logic.Stop();
    _binding.Dispose();
  }

  public bool IsAlive => Repo is not null && Repo.Health.Value > 0;

  /// <summary>Applies incoming damage and announces it on the event bus.</summary>
  public void ApplyDamage(in DamageInfo info)
  {
    if (Repo is null || !IsAlive)
    {
      return;
    }

    Repo.Damage(info.Amount);
    Bootstrap.Instance.Events.Publish(
      new GameEvents.PlayerDamaged(info.Amount, Repo.Health.Value, info.Source));
  }

  private void OnOutOfHealth()
    => Bootstrap.Instance.Events.Publish(new GameEvents.PlayerDied());

  private void ReadInput()
  {
    var direction = Input.GetVector("move_left", "move_right", "move_forward", "move_back");
    MoveInput = direction;

    if (DebugOutput.Verbose)
    {
      DebugOutput.Trace($"[DEBUG] Player.ReadInput: direction={direction}");
    }

    Logic.Input(new PlayerLogic.Input.Move(direction.X, direction.Y));
    Logic.Input(new PlayerLogic.Input.Sprint(Input.IsActionPressed("sprint")));

    if (Input.IsActionJustPressed("crouch"))
    {
      _crouched = !_crouched;
      Logic.Input(new PlayerLogic.Input.Crouch(_crouched));
    }

    if (Input.IsActionJustPressed("jump"))
    {
      WantsToJump = true;
    }
  }

  private void OnSetEnabled(bool enabled)
  {
    InputEnabled = enabled;
    DebugOutput.Log($"[DEBUG] Player.OnSetEnabled: enabled={enabled}, InputEnabled={InputEnabled}");
    if (!enabled)
    {
      MoveInput = Vector2.Zero;
      WantsToJump = false;
      Velocity = Vector3.Zero;
    }
  }

  private void OnSetCrouched(bool crouched)
  {
    _crouched = crouched;
    var height = crouched ? CrouchHeight : StandHeight;

    if (_capsule is not null)
    {
      _capsule.Height = height + 0.1f;
    }

    var tween = CreateTween();
    tween.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    tween.TweenProperty(Head, "position:y", height, 0.15f);
  }

  private void OnSetFlashlight(bool on)
  {
    FlashlightOn = on;
    Flashlight.Visible = on;
  }

  private void OnFootstep()
    => Bootstrap.Instance.AudioRepo.PlaySfx("footstep", -14f);

  private void OnDamaged()
    => Bootstrap.Instance.AudioRepo.PlaySfx("hurt", -8f);

  private void OnDied()
  {
    InputEnabled = false;
    MoveInput = Vector2.Zero;
  }
}
