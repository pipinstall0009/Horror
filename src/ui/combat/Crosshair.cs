namespace Horror.Ui.Combat;

using System;
using Godot;
using Horror.Framework;
using Horror.Logic.Combat;
using Horror.Logic.Events;

/// <summary>
/// Dynamic crosshair: four ticks that open up with the weapon's current spread
/// and a hitmarker driven by the <see cref="GameEvents.HitLanded"/> event. Every
/// value comes from the combat repo, so the reticle tells the truth about how
/// accurate the next shot will be.
/// </summary>
public partial class Crosshair : Control
{
  private const float TICK_LENGTH = 11f;
  private const float TICK_THICKNESS = 2f;
  private const float GAP_MIN = 5f;
  private const float GAP_PER_DEGREE = 2.6f;
  private const float GAP_MAX = 40f;
  private const float MARKER_SECONDS = 0.22f;
  private const float MARKER_LENGTH = 11f;

  private static readonly Color Idle = new(1f, 1f, 1f, 0.55f);
  private static readonly Color Armed = new(1f, 1f, 1f, 0.8f);
  private static readonly Color Blocking = new(0.7f, 0.85f, 1f, 0.85f);

  private ICombatRepo? _combat;
  private IDisposable? _hitSubscription;
  private ColorRect _top = null!;
  private ColorRect _bottom = null!;
  private ColorRect _left = null!;
  private ColorRect _right = null!;
  private ColorRect _dot = null!;
  private readonly ColorRect[] _marks = new ColorRect[4];
  private float _gap = GAP_MIN;
  private float _markerTime;
  private Color _markerColor = Colors.White;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    MouseFilter = MouseFilterEnum.Ignore;

    Bootstrap.Instance.Services.TryGet<ICombatRepo>(out _combat);
    _hitSubscription = Bootstrap.Instance.Events.Subscribe<GameEvents.HitLanded>(OnHitLanded);

    _dot = AddRect(new Vector2(2f, 2f));
    _top = AddRect(new Vector2(TICK_THICKNESS, TICK_LENGTH));
    _bottom = AddRect(new Vector2(TICK_THICKNESS, TICK_LENGTH));
    _left = AddRect(new Vector2(TICK_LENGTH, TICK_THICKNESS));
    _right = AddRect(new Vector2(TICK_LENGTH, TICK_THICKNESS));

    for (var i = 0; i < _marks.Length; i++)
    {
      var mark = AddRect(new Vector2(MARKER_LENGTH, 2f));
      mark.PivotOffset = new Vector2(MARKER_LENGTH, 2f) * 0.5f;
      mark.RotationDegrees = i % 2 == 0 ? 45f : -45f;
      mark.Visible = false;
      _marks[i] = mark;
    }

    SetProcess(true);
  }

  public override void _ExitTree()
  {
    _hitSubscription?.Dispose();
    _hitSubscription = null;
  }

  public override void _Process(double delta)
  {
    var aiming = _combat?.Aiming.Value == true;
    var blocking = _combat?.Blocking.Value == true;
    var spread = _combat is null ? 0f : _combat.Bloom.Value + BaseSpread(_combat, aiming);

    var targetGap = Mathf.Clamp(GAP_MIN + (spread * GAP_PER_DEGREE), GAP_MIN, GAP_MAX);
    _gap = Mathf.Lerp(_gap, targetGap, 1f - Mathf.Exp(-14f * (float)delta));

    var centre = Size * 0.5f;
    var tint = blocking ? Blocking : _combat?.Ranged == true ? Armed : Idle;

    Layout(_dot, centre, new Vector2(2f, 2f), tint);
    Layout(_top, centre + new Vector2(0f, -_gap - (TICK_LENGTH * 0.5f)), new Vector2(TICK_THICKNESS, TICK_LENGTH), tint);
    Layout(_bottom, centre + new Vector2(0f, _gap + (TICK_LENGTH * 0.5f)), new Vector2(TICK_THICKNESS, TICK_LENGTH), tint);
    Layout(_left, centre + new Vector2(-_gap - (TICK_LENGTH * 0.5f), 0f), new Vector2(TICK_LENGTH, TICK_THICKNESS), tint);
    Layout(_right, centre + new Vector2(_gap + (TICK_LENGTH * 0.5f), 0f), new Vector2(TICK_LENGTH, TICK_THICKNESS), tint);

    if (_markerTime <= 0f)
    {
      return;
    }

    _markerTime -= (float)delta;
    var visible = _markerTime > 0f;
    var alpha = Mathf.Clamp(_markerTime / MARKER_SECONDS, 0f, 1f);

    for (var i = 0; i < _marks.Length; i++)
    {
      var mark = _marks[i];
      mark.Visible = visible;

      if (!visible)
      {
        continue;
      }

      var offset = new Vector2(i < 2 ? -1f : 1f, 0f) * (_gap + 4f);
      var vertical = new Vector2(0f, i % 2 == 0 ? -1f : 1f) * ((_gap * 0.4f) + 2f);
      Layout(mark, centre + offset + vertical, new Vector2(MARKER_LENGTH, 2f), _markerColor with { A = alpha });
    }
  }

  /// <summary>The spread of the weapon at rest, so the reticle is right on the first shot too.</summary>
  private static float BaseSpread(ICombatRepo combat, bool aiming)
    => combat.Current?.Stats is { } stats ? Mathf.Max(stats.SpreadHip - (aiming ? stats.SpreadHip - stats.SpreadAim : 0f), 0f) : 0f;

  private void OnHitLanded(GameEvents.HitLanded hit)
  {
    _markerTime = MARKER_SECONDS;
    _markerColor = hit.Killed
      ? new Color(1f, 0.25f, 0.2f)
      : hit.Critical
        ? new Color(1f, 0.75f, 0.2f)
        : Colors.White;
  }

  private ColorRect AddRect(Vector2 size)
  {
    var rect = new ColorRect
    {
      Color = Idle,
      Size = size,
      CustomMinimumSize = size,
      MouseFilter = MouseFilterEnum.Ignore,
    };

    AddChild(rect);
    return rect;
  }

  private static void Layout(ColorRect rect, Vector2 centre, Vector2 size, Color color)
  {
    rect.Position = centre - (size * 0.5f);
    rect.Size = size;
    rect.Color = color;
  }
}
