namespace Horror.Ui;

using Godot;
using Horror.Framework;
using Horror.Logic.Player;

/// <summary>Heads-up display: health, stamina, flashlight battery and crosshair.</summary>
public partial class Hud : Control
{
  private IPlayerRepo _repo = null!;

  private ProgressBar _health = null!;
  private ProgressBar _stamina = null!;
  private ProgressBar _battery = null!;
  private Label _batteryLabel = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;
    Visible = false;

    BuildUi();

    _repo = Bootstrap.Instance.Services.Get<IPlayerRepo>();
    _repo.Health.Sync += OnHealth;
    _repo.MaxHealth.Sync += OnMaxHealth;
    _repo.Stamina.Sync += OnStamina;
    _repo.Battery.Sync += OnBattery;

    RefreshHealth();
    RefreshStamina();
    RefreshBattery();
  }

  public override void _ExitTree()
  {
    if (_repo is null)
    {
      return;
    }

    _repo.Health.Sync -= OnHealth;
    _repo.MaxHealth.Sync -= OnMaxHealth;
    _repo.Stamina.Sync -= OnStamina;
    _repo.Battery.Sync -= OnBattery;
  }

  private void OnHealth(int value) => RefreshHealth();
  private void OnMaxHealth(int value) => RefreshHealth();
  private void OnStamina(float value) => RefreshStamina();
  private void OnBattery(float value) => RefreshBattery();

  private void BuildUi()
  {
    var crosshair = Ui.Label("+", 22, new Color(1f, 1f, 1f, 0.75f));
    crosshair.HorizontalAlignment = HorizontalAlignment.Center;
    crosshair.VerticalAlignment = VerticalAlignment.Center;
    crosshair.SetAnchorsPreset(LayoutPreset.Center);
    crosshair.OffsetLeft = -12;
    crosshair.OffsetTop = -16;
    crosshair.OffsetRight = 12;
    crosshair.OffsetBottom = 16;
    AddChild(crosshair);

    var bottomLeft = new VBoxContainer
    {
      Position = new Vector2(28, 0),
    };
    bottomLeft.SetAnchorsPreset(LayoutPreset.BottomLeft);
    bottomLeft.OffsetTop = -150;
    bottomLeft.OffsetLeft = 28;
    bottomLeft.AddThemeConstantOverride("separation", 8);
    AddChild(bottomLeft);

    _health = CreateBar(new Color(0.75f, 0.15f, 0.15f));
    _stamina = CreateBar(new Color(0.85f, 0.75f, 0.2f));
    _battery = CreateBar(new Color(0.35f, 0.75f, 0.9f));

    bottomLeft.AddChild(Ui.Label("ЗДОРОВЬЕ", 12));
    bottomLeft.AddChild(_health);
    bottomLeft.AddChild(Ui.Label("ВЫНОСЛИВОСТЬ", 12));
    bottomLeft.AddChild(_stamina);

    var batteryBox = new VBoxContainer { Position = new Vector2(-260, 28) };
    batteryBox.SetAnchorsPreset(LayoutPreset.TopRight);
    batteryBox.OffsetLeft = -260;
    batteryBox.OffsetTop = 28;
    batteryBox.AddThemeConstantOverride("separation", 4);
    AddChild(batteryBox);

    _batteryLabel = Ui.Label("ФОНАРЬ 100%", 12);
    _batteryLabel.HorizontalAlignment = HorizontalAlignment.Right;
    batteryBox.AddChild(_batteryLabel);
    batteryBox.AddChild(_battery);
  }

  private static ProgressBar CreateBar(Color color)
  {
    var bar = new ProgressBar
    {
      MinValue = 0,
      MaxValue = 100,
      Value = 100,
      ShowPercentage = false,
      CustomMinimumSize = new Vector2(240, 14),
    };

    var fill = new StyleBoxFlat { BgColor = color, CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3 };
    var background = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.6f), CornerRadiusTopLeft = 3, CornerRadiusTopRight = 3, CornerRadiusBottomLeft = 3, CornerRadiusBottomRight = 3 };

    bar.AddThemeStyleboxOverride("fill", fill);
    bar.AddThemeStyleboxOverride("background", background);

    return bar;
  }

  private void RefreshHealth()
    => _health.Value = _repo.MaxHealth.Value <= 0
      ? 0
      : 100.0 * _repo.Health.Value / _repo.MaxHealth.Value;

  private void RefreshStamina()
    => _stamina.Value = _repo.MaxStamina.Value <= 0
      ? 0
      : 100.0 * _repo.Stamina.Value / _repo.MaxStamina.Value;

  private void RefreshBattery()
  {
    var percent = _repo.MaxBattery.Value <= 0
      ? 0
      : 100.0 * _repo.Battery.Value / _repo.MaxBattery.Value;

    _battery.Value = percent;
    _batteryLabel.Text = $"ФОНАРЬ {percent:0}%";
  }
}
