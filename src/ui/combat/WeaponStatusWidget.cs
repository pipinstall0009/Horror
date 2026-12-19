namespace Horror.Ui.Combat;

using System;
using Godot;
using Horror.Framework;
using Horror.Logic.Combat;
using Horror.Logic.Events;

/// <summary>
/// Weapon readout: name and firing mode, magazine over reserve, a low-ammo
/// warning and the reload progress bar. It only reads the combat repo and the
/// event bus, so the weapon system does not know it exists.
/// </summary>
public partial class WeaponStatusWidget : Control
{
  private static readonly Color Normal = new(1f, 1f, 1f, 0.85f);
  private static readonly Color Low = new(1f, 0.55f, 0.35f);
  private static readonly Color Empty = new(1f, 0.3f, 0.25f);

  private ICombatRepo? _combat;
  private IDisposable? _startSubscription;
  private IDisposable? _finishSubscription;
  private Label _name = null!;
  private Label _ammo = null!;
  private ProgressBar _reload = null!;
  private float _remaining;
  private float _duration;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
    MouseFilter = MouseFilterEnum.Ignore;

    Bootstrap.Instance.Services.TryGet<ICombatRepo>(out _combat);
    _startSubscription = Bootstrap.Instance.Events.Subscribe<GameEvents.ReloadStarted>(OnReloadStarted);
    _finishSubscription = Bootstrap.Instance.Events.Subscribe<GameEvents.ReloadFinished>(OnReloadFinished);

    var box = new VBoxContainer
    {
      Alignment = BoxContainer.AlignmentMode.End,
      AnchorRight = 1f,
      AnchorBottom = 1f,
      OffsetLeft = -320,
      OffsetTop = -104,
      OffsetRight = -28,
      OffsetBottom = -34
    };
    box.AddThemeConstantOverride("separation", 4);
    AddChild(box);

    _name = Ui.Label(string.Empty, 14, Normal);
    _name.HorizontalAlignment = HorizontalAlignment.Right;
    box.AddChild(_name);

    _reload = new ProgressBar
    {
      MinValue = 0,
      MaxValue = 1,
      Value = 0,
      ShowPercentage = false,
      Visible = false,
      CustomMinimumSize = new Vector2(280, 6),
    };
    _reload.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = new Color(0.9f, 0.8f, 0.35f) });
    _reload.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.6f) });
    box.AddChild(_reload);

    _ammo = Ui.Label("0 / 0", 26, Normal);
    _ammo.HorizontalAlignment = HorizontalAlignment.Right;
    box.AddChild(_ammo);

    SetProcess(true);
    Refresh();
  }

  public override void _ExitTree()
  {
    _startSubscription?.Dispose();
    _finishSubscription?.Dispose();
    _startSubscription = null;
    _finishSubscription = null;
  }

  public override void _Process(double delta)
  {
    if (_duration > 0f)
    {
      _remaining = Mathf.Max(_remaining - (float)delta, 0f);
      _reload.Value = 1.0 - (_remaining / _duration);

      if (_remaining <= 0f)
      {
        _duration = 0f;
        _reload.Visible = false;
      }
    }

    Refresh();
  }

  private void OnReloadStarted(GameEvents.ReloadStarted started)
  {
    _duration = (float)started.Seconds;
    _remaining = _duration;
    _reload.Value = 0;
    _reload.Visible = true;
  }

  private void OnReloadFinished(GameEvents.ReloadFinished finished)
  {
    _duration = 0f;
    _remaining = 0f;
    _reload.Visible = false;
  }

  private (WeaponStats? Stats, int Ammo, int Reserve, int Magazine) _last;

  private void Refresh()
  {
    var slot = _combat?.Current;
    var next = (slot?.Stats, slot?.Ammo.Ammo.Value ?? 0, slot?.Ammo.Reserve.Value ?? 0, slot?.Ammo.MagazineSize.Value ?? 0);
    if (_last == next)
    {
      return;
    }

    _last = next;

    if (slot is null)
    {
      _name.Text = string.Empty;
      _ammo.Text = string.Empty;
      return;
    }

    _name.Text = $"{slot.Stats.DisplayName}  {DescribeMode(slot.Stats)}";

    if (!slot.Stats.Ranged)
    {
      _ammo.Text = string.Empty;
      return;
    }

    var ammo = slot.Ammo.Ammo.Value;
    var reserve = slot.Ammo.Reserve.Value;
    var magazine = Mathf.Max(slot.Ammo.MagazineSize.Value, 1);

    _ammo.Text = $"{ammo} / {reserve}";
    _ammo.AddThemeColorOverride(
      "font_color",
      ammo == 0 ? Empty : ammo <= magazine / 4 ? Low : Normal
    );
  }

  private static string DescribeMode(WeaponStats stats) => stats.Mode switch
  {
    EFireMode.Auto => "АВТО",
    EFireMode.Burst => "ОЧЕРЕДЬ",
    EFireMode.Semi => "ОДИНОЧНЫЙ",
    EFireMode.None => "БЛИЖНИЙ БОЙ",
    _ => "БЛИЖНИЙ БОЙ",
  };
}
