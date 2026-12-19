namespace Horror.Logic.Player;

using System;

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

  IReadOnlyValue<int> Health { get; }
  IReadOnlyValue<int> MaxHealth { get; }
  IReadOnlyValue<float> Stamina { get; }
  IReadOnlyValue<float> MaxStamina { get; }
  IReadOnlyValue<float> Battery { get; }
  IReadOnlyValue<float> MaxBattery { get; }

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
  private readonly ObservableValue<int> _health = new(100);
  private readonly ObservableValue<int> _maxHealth = new(100);
  private readonly ObservableValue<float> _stamina = new(100f);
  private readonly ObservableValue<float> _maxStamina = new(100f);
  private readonly ObservableValue<float> _battery = new(100f);
  private readonly ObservableValue<float> _maxBattery = new(100f);

  public event Action? Damaged;
  public event Action? Healed;
  public event Action? OutOfHealth;

  public IReadOnlyValue<int> Health => _health;
  public IReadOnlyValue<int> MaxHealth => _maxHealth;
  public IReadOnlyValue<float> Stamina => _stamina;
  public IReadOnlyValue<float> MaxStamina => _maxStamina;
  public IReadOnlyValue<float> Battery => _battery;
  public IReadOnlyValue<float> MaxBattery => _maxBattery;

  public void SetHealth(int health)
  {
    _health.Set(Math.Clamp(health, 0, _maxHealth.Value));
    if (_health.Value <= 0)
    {
      OutOfHealth?.Invoke();
    }
  }

  public void SetMaxHealth(int maxHealth)
  {
    _maxHealth.Set(Math.Max(maxHealth, 1));
    _health.Set(Math.Min(_health.Value, _maxHealth.Value));
  }

  public void Damage(int amount = 1)
  {
    if (amount <= 0)
    {
      return;
    }

    var next = Math.Max(_health.Value - amount, 0);
    _health.Set(next);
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

    _health.Set(Math.Min(_health.Value + amount, _maxHealth.Value));
    Healed?.Invoke();
  }

  private static float Positive(float amount) => float.IsFinite(amount) && amount > 0 ? amount : 0f;

  public void DrainStamina(float amount)
    => _stamina.Set(Math.Max(_stamina.Value - Positive(amount), 0f));

  public void RestoreStamina(float amount)
    => _stamina.Set(Math.Min(_stamina.Value + Positive(amount), _maxStamina.Value));

  public void DrainBattery(float amount)
  {
    var next = Math.Max(_battery.Value - Positive(amount), 0f);
    if (Math.Abs(next - _battery.Value) < 0.001f)
    {
      return;
    }

    _battery.Set(next);
  }

  public void ChargeBattery(float amount)
  {
    var next = Math.Min(_battery.Value + Positive(amount), _maxBattery.Value);
    if (Math.Abs(next - _battery.Value) < 0.001f)
    {
      return;
    }

    _battery.Set(next);
  }

  public void Reset()
  {
    _health.Set(_maxHealth.Value);
    _stamina.Set(_maxStamina.Value);
    _battery.Set(_maxBattery.Value);
  }

  public void Dispose()
  {
    _health.Dispose();
    _maxHealth.Dispose();
    _stamina.Dispose();
    _maxStamina.Dispose();
    _battery.Dispose();
    _maxBattery.Dispose();

    GC.SuppressFinalize(this);
  }
}
