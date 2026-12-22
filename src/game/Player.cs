namespace Horror.Gameplay;

using Godot;
using Horror.Framework;
using Horror.Gameplay.Combat;
using Horror.Gameplay.Components;
using Horror.Gameplay.Interaction;
using Horror.Gameplay.Weapons;
using Horror.Logic.Combat;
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
  [Export(PropertyHint.Range, "0,1,0.01")] public float ExhaustedSpeedScale { get; set; } = 0.55f;
  [Export(PropertyHint.Range, "0,100,1")] public float ExhaustedThreshold { get; set; } = 1f;
  [Export(PropertyHint.Range, "0.0001,0.01,0.0001")] public float MouseRadiansPerPixel { get; set; } = 0.0022f;
  [Export] public float WalkSpeed { get; set; } = 3.4f;
  [Export] public float JumpVelocity { get; set; } = 4.6f;
  [Export] public float Gravity { get; set; } = 14f;
  [Export] public float StandHeight { get; set; } = 1.65f;
  [Export] public bool ExplorationOnly { get; set; }
  [Export] public float CrouchHeight { get; set; } = 0.95f;
  [Export] public float BatteryDrainPerSecond { get; set; } = 0.5f;

  public PlayerLogic Logic { get; } = new();
  public IPlayerRepo Repo { get; private set; } = null!;
  public Node3D Head { get; private set; } = null!;
  public Camera3D Camera { get; private set; } = null!;
  public SpotLight3D Flashlight { get; private set; } = null!;

  public float SpeedMultiplier { get; set; } = 1f;
  private bool _inputEnabled;
  private Horror.Logic.IAppRepo? _app;
  public bool InputEnabled => _inputEnabled && (_app?.MouseReleases.Value ?? 0) == 0;
  public Vector2 MoveInput { get; set; }
  public bool WantsToJump { get; set; }
  public float Yaw { get; set; }
  public float Pitch { get; set; }
  public bool FlashlightOn { get; private set; }

  public string StateLabel { get; private set; } = nameof(PlayerLogic.State.Disabled);

  /// <summary>
  /// The components this player owns. Held as properties so systems can talk to
  /// each other through the node that owns them instead of searching the tree.
  /// </summary>
  public PlayerMovementComponent? Movement { get; private set; }
  public MouseLookComponent? Look { get; private set; }
  public CameraEffectsComponent? CameraEffects { get; private set; }
  public InteractionComponent? Interaction { get; private set; }
  public WeaponComponent? Combat { get; private set; }

  private PlayerLogic.IBinding _binding = null!;
  private CollisionShape3D? _bodyShape;
  private bool _crouched;

  public override void _Ready()
  {
    AddToGroup("state");
    AddToGroup("player");

    // Resolve children defensively: a broken player must not take the whole run
    // down with an exception inside _Ready.
    var head = GetNodeOrNull<Node3D>("Head");
    var camera = head?.GetNodeOrNull<Camera3D>("Camera");
    var flashlight = head?.GetNodeOrNull<SpotLight3D>("Flashlight");
    _bodyShape = GetNodeOrNull<CollisionShape3D>("Collision");

    if (head is null || camera is null || flashlight is null)
    {
      Bootstrap.Instance.Logger.Error(
        "Сцена игрока повреждена: нет узла Head/Camera/Flashlight.");
      return;
    }

    Head = head;
    Head.Position = Vector3.Up * StandHeight;
    SetBodyHeight(StandHeight);
    Camera = camera;
    Flashlight = flashlight;
    Repo = Bootstrap.Instance.Services.Get<IPlayerRepo>();
    _app = Bootstrap.Instance.Services.Get<Horror.Logic.IAppRepo>();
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

    var app = Bootstrap.Instance;
    var rules = app.Services.Get<Horror.Logic.Session.RunRules>();
    var combat = app.Services.Get<ICombatRepo>();
    var components = app.Components.Manager;
    Movement = components.Add(new PlayerMovementComponent(this, app.AudioRepo));
    Look = components.Add(new MouseLookComponent(this, app.Options));
    CameraEffects = components.Add(new CameraEffectsComponent(this, app.Options, combat, rules.StreamSeed(3)));
    Interaction = components.Add(new InteractionComponent(this, app.Services.Get<Horror.Logic.Interaction.IInteractionRepo>(), app.Events));
    if (!ExplorationOnly)
    {
      Combat = components.Add(new WeaponComponent(this, combat, app.Events, app.AudioRepo, rules));
    }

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
    Repo?.OutOfHealth -= OnOutOfHealth;

    if (_binding is not null)
    {
      Logic.Stop();
      _binding.Dispose();
    }
  }

  public bool IsAlive => Repo is not null && Repo.Health.Value > 0;

  /// <summary>
  /// Applies incoming damage and announces it on the event bus. A raised guard
  /// reduces frontal hits — and negates them outright when raised in time, which
  /// is the parry.
  /// </summary>
  public void ApplyDamage(in DamageInfo info)
  {
    if (Repo is null || !IsAlive)
    {
      return;
    }

    var amount = info.Amount;

    if (Bootstrap.Instance.Services.TryGet<ICombatRepo>(out var combat)
      && combat is not null
      && combat.Blocking.Value)
    {
      // The guard rule itself lives in the logic layer; the engine only supplies
      // the facts it alone can know.
      var result = CombatRules.Resolve(
        amount,
        true,
        IsFrontal(info.Origin),
        combat.BlockSeconds,
        combat.Melee
      );

      amount = result.Amount;

      if (result.StaminaCost > 0f)
      {
        Repo.DrainStamina(result.StaminaCost);
      }

      if (result.Parried)
      {
        Bootstrap.Instance.AudioRepo.PlaySfx("parry", -4f);
      }
      else if (result.Blocked)
      {
        Bootstrap.Instance.AudioRepo.PlaySfx("block_hit", -6f);
      }
    }

    // A heavy blow interrupts whatever the player was doing.
    Combat?.OnOwnerHit(info);

    if (amount > 0)
    {
      Repo.Damage(amount);
    }

    Bootstrap.Instance.Events.Publish(new GameEvents.PlayerDamaged(
      amount,
      Repo.Health.Value,
      info.Source,
      info.Origin.X,
      info.Origin.Z
    ));
  }

  /// <summary>True when the blow came from the half-space the player is facing.</summary>
  private bool IsFrontal(Vector3 origin)
  {
    var toAttacker = origin - GlobalPosition;
    toAttacker.Y = 0f;

    if (toAttacker.LengthSquared() < 0.0001f)
    {
      return true;
    }

    var forward = -GlobalTransform.Basis.Z;
    forward.Y = 0f;

    return forward.Normalized().Dot(toAttacker.Normalized()) > 0f;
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
    _inputEnabled = enabled;
    DebugOutput.Log($"[DEBUG] Player.OnSetEnabled: enabled={enabled}, InputEnabled={InputEnabled}");
    if (!enabled)
    {
      MoveInput = Vector2.Zero;
      WantsToJump = false;
      Velocity = Vector3.Zero;
    }
  }

  private void SetBodyHeight(float eyeHeight)
  {
    if (_bodyShape?.Shape is CapsuleShape3D capsule)
    {
      capsule.Height = eyeHeight + 0.1f;
      _bodyShape.Position = Vector3.Up * (capsule.Height / 2f);
    }
  }

  private void OnSetCrouched(bool crouched)
  {
    _crouched = crouched;
    var height = crouched ? CrouchHeight : StandHeight;

    SetBodyHeight(height);

    var tween = CreateTween();
    tween.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
    tween.TweenProperty(Head, "position:y", height, 0.15f);
  }

  private void OnSetFlashlight(bool on)
  {
    FlashlightOn = on;
    Flashlight.Visible = on;
  }

  private static void OnFootstep()
    => Bootstrap.Instance.AudioRepo.PlaySfx("footstep", -14f);

  private static void OnDamaged()
    => Bootstrap.Instance.AudioRepo.PlaySfx("hurt", -8f);

  private void OnDied()
  {
    _inputEnabled = false;
    MoveInput = Vector2.Zero;
  }
}
