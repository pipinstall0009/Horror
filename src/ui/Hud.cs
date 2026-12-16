namespace Horror.Ui;

using System.Collections.Generic;
using System.Linq;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Items;
using Horror.Logic.Combat;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;
using Horror.Logic.Player;

/// <summary>
/// Heads-up display: vitals, crosshair, interaction prompt, objective tracker and
/// inventory summary. Every panel is driven by a repository, so gameplay systems
/// never touch the HUD directly.
/// </summary>
public partial class Hud : Control
{
  private IPlayerRepo _player = null!;
  private IInteractionRepo _interaction = null!;
  private IInventoryRepo _inventory = null!;
  private IObjectiveRepo _objectives = null!;
  private IWeaponRepo _weapon = null!;
  private ItemCatalog? _catalog;

  private ProgressBar _health = null!;
  private ProgressBar _stamina = null!;
  private ProgressBar _battery = null!;
  private Label _batteryLabel = null!;
  private Label _ammoLabel = null!;
  private Label _prompt = null!;
  private Label _tracker = null!;
  private Label _inventoryLabel = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;
    Visible = false;

    BuildUi();

    var services = Bootstrap.Instance.Services;
    _player = services.Get<IPlayerRepo>();
    _player.Health.Sync += OnHealth;
    _player.MaxHealth.Sync += OnMaxHealth;
    _player.Stamina.Sync += OnStamina;
    _player.Battery.Sync += OnBattery;

    _interaction = services.Get<IInteractionRepo>();
    _interaction.Prompt.Sync += OnPromptChanged;

    _inventory = services.Get<IInventoryRepo>();
    _inventory.Changed += OnInventoryChanged;

    _objectives = services.Get<IObjectiveRepo>();
    _objectives.Changed += OnObjectivesChanged;

    _weapon = services.Get<IWeaponRepo>();
    _weapon.Ammo.Sync += OnAmmoChanged;
    _weapon.Reserve.Sync += OnAmmoChanged;

    services.TryGet<ItemCatalog>(out _catalog);

    RefreshHealth();
    RefreshStamina();
    RefreshBattery();
    RefreshPrompt();
    RefreshInventory();
    RefreshObjectives();
    RefreshAmmo();
  }

  public override void _ExitTree()
  {
    if (_player is not null)
    {
      _player.Health.Sync -= OnHealth;
      _player.MaxHealth.Sync -= OnMaxHealth;
      _player.Stamina.Sync -= OnStamina;
      _player.Battery.Sync -= OnBattery;
    }

    if (_interaction is not null)
    {
      _interaction.Prompt.Sync -= OnPromptChanged;
    }

    if (_inventory is not null)
    {
      _inventory.Changed -= OnInventoryChanged;
    }

    if (_objectives is not null)
    {
      _objectives.Changed -= OnObjectivesChanged;
    }

    if (_weapon is not null)
    {
      _weapon.Ammo.Sync -= OnAmmoChanged;
      _weapon.Reserve.Sync -= OnAmmoChanged;
    }
  }

  private void OnHealth(int value) => RefreshHealth();
  private void OnMaxHealth(int value) => RefreshHealth();
  private void OnStamina(float value) => RefreshStamina();
  private void OnBattery(float value) => RefreshBattery();
  private void OnAmmoChanged(int value) => RefreshAmmo();
  private void OnPromptChanged(string value) => RefreshPrompt();
  private void OnInventoryChanged(ItemStack stack) => RefreshInventory();
  private void OnObjectivesChanged(ObjectiveInfo objective) => RefreshObjectives();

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

    BuildVitals();

    _prompt = Ui.Label(string.Empty, 16, new Color(0.95f, 0.95f, 0.8f));
    _prompt.HorizontalAlignment = HorizontalAlignment.Center;
    _prompt.SetAnchorsPreset(LayoutPreset.Center);
    _prompt.OffsetLeft = -280;
    _prompt.OffsetRight = 280;
    _prompt.OffsetTop = 44;
    _prompt.OffsetBottom = 76;
    AddChild(_prompt);

    _tracker = Ui.Label(string.Empty, 14, new Color(0.8f, 0.9f, 0.8f));
    _tracker.SetAnchorsPreset(LayoutPreset.TopLeft);
    _tracker.OffsetLeft = 28;
    _tracker.OffsetTop = 24;
    _tracker.OffsetRight = 460;
    AddChild(_tracker);

    _inventoryLabel = Ui.Label(string.Empty, 14);
    _inventoryLabel.HorizontalAlignment = HorizontalAlignment.Right;
    _inventoryLabel.SetAnchorsPreset(LayoutPreset.BottomRight);
    _inventoryLabel.OffsetLeft = -300;
    _inventoryLabel.OffsetTop = -160;
    _inventoryLabel.OffsetRight = -28;
    _inventoryLabel.OffsetBottom = -24;
    AddChild(_inventoryLabel);
  }

  private void BuildVitals()
  {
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

    _ammoLabel = Ui.Label("0 / 0", 20);
    _ammoLabel.HorizontalAlignment = HorizontalAlignment.Right;
    batteryBox.AddChild(_ammoLabel);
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
    => _health.Value = _player.MaxHealth.Value <= 0
      ? 0
      : 100.0 * _player.Health.Value / _player.MaxHealth.Value;

  private void RefreshStamina()
    => _stamina.Value = _player.MaxStamina.Value <= 0
      ? 0
      : 100.0 * _player.Stamina.Value / _player.MaxStamina.Value;

  private void RefreshBattery()
  {
    var percent = _player.MaxBattery.Value <= 0
      ? 0
      : 100.0 * _player.Battery.Value / _player.MaxBattery.Value;

    _battery.Value = percent;
    _batteryLabel.Text = $"ФОНАРЬ {percent:0}%";
  }

  private void RefreshPrompt() => _prompt.Text = _interaction.Prompt.Value;

  private void RefreshAmmo()
    => _ammoLabel.Text = $"{_weapon.Ammo.Value} / {_weapon.Reserve.Value}";

  private void RefreshInventory()
  {
    if (_inventory.Items.Count == 0)
    {
      _inventoryLabel.Text = string.Empty;
      return;
    }

    var lines = new List<string> { "ИНВЕНТАРЬ" };
    foreach (var stack in _inventory.Items)
    {
      var name = _catalog?.DisplayName(stack.ItemId) ?? stack.ItemId;
      lines.Add($"{name} x{stack.Amount}");
    }

    _inventoryLabel.Text = string.Join('\n', lines);
  }

  private void RefreshObjectives()
  {
    var tracked = _objectives.Objectives
      .Where(objective =>
        objective.State is EObjectiveState.Active or EObjectiveState.Completed)
      .ToList();

    if (tracked.Count == 0)
    {
      _tracker.Text = string.Empty;
      return;
    }

    var lines = new List<string> { "ЦЕЛИ" };
    lines.AddRange(tracked.Select(objective =>
      (objective.State == EObjectiveState.Completed ? "[x] " : "[ ] ") + objective.Title));

    _tracker.Text = string.Join('\n', lines);
  }
}
