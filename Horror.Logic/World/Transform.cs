namespace Horror.Logic.World;

/// <summary>
/// Engine-agnostic transform used to describe spawn points without taking a
/// dependency on Godot inside the logic layer.
/// </summary>
public class Vec3
{
  public float X { get; set; }
  public float Y { get; set; }
  public float Z { get; set; }
}

public class Vec2
{
  public float X { get; set; }
  public float Y { get; set; }
}

public interface ITransform2D
{
  Vec2 Position { get; }
  float Rotation { get; }
}

public interface ITransform3D
{
  Vec3 Position { get; }
  Vec3 Rotation { get; }
}

public class Transform : ITransform3D, ITransform2D
{
  private readonly float _posX;
  private readonly float _posY;
  private readonly float _posZ;

  private readonly float _rotX;
  private readonly float _rotY;
  private readonly float _rotZ;

  public Vec3 Position => new() { X = _posX, Y = _posY, Z = _posZ };
  public Vec3 Rotation => new() { X = _rotX, Y = _rotY, Z = _rotZ };

  Vec2 ITransform2D.Position => new() { X = _posX, Y = _posY };
  float ITransform2D.Rotation => _rotZ;

  public Transform(Vec2 vector, float rotation = 0.0f)
  {
    _posX = vector.X;
    _posY = vector.Y;
    _rotZ = rotation;
  }

  public Transform(Vec3 vector, Vec3? eulerAngles = null)
  {
    _posX = vector.X;
    _posY = vector.Y;
    _posZ = vector.Z;

    _rotX = eulerAngles?.X ?? 0.0f;
    _rotY = eulerAngles?.Y ?? 0.0f;
    _rotZ = eulerAngles?.Z ?? 0.0f;
  }
}
