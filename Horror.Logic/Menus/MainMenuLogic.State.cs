namespace Horror.Logic.Menus;

using Chickensoft.LogicBlocks;
using Horror.Logic.Game;
using Horror.Logic.Options;

public partial class MainMenuLogic
{
  public partial record State : StateLogic<State>,
    IGet<Input.OnStartGamePressed>,
    IGet<Input.OnLoadGamePressed>,
    IGet<Input.OnOptionsPressed>,
    IGet<Input.OnQuitPressed>
  {
    public Transition On(in Input.OnStartGamePressed input)
    {
      Get<IGameRepo>().RequestStart();
      return ToSelf();
    }

    public Transition On(in Input.OnLoadGamePressed input)
    {
      Get<IGameRepo>().Load(input.SaveName);
      return ToSelf();
    }

    public Transition On(in Input.OnOptionsPressed input)
    {
      Get<IOptionsRepo>().SetOptionsVisible(true);
      return ToSelf();
    }

    public Transition On(in Input.OnQuitPressed input)
    {
      Get<IAppRepo>().RequestQuit();
      return ToSelf();
    }
  }
}
