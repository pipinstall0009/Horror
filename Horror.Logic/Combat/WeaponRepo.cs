namespace Horror.Logic.Combat;

using System;

/// <summary>
/// Ammo state for the equipped weapon. Kept apart from the logic block so the HUD
/// and the save system observe live counts while the block owns the timing.
/// </summary>
public interface IWeaponRepo : IDisposable
{
  IReadOnlyValue<int> Ammo { get; }
  IReadOnlyValue<int> MagazineSize { get; }
  IReadOnlyValue<int> Reserve { get; }

  bool CanFire { get; }

  /// <summary>Takes one round out of the magazine; false when empty.</summary>
  bool ConsumeShot();

  /// <summary>Moves rounds from the reserve into the magazine; false when unable.</summary>
  bool Reload();

  /// <summary>Sets the weapon's capacity and starting ammo.</summary>
  void Configure(int magazineSize, int ammo, int reserve);

  /// <summary>Refills the magazine and reserve for a fresh run.</summary>
  void Reset();

  void Restore(int ammo, int reserve);
}

public sealed class WeaponRepo : IWeaponRepo
{
  private readonly ObservableValue<int> _ammo = new(0);
  private readonly ObservableValue<int> _magazineSize = new(12);
  private readonly ObservableValue<int> _reserve = new(0);

  private int _startingReserve;

  public IReadOnlyValue<int> Ammo => _ammo;
  public IReadOnlyValue<int> MagazineSize => _magazineSize;
  public IReadOnlyValue<int> Reserve => _reserve;

  public bool CanFire => _ammo.Value > 0;

  public bool ConsumeShot()
  {
    if (_ammo.Value <= 0)
    {
      return false;
    }

    _ammo.Set(_ammo.Value - 1);
    return true;
  }

  public bool Reload()
  {
    var missing = _magazineSize.Value - _ammo.Value;
    if (missing <= 0 || _reserve.Value <= 0)
    {
      return false;
    }

    var moved = Math.Min(missing, _reserve.Value);
    _ammo.Set(_ammo.Value + moved);
    _reserve.Set(_reserve.Value - moved);
    return true;
  }

  public void Configure(int magazineSize, int ammo, int reserve)
  {
    _magazineSize.Set(Math.Max(magazineSize, 1));
    _ammo.Set(Math.Clamp(ammo, 0, _magazineSize.Value));
    _startingReserve = Math.Max(reserve, 0);
    _reserve.Set(_startingReserve);
  }

  public void Reset()
  {
    _ammo.Set(_magazineSize.Value);
    _reserve.Set(_startingReserve);
  }

  public void Restore(int ammo, int reserve)
  {
    _ammo.Set(Math.Clamp(ammo, 0, _magazineSize.Value));
    _reserve.Set(Math.Max(reserve, 0));
  }

  public void Dispose()
  {
    _ammo.Dispose();
    _magazineSize.Dispose();
    _reserve.Dispose();

    GC.SuppressFinalize(this);
  }
}
