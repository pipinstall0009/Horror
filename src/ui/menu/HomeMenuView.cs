namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;

public partial class HomeMenuView : Control
{
  private readonly List<Button> _buttons = [];
  private Label _detail = null!, _summary = null!;
  public event Action<int>? FocusRequested;
  public event Action<int>? ActivateRequested;

  public override void _Ready()
  {
    MouseFilter = MouseFilterEnum.Ignore;
    Size = MenuStage.DesignSize;
    MenuPresentation.Place(this, MenuPresentation.Text("01     /     ОДИН ВЕЧЕР", MenuPresentation.Eyebrow), 86, 82);
    MenuPresentation.Place(this, MenuPresentation.Wordmark("HORROR", 116, 5), 80, 108);
    MenuPresentation.Rule(this, 86, 268, 294);
    _detail = MenuPresentation.Place(this, MenuPresentation.Text("", MenuPresentation.Muted), 86, 582, 385);
    _summary = MenuPresentation.Place(this, MenuPresentation.Text("", MenuPresentation.Muted), 86, 608, 385);
    _summary.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
    var list = MenuPresentation.Place(this, new VBoxContainer { MouseFilter = MouseFilterEnum.Pass }, 68, 289);
    list.AddThemeConstantOverride("separation", 4);
    string[] labels = ["Продолжить", "Новая история", "Загрузить", "Настройки", "Авторы", "Выход"];
    MenuIcon[] icons = [MenuIcon.Resume, MenuIcon.Play, MenuIcon.Folder, MenuIcon.Gear, MenuIcon.People, MenuIcon.Exit];
    for (var i = 0; i < labels.Length; i++)
    {
      var index = i;
      var button = MenuPresentation.NavButton(labels[i], icons[i]);
      button.MouseEntered += () => FocusRequested?.Invoke(index);
      button.Pressed += () => ActivateRequested?.Invoke(index);
      list.AddChild(button);
      _buttons.Add(button);
    }
  }

  public void SetFocus(int index)
  {
    for (var i = 0; i < _buttons.Count; i++)
    {
      MenuPresentation.Select(_buttons[i], i == index);
    }
    _detail.Text = index switch
    {
      0 => "Вернуться к последней записи.",
      1 => "Начать историю с первой главы.",
      2 => "Просмотреть и открыть сохранения.",
      3 => "Настроить звук, графику и доступность.",
      4 => "Команда и технологии проекта.",
      _ => "Завершить игру."
    };
  }

  public void SetSlots(IReadOnlyList<SaveSlotInfo> slots, bool canContinue)
  {
    _buttons[0].Disabled = !canContinue;
    _summary.Text = "";
    foreach (var slot in slots)
    {
      if (slot.IsValid)
      {
        _summary.Text = $"Последняя запись   /   {StorySlots.Place(slot.LevelId)}";
        break;
      }
    }
  }
}
