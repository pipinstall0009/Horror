namespace Horror.Logic.Combat;

using System;
using System.Collections.Generic;
using System.Linq;
using Chickensoft.Collections;

/// <summary>One weapon the player carries: its stats plus its own ammo pool.</summary>
public sealed class WeaponSlot : IDisposable
{
  public WeaponSlot(WeaponStats stats)
  {
    Stats = stats;
    Ammo = new WeaponRepo();
    Ammo.Configure(stats.MagazineSize, stats.MagazineSize, stats.ReserveAmmo);
  }

  public WeaponStats Stats { get; }

  public IWeaponRepo Ammo { get; }

  /// <summary>Melee profile used while this weapon is equipped.</summary>
  public MeleeStats Melee => Stats.Melee;

  public void Reset() => Ammo.Reset();

  public void Dispose() => Ammo.Dispose();
}

/// <summary>Ammo snapshot of one slot, used by the save system.</summary>
public readonly record struct WeaponAmmoState(string Id, int Ammo, int Reserve);

/// <summary>
/// The player's combat state: which weapons are carried, which one is equipped,
/// and the transient values the logic block and the HUD both need (spread bloom,
/// aiming, blocking). Kept out of the logic block so views observe live values
/// and saves read a snapshot without asking the block anything.
/// </summary>
public interface ICombatRepo : IDisposable
{
  IAutoProp<string> CurrentId { get; }
  IAutoProp<int> CurrentSlot { get; }
  IAutoProp<float> Bloom { get; }
  IAutoProp<bool> Aiming { get; }
  IAutoProp<bool> Blocking { get; }

  IReadOnlyList<WeaponSlot> Slots { get; }

  WeaponSlot? Current { get; }

  /// <summary>Melee profile of the equipped weapon.</summary>
  MeleeStats Melee { get; }

  bool Ranged { get; }

  /// <summary>Seconds since the block was raised (drives parry timing).</summary>
  double BlockSeconds { get; }

  /// <summary>Replaces the loadout and equips <paramref name="startingWeaponId"/>.</summary>
  void Configure(IEnumerable<WeaponStats> weapons, string startingWeaponId);

  bool Equip(string weaponId);
  bool EquipSlot(int slot);
  bool NextSlot();

  WeaponSlot? Find(string weaponId);

  void SetBloom(float bloom);
  void SetAiming(bool aiming);
  void SetBlocking(bool blocking);

  /// <summary>Advances the block timer; called once per frame by the view.</summary>
  void Tick(double delta);

  IReadOnlyList<WeaponAmmoState> SnapshotAmmo();

  void RestoreAmmo(string currentWeaponId, IEnumerable<WeaponAmmoState> ammo);

  void Reset();
}

public sealed class CombatRepo : ICombatRepo
{
  private readonly List<WeaponSlot> _slots = new();
  private readonly AutoProp<string> _currentId = new(string.Empty);
  private readonly AutoProp<int> _currentSlot = new(-1);
  private readonly AutoProp<float> _bloom = new(0f);
  private readonly AutoProp<bool> _aiming = new(false);
  private readonly AutoProp<bool> _blocking = new(false);

  private double _blockSeconds;

  /// <summary>
  /// Ammo restored before the player existed (a save is read before the level
  /// spawns one). Held here and applied as soon as the loadout is known, so the
  /// order of save chunks never matters.
  /// </summary>
  private List<WeaponAmmoState>? _pendingAmmo;
  private string? _pendingWeaponId;

  public IAutoProp<string> CurrentId => _currentId;
  public IAutoProp<int> CurrentSlot => _currentSlot;
  public IAutoProp<float> Bloom => _bloom;
  public IAutoProp<bool> Aiming => _aiming;
  public IAutoProp<bool> Blocking => _blocking;

  public IReadOnlyList<WeaponSlot> Slots => _slots;

  public WeaponSlot? Current
    => _currentSlot.Value >= 0 && _currentSlot.Value < _slots.Count ? _slots[_currentSlot.Value] : null;

  public MeleeStats Melee => Current?.Melee ?? new MeleeStats();

  public bool Ranged => Current?.Stats.Ranged ?? false;

  public double BlockSeconds => _blockSeconds;

