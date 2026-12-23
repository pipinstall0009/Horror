namespace Horror.Logic.Session;

using Horror.Logic.Menu;

public sealed class RunRules
{
  public NewGameSetup Setup { get; } = new();
  public DifficultyProfile Profile { get; private set; } = DifficultyProfiles.Get(Difficulty.Normal);
  public int SavesUsed { get; private set; }
  public bool CanSave => Setup.EffectiveSaveLimit() < 0 || SavesUsed < Setup.EffectiveSaveLimit();

  public void RetainUsage(int minimum) => SavesUsed = Math.Max(SavesUsed, minimum);

  public void BeginStory(uint seed)
  {
    ArgumentOutOfRangeException.ThrowIfZero(seed);
    Begin(new NewGameSetup { Difficulty = Difficulty.Story, Seed = seed });
  }

  public void Begin(NewGameSetup setup, int savesUsed = 0)
  {
    Setup.CopyFrom(setup);
    Profile = DifficultyProfiles.Get(Setup.Difficulty);
    SavesUsed = Math.Max(0, savesUsed);
  }

  public bool TrySpendSave()
  {
    if (!CanSave || SavesUsed == int.MaxValue)
    {
      return false;
    }

    SavesUsed++;
    return true;
  }

  public void RefundSave() => SavesUsed = Math.Max(0, SavesUsed - 1);

  public int StreamSeed(int stream) => unchecked((int)(Setup.Seed ^ ((uint)stream * 2654435761u)));
}
