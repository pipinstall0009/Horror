namespace Horror.UI.Menu;

using System;
using Godot;
using Horror.UI;

public partial class AfterwordDialog : ConfirmationDialog
{
  private static readonly string[] Relations = ["friend", "friend_female", "relative", "close", "anonymous"];
  private OptionButton _relation = null!;
  private LineEdit _person = null!;

  public event Action<bool>? Saved;

  public override void _Ready()
  {
    Title = "Личное послесловие";
    OkButtonText = "Сохранить";
    CancelButtonText = "Закрыть";
    var body = new VBoxContainer { CustomMinimumSize = new Vector2(420, 0) };
    body.AddChild(new Label { Text = "На кого из близких вам похож друг героя?" });
    _relation = new OptionButton();
    foreach (var label in new[] { "Друг", "Подруга", "Родственник", "Другой близкий человек", "Оставить без имени" })
    {
      _relation.AddItem(label);
    }
    body.AddChild(_relation);
    _person = new LineEdit { PlaceholderText = "Имя, если хотите", MaxLength = 64 };
    body.AddChild(_person);
    AddChild(body);
    Confirmed += SaveChoice;
  }

  public void Open()
  {
    if (!StoryAfterwordStore.Read(out _, out var relation, out var name))
    {
      return;
    }
    _relation.Select(Math.Max(0, Array.IndexOf(Relations, relation)));
    _person.Text = name;
    PopupCentered();
  }

  private void SaveChoice()
  {
    var result = StoryAfterwordStore.SaveChoice(Relations[_relation.Selected], _person.Text.Trim());
    Saved?.Invoke(result == Error.Ok);
  }

  public override void _ExitTree() => Confirmed -= SaveChoice;
}
