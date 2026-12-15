namespace Horror.Logic.Game;

public enum ELoadType
{
  Manual,
  Auto,
  Quick,
}

public partial class GameLogic
{
  public class Data
  {
    public string SaveName { get; set; } = "save_1";

    public ELoadType LoadType { get; set; } = ELoadType.Manual;
  }
}
