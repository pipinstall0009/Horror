namespace Horror.Logic.Player;

using Chickensoft.LogicBlocks;

public partial class PlayerLogic
{
  public partial record State : StateLogic<State>,
    IGet<Input.TakeDamage>,
    IGet<Input.Heal>,
    IGet<Input.Die>
  {
    public State()
    {
      OnAttach(() =>
      {
        var player = Get<IPlayerRepo>();
        player.OutOfHealth += OnOutOfHealth;
        player.Damaged += OnRepoDamaged;
        player.Healed += OnRepoHealed;
      });

      OnDetach(() =>
      {
        var player = Get<IPlayerRepo>();
        player.OutOfHealth -= OnOutOfHealth;
        player.Damaged -= OnRepoDamaged;
        player.Healed -= OnRepoHealed;
      });
    }

    private void OnOutOfHealth() => Input(new Input.Die());
    private void OnRepoDamaged() => Output(new Output.Damaged(Get<IPlayerRepo>().Health.Value));
    private void OnRepoHealed() => Output(new Output.Healed(Get<IPlayerRepo>().Health.Value));

    public Transition On(in Input.TakeDamage input)
    {
      Get<IPlayerRepo>().Damage(input.Amount);
      return ToSelf();
    }

    public Transition On(in Input.Heal input)
    {
      Get<IPlayerRepo>().Heal(input.Amount);
      return ToSelf();
    }

    public Transition On(in Input.Die input) => To<Dead>();
  }
}
