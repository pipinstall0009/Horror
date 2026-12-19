namespace Horror;

using Godot;

#if RUN_TESTS
using System.Reflection;
using Chickensoft.GoDotTest;
#endif

/// <summary>
/// Entry point. Decides whether to run the test suite (debug builds only) or to
/// hand control to the application scene.
/// </summary>
public partial class Main : Node2D
{
#if RUN_TESTS
  private TestEnvironment? _environment;
#endif

  public override void _Ready()
  {
#if RUN_TESTS
    _environment = TestEnvironment.From(OS.GetCmdlineArgs());
    if (_environment.ShouldRunTests)
    {
      CallDeferred(MethodName.RunTests);
      return;
    }
#endif

    CallDeferred(MethodName.RunScene);
  }

  private static void RunScene()
    => Framework.Bootstrap.Instance.Scenes.ChangeScene("res://src/app/App.tscn");

#if RUN_TESTS
  private void RunTests()
    => _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, _environment!);
#endif
}
