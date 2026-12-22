namespace Horror.Logic.Narrative;

using Chickensoft.Introspection;
using Chickensoft.LogicBlocks;

[Meta]
[LogicBlock(typeof(State))]
public sealed partial class NarrativeOverlayFlow : LogicBlock<NarrativeOverlayFlow.State>
{
  public readonly record struct ShowDialogue;
  public readonly record struct ShowJournal;
  public readonly record struct Close;

  public override Transition GetInitialState() => To<State.Closed>();

  public abstract partial record State : StateLogic<State>,
    IGet<ShowDialogue>, IGet<ShowJournal>, IGet<Close>
  {
    public Transition On(in ShowDialogue input) => this is Dialogue ? ToSelf() : To<Dialogue>();
    public Transition On(in ShowJournal input) => this is Journal ? ToSelf() : To<Journal>();
    public Transition On(in Close input) => this is Closed ? ToSelf() : To<Closed>();

    public sealed partial record Closed : State;
    public sealed partial record Dialogue : State;
    public sealed partial record Journal : State;
  }
}
