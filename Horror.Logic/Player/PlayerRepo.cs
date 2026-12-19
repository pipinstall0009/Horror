namespace Horror.Logic.Player;

using System;
using Chickensoft.Collections;

/// <summary>
/// Player-wide state: health, stamina and flashlight battery. The repo is the
/// only place that owns these values, so both the logic block and the HUD can
/// observe them without duplicating state.
/// </summary>
public interface IPlayerRepo : IDisposable
{
  event Action? Damaged;
  event Action? Healed;
  event Action? OutOfHealth;

  IAutoProp<int> Health { get; }
  IAutoProp<int> MaxHealth { get; }
  IAutoProp<float> Stamina { get; }
  IAutoProp<float> MaxStamina { get; }
  IAutoProp<float> Battery { get; }
  IAutoProp<float> MaxBattery { get; }

  void SetHealth(int health);
  void SetMaxHealth(int maxHealth);
  void Damage(int amount = 1);
  void Heal(int amount = 1);
  void DrainStamina(float amount);
  void RestoreStamina(float amount);
  void DrainBattery(float amount);
  void ChargeBattery(float amount);
  void Reset();
}

public class PlayerRepo : IPlayerRepo
{
  private readonly AutoProp<int> _health = new(100);
  private readonly AutoProp<int> _maxHealth = new(100);
  private readonly AutoProp<float> _stamina = new(100f);
  private readonly AutoProp<float> _maxStamina = new(100f);
  private readonly AutoProp<float> _battery = new(100f);
  private readonly AutoProp<float> _maxBattery = new(100f);

  public event Action? Damaged;
  public event Action? Healed;
  public event Action? OutOfHealth;

  public IAutoProp<int> Health => _health;
  public IAutoProp<int> MaxHealth => _maxHealth;
  public IAutoProp<float> Stamina => _stamina;
  public IAutoProp<float> MaxStamina => _maxStamina;
  public IAutoProp<float> Battery => _battery;
  public IAutoProp<float> MaxBattery => _maxBattery;

  public void SetHealth(int health)
  {
    _health.OnNext(Math.Clamp(health, 0, _maxHealth.Value));
    if (_health.Value <= 0)
    {
      OutOfHealth?.Invoke();
    }
  }

  public void SetMaxHealth(int maxHealth)
  {
    _maxHealth.OnNext(Math.Max(maxHealth, 1));
    _health.OnNext(Math.Min(_health.Value, _maxHealth.Value));
  }

  public void Damage(int amount = 1)
  {
    if (amount <= 0)
    {
      return;
    }

    var next = Math.Max(_health.Value - amount, 0);
    _health.OnNext(next);
    Damaged?.Invoke();

    if (next == 0)
    {
      OutOfHealth?.Invoke();
    }
  }

  public void Heal(int amount = 1)
  {
    if (amount <= 0)
    {
      return;
    }

    _health.OnNext(Math.Min(_health.Value + amount, _maxHealth.Value));
    Healed?.Invoke();
  }

  private static float Positive(float amount) => float.IsFinite(amount) && amount > 0 ? amount : 0f;

  public void DrainStamina(float amount)
    => _stamina.OnNext(Math.Max(_stamina.Value - Positive(amount), 0f));

  public void RestoreStamina(float amount)
    => _stamina.OnNext(Math.Min(_stamina.Value + Positive(amount), _maxStamina.Value));

  public void DrainBattery(float amount)
  {
    var next = Math.Max(_battery.Value - Positive(amount), 0f);
    if (Math.Abs(next - _battery.Value) < 0.001f)
    {
      return;
    }

    _battery.OnNext(next);
  }

  public void ChargeBattery(float amount)
  {
    var next = Math.Min(_battery.Value + Positive(amount), _maxBattery.Value);
    if (Math.Abs(next - _battery.Value) < 0.001f)
    {
      return;
    }

    _battery.OnNext(next);
  }

  public void Reset()
  {
    _health.OnNext(_maxHealth.Value);
    _stamina.OnNext(_maxStamina.Value);
    _battery.OnNext(_maxBattery.Value);
  }

  public void Dispose()
  {
    _health.OnCompleted();
    _health.Dispose();
    _maxHealth.OnCompleted();
    _maxHealth.Dispose();
    _stamina.OnCompleted();
    _stamina.Dispose();
    _maxStamina.OnCompleted();
    _maxStamina.Dispose();
    _battery.OnCompleted();
    _battery.Dispose();
    _maxBattery.OnCompleted();
    _maxBattery.Dispose();

    GC.SuppressFinalize(this);
  }
}
