namespace Horror.UI.Menu;

using System;
using System.Collections.Generic;
using Godot;
using Horror.Logic.Menu;

public partial class SaveSlotList : ScrollContainer
{
  private readonly VBoxContainer _rows = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };

  public event Action<string>? LoadRequested;
  public event Action<string>? DeleteRequested;

  public override void _Ready()
  {
    SizeFlagsVertical = SizeFlags.ExpandFill;
    HorizontalScrollMode = ScrollMode.Disabled;
    AddChild(_rows);
  }

  public void Display(IReadOnlyList<SaveSlotInfo> slots)
  {
    var children = _rows.GetChildren();
    using var childrenStorage = (Godot.Collections.Array)children;
    foreach (var child in children)
    {
      _rows.RemoveChild(child);
      child.QueueFree();
    }

    if (slots.Count == 0)
    {
      _rows.AddChild(new Label { Text = "Сохранений пока нет." });
      return;
    }

    foreach (var slot in slots)
    {
      var row = new HBoxContainer();
      var info = new Button
      {
        Text = StorySlots.Caption(slot),
        Alignment = HorizontalAlignment.Left,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        Disabled = !slot.IsValid
      };
      var id = slot.SlotId;
      info.Pressed += () => LoadRequested?.Invoke(id);
      var delete = new Button { Text = "✕", TooltipText = "Удалить запись" };
      delete.AddThemeColorOverride("font_color", MenuTheme.Danger);
      delete.Pressed += () => DeleteRequested?.Invoke(id);
      row.AddChild(info);
      row.AddChild(delete);
      _rows.AddChild(row);
    }
  }
}
