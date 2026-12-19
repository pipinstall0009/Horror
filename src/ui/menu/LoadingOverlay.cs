using Godot;
using Horror.Logic.Menu;

namespace Horror.UI.Menu;

// Threaded scene load with smoothed progress, minimum display, rotating tips, and a real error path.
// Added to the tree root so it survives the scene swap, then frees itself.
public partial class LoadingOverlay : CanvasLayer
{
  private static readonly string[] Tips =
  {
    "Враги проверяют последнее место, где вас видели.",
    "Хедшоты оглушают дольше, чем попадания в корпус.",
    "Парирование срабатывает, если поднять блок вовремя.",
    "У каждого оружия есть свой профиль ближнего боя.",
    "Сохранения атомарны: сбой питания не сломает слот.",
    "Восприятие врагов дискретно — укрытие работает на разрыве дистанции."
  };

  private readonly LoadingTimeline _tl = new(1.2);
  private readonly Godot.Collections.Array _progress = new();
  private string _path = "";
  private string? _pending;
  private ProgressBar _bar = null!;
  private Label _percent = null!, _tip = null!, _error = null!;
  private Button _back = null!;
  private int _tipIdx = -1, _lastPercent = -1;
  private bool _done, _failed;

  public override void _Ready()
  {
    Layer = 100;
    var bg = new ColorRect { Color = MenuTheme.Bg, MouseFilter = Control.MouseFilterEnum.Stop };
    bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
    AddChild(bg);

    var center = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
    center.SetAnchorsPreset(Control.LayoutPreset.Center);
    center.OffsetLeft = -260; center.OffsetRight = 260; center.OffsetTop = -90; center.OffsetBottom = 90;
    center.AddThemeConstantOverride("separation", 14);
    AddChild(center);

    var title = new Label { Text = "ЗАГРУЗКА", HorizontalAlignment = HorizontalAlignment.Center };
    title.AddThemeFontSizeOverride("font_size", 34);
    title.AddThemeColorOverride("font_color", MenuTheme.Amber);
    center.AddChild(title);

    _bar = new ProgressBar { MinValue = 0, MaxValue = 1, Value = 0, CustomMinimumSize = new Vector2(520, 10), ShowPercentage = false };
    center.AddChild(_bar);

    _percent = new Label { Text = "0%", HorizontalAlignment = HorizontalAlignment.Center };
    _percent.AddThemeColorOverride("font_color", MenuTheme.TextDim);
    center.AddChild(_percent);

    _tip = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(520, 44) };
    _tip.AddThemeColorOverride("font_color", MenuTheme.Text);
    center.AddChild(_tip);

    _error = new Label { Visible = false, HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
    _error.AddThemeColorOverride("font_color", MenuTheme.Red);
    center.AddChild(_error);

    _back = new Button { Text = "Вернуться в меню", Visible = false };
    _back.Pressed += ReturnToMenu;
    center.AddChild(_back);

    if (_pending != null) Begin(_pending);
  }

  public void Begin(string path)
  {
    if (_bar == null) { _pending = path; return; }
    _path = path;
    if (!ResourceLoader.Exists(path)) { Fail($"Сцена не найдена: {path}"); return; }
    ResourceLoader.LoadThreadedRequest(path, "PackedScene", true);
  }

  public override void _Process(double delta)
  {
    if (_done || _failed || _path == "") return;
    var status = ResourceLoader.LoadThreadedGetStatus(_path, _progress);
    if (status == ResourceLoader.ThreadLoadStatus.Failed) { Fail("Не удалось загрузить сцену."); return; }
    float p = _progress.Count > 0 ? (float)_progress[0] : 0f;
    if (status == ResourceLoader.ThreadLoadStatus.Loaded) p = 1f;
    _tl.SetTarget(p);
    _tl.Advance(delta);
    _bar.Value = _tl.Shown;

    int pct = Mathf.RoundToInt(_tl.Shown * 100f);
    if (pct != _lastPercent) { _lastPercent = pct; _percent.Text = pct + "%"; }

    int ti = _tl.TipIndex(3.0) % Tips.Length;
    if (ti != _tipIdx) { _tipIdx = ti; _tip.Text = Tips[ti]; }

    if (status == ResourceLoader.ThreadLoadStatus.Loaded && _tl.CanComplete)
    {
      _done = true;
      var packed = ResourceLoader.LoadThreadedGet(_path) as PackedScene;
      if (packed == null) { Fail("Повреждённая сцена."); return; }
      GetTree().ChangeSceneToPacked(packed);
      QueueFree();
    }
  }

  private void Fail(string msg)
  {
    _failed = true;
    _error.Text = msg;
    _error.Visible = true;
    _back.Visible = true;
    _bar.Visible = false;
    _percent.Visible = false;
    _tip.Visible = false;
  }

  private void ReturnToMenu()
  {
    GetTree().ChangeSceneToFile(ProjectSettings.GetSetting("application/run/main_scene").AsString());
    QueueFree();
  }
}