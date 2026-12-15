namespace Horror.Ui;

using Chickensoft.LogicBlocks;
using Godot;
using Horror.Framework;
using Horror.Logic;
using Horror.Logic.Game;
using Horror.Logic.Menus;
using Horror.Logic.Options;

/// <summary>Main menu: new game, continue, load, options and quit.</summary>
public partial class MainMenu : Control
{
  private readonly MainMenuLogic _logic = new();

  private MainMenuLogic.IBinding _binding = null!;
  private VBoxContainer _slots = null!;

  public override void _Ready()
  {
    SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    BuildUi();

    _binding = _logic.Bind();
    _binding.Handle((in MainMenuLogic.Output.UpdateVisibility output) =>
    {
      Visible = output.Visible;
      if (output.Visible)
      {
        RefreshSlots();
      }
    });

    _logic.Set<IGameRepo>(Bootstrap.Instance.Services.Get<IGameRepo>());
    _logic.Set<IAppRepo>(Bootstrap.Instance.Services.Get<IAppRepo>());
    _logic.Set<IOptionsRepo>(Bootstrap.Instance.Options);
    _logic.Start();
  }

  public override void _ExitTree()
  {
    _logic.Stop();
    _binding.Dispose();
  }

  private void BuildUi()
  {
    AddChild(Ui.Background(new Color(0.02f, 0.02f, 0.03f, 1f)));

    var panel = Ui.Panel();
    var box = Ui.VBox(14);
    panel.AddChild(box);

    box.AddChild(Ui.Label("У Ж А С", 64, Ui.AccentColor));
    box.AddChild(Ui.Label("хоррор от первого лица о выживании", 16));
    box.AddChild(new Control { CustomMinimumSize = new Vector2(0, 16) });

    box.AddChild(Ui.Button("Новая игра", () => _logic.Input(new MainMenuLogic.Input.OnStartGamePressed())));
    box.AddChild(Ui.Button("Продолжить", ContinueLastSave));
    box.AddChild(Ui.Button("Загрузить игру", ToggleSlots));
    box.AddChild(Ui.Button("Настройки", () => _logic.Input(new MainMenuLogic.Input.OnOptionsPressed())));
    box.AddChild(Ui.Button("Выход", () => _logic.Input(new MainMenuLogic.Input.OnQuitPressed())));

    _slots = Ui.VBox(6);
    _slots.Visible = false;
    box.AddChild(_slots);

    AddChild(Ui.Center(panel));
  }

  private void ContinueLastSave()
  {
    var saves = Bootstrap.Instance.Saves.List();
    if (saves.Count == 0)
    {
      Bootstrap.Instance.Logger.Log("Сохранений пока нет — начинаем новую игру.");
      _logic.Input(new MainMenuLogic.Input.OnStartGamePressed());
      return;
    }

    _logic.Input(new MainMenuLogic.Input.OnLoadGamePressed(saves[0].Name));
  }

  private void ToggleSlots()
  {
    _slots.Visible = !_slots.Visible;
    if (_slots.Visible)
    {
      RefreshSlots();
    }
  }

  private void RefreshSlots()
  {
    foreach (var child in _slots.GetChildren())
    {
      _slots.RemoveChild(child);
      child.QueueFree();
    }

    var saves = Bootstrap.Instance.Saves.List();
    if (saves.Count == 0)
    {
      _slots.AddChild(Ui.Label("Сохранений пока нет.", 14));
      return;
    }

    foreach (var save in saves)
    {
      var slot = save.Name;
      var text = $"{save.Name}  ·  {save.LevelName}  ·  {save.SavedAt}";
      var button = Ui.Button(text, () =>
        _logic.Input(new MainMenuLogic.Input.OnLoadGamePressed(slot)), 16);

      if (save.HasThumbnail)
      {
        var thumbnail = Bootstrap.Instance.Saves.ReadThumbnail(slot);
        if (thumbnail is not null)
        {
          button.Icon = thumbnail;
          button.IconAlignment = HorizontalAlignment.Left;
          button.ExpandIcon = true;
        }
      }

      _slots.AddChild(button);
    }
  }
}
