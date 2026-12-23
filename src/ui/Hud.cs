namespace Horror.Ui;

using System.Collections.Generic;
using System.Linq;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Items;
using Horror.Logic.Interaction;
using Horror.Logic.Items;
using Horror.Logic.Objectives;
using Horror.Logic.Player;
using Horror.Ui.Combat;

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
  private ItemCatalog? _catalog;

  private ProgressBar _health = null!;
  private ProgressBar _stamina = null!;
  private ProgressBar _battery = null!;
  private Label _batteryLabel = null!;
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

    services.TryGet<ItemCatalog>(out _catalog);

    RefreshHealth();
    RefreshStamina();
    RefreshBattery();
    RefreshPrompt();
    RefreshInventory();
    RefreshObjectives();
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

    _interaction?.Prompt.Sync -= OnPromptChanged;

    _inventory?.Changed -= OnInventoryChanged;

    _objectives?.Changed -= OnObjectivesChanged;
  }

  private void OnHealth(int value) => RefreshHealth();
  private void OnMaxHealth(int value) => RefreshHealth();
  private void OnStamina(float value) => RefreshStamina();
  private void OnBattery(float value) => RefreshBattery();
  private void OnPromptChanged(string value) => RefreshPrompt();
  private void OnInventoryChanged(ItemStack stack) => RefreshInventory();
  private void OnObjectivesChanged(ObjectiveInfo objective) => RefreshObjectives();

  public void SetExplorationMode(bool exploring)
  {
    foreach (var child in GetChildren())
    {
      if (child is CanvasItem item && child != _prompt)
      {
        item.Visible = !exploring;
      }
    }
  }

  private void BuildUi()
  {
    // Combat feedback lives in its own widgets: they read the combat repo and the
    // event bus directly, so this screen never has to know about weapons.
    AddChild(new Crosshair { Name = "Crosshair" });
    AddChild(new DamageIndicator { Name = "DamageIndicator" });

    BuildVitals();

    _prompt = Ui.Label(string.Empty, 18, new Color("fff3df"));
    _prompt.AddThemeConstantOverride("outline_size", 2);
    _prompt.AddThemeStyleboxOverride("normal", new StyleBoxFlat
    {
      BgColor = new Color("101518d9"),
      ContentMarginLeft = 16,
      ContentMarginRight = 16,
      ContentMarginTop = 7,
      ContentMarginBottom = 7,
      BorderWidthLeft = 2,
      BorderColor = new Color("cfa774")
    });
    _prompt.GrowHorizontal = GrowDirection.Both;
    _prompt.AddThemeColorOverride("font_outline_color", new Color("090e11d9"));
    _prompt.HorizontalAlignment = HorizontalAlignment.Center;
    _prompt.SetAnchorsPreset(LayoutPreset.Center);
    _prompt.OffsetLeft = 0;
    _prompt.OffsetRight = 0;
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
    _inventoryLabel.OffsetTop = -250;
    _inventoryLabel.OffsetRight = -28;
    _inventoryLabel.OffsetBottom = -120;
    AddChild(_inventoryLabel);

    // Weapon readout sits under the inventory, above the bottom edge.
    AddChild(new WeaponStatusWidget { Name = "WeaponStatus" });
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

  private void RefreshPrompt()
  {
    _prompt.Text = _interaction.Prompt.Value;
    _prompt.Visible = !string.IsNullOrWhiteSpace(_prompt.Text);
    _prompt.OffsetLeft = _prompt.OffsetRight = 0;
    _prompt.ResetSize();
    _prompt.Position = new Vector2((Size.X - _prompt.Size.X) / 2, (Size.Y / 2) + 44);
  }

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