  public void Configure(IEnumerable<WeaponStats> weapons, string startingWeaponId)
  {
    var stats = weapons.ToList();

    if (HasSameLoadout(stats))
    {
      // The same loadout again (level reload, respawn): keep the live ammo, which
      // may just have arrived from a save.
      ApplyPending(startingWeaponId);
      return;
    }

    foreach (var slot in _slots)
    {
      slot.Dispose();
    }

    _slots.Clear();

    foreach (var weapon in stats)
    {
      _slots.Add(new WeaponSlot(weapon));
    }

    if (_slots.Count == 0)
    {
      _currentId.OnNext(string.Empty);
      _currentSlot.OnNext(-1);
      return;
    }

    ApplyPending(startingWeaponId);
  }

  /// <summary>True when the carried weapons are exactly the ones already configured.</summary>
  private bool HasSameLoadout(List<WeaponStats> stats)
  {
    if (_slots.Count == 0 || _slots.Count != stats.Count)
    {
      return false;
    }

    for (var i = 0; i < stats.Count; i++)
    {
      if (!string.Equals(_slots[i].Stats.Id, stats[i].Id, StringComparison.Ordinal))
      {
        return false;
      }
    }

    return true;
  }

  /// <summary>Applies restored ammo and equips the restored weapon, if any.</summary>
  private void ApplyPending(string fallbackWeaponId)
  {
    if (_pendingAmmo is not null)
    {
      foreach (var state in _pendingAmmo)
      {
        Find(state.Id)?.Ammo.Restore(state.Ammo, state.Reserve);
      }
    }

    var target = !string.IsNullOrEmpty(_pendingWeaponId) ? _pendingWeaponId : fallbackWeaponId;
    _pendingAmmo = null;
    _pendingWeaponId = null;

    if (Equip(target) || _slots.Count == 0)
    {
      return;
    }

    Equip(_slots[0].Stats.Id);
  }

  public bool Equip(string weaponId)
  {
    for (var i = 0; i < _slots.Count; i++)
    {
      if (!string.Equals(_slots[i].Stats.Id, weaponId, StringComparison.Ordinal))
      {
        continue;
      }

      EquipSlot(i);
      return true;
    }

    return false;
  }

  public bool EquipSlot(int slot)
  {
    if (slot < 0 || slot >= _slots.Count)
    {
      return false;
    }

    if (_currentSlot.Value == slot)
    {
      return false;
    }

    _currentSlot.OnNext(slot);
    _currentId.OnNext(_slots[slot].Stats.Id);
    SetBloom(0f);
    SetAiming(false);
    return true;
  }

  public bool NextSlot()
  {
    if (_slots.Count <= 1)
    {
      return false;
    }

    var next = (_currentSlot.Value + 1) % _slots.Count;
    return EquipSlot(next);
  }

  public WeaponSlot? Find(string weaponId)
    => _slots.FirstOrDefault(slot => string.Equals(slot.Stats.Id, weaponId, StringComparison.Ordinal));

  public void SetBloom(float bloom) => _bloom.OnNext(MathF.Max(bloom, 0f));

  public void SetAiming(bool aiming) => _aiming.OnNext(aiming);

  public void SetBlocking(bool blocking)
  {
    if (_blocking.Value == blocking)
    {
      return;
    }

    _blocking.OnNext(blocking);
    _blockSeconds = 0d;
  }

  public void Tick(double delta)
  {
    if (_blocking.Value)
    {
      _blockSeconds += delta;
    }
  }

  public IReadOnlyList<WeaponAmmoState> SnapshotAmmo()
    => _slots
      .Select(slot => new WeaponAmmoState(slot.Stats.Id, slot.Ammo.Ammo.Value, slot.Ammo.Reserve.Value))
      .ToList();

  public void RestoreAmmo(string currentWeaponId, IEnumerable<WeaponAmmoState> ammo)
  {
    _pendingWeaponId = currentWeaponId;
    _pendingAmmo = ammo.ToList();

    if (_slots.Count > 0)
    {
      ApplyPending(_slots[0].Stats.Id);
    }
  }

  public void Reset()
  {
    foreach (var slot in _slots)
    {
      slot.Reset();
    }

    _pendingAmmo = null;
    _pendingWeaponId = null;

    SetBloom(0f);
    SetAiming(false);
    _blocking.OnNext(false);
    _blockSeconds = 0d;
  }

  public void Dispose()
  {
    foreach (var slot in _slots)
    {
      slot.Dispose();
    }

    _slots.Clear();

    _currentId.OnCompleted();
    _currentId.Dispose();
    _currentSlot.OnCompleted();
    _currentSlot.Dispose();
    _bloom.OnCompleted();
    _bloom.Dispose();
    _aiming.OnCompleted();
    _aiming.Dispose();
    _blocking.OnCompleted();
    _blocking.Dispose();

    GC.SuppressFinalize(this);
  }
}
