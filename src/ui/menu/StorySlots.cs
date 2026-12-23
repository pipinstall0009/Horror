namespace Horror.UI.Menu;

using System;
using Godot;
using Horror.Gameplay.Levels;
using Horror.Logic.Menu;

internal static class StorySlots
{
  public static string Place(string id)
    => string.IsNullOrWhiteSpace(id) ? "Неизвестное место"
      : GD.Load<LevelCatalog>("uid://bvv5j381qqvcv").DisplayName(id);

  public static string Caption(SaveSlotInfo slot)
  {
    if (!slot.IsValid)
    {
      return "Запись повреждена";
    }

    var time = DateTimeOffset.FromUnixTimeSeconds(slot.SavedAtUnix).ToLocalTime();
    var type = slot.SlotId switch
    {
      "autosave" => "Авто",
      "quicksave" => "Быстрое",
      _ when slot.SlotId.StartsWith("story_", StringComparison.Ordinal) => "Вручную",
      _ => slot.SlotId
    };
    return $"{Place(slot.LevelId)}    ·    {time:dd.MM.yy  HH:mm:ss}    ·    {type}";
  }
}
