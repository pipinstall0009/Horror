namespace Horror.UI.Menu;

using System.Collections.Generic;
using Godot;

internal enum MenuIcon { Resume, Play, Folder, Gear, People, Exit, Audio, Mute, Expand, Collapse, Eye, Signal, Check }

internal static class MenuArtwork
{
  private const string Root = "res://assets/ui/";
  private static readonly Dictionary<MenuIcon, Texture2D> Icons = new();

  public static Font Body { get; } = LoadFont("Inter_400Regular");
  public static Font Heading { get; } = LoadFont("Oswald_400Regular");
  public static Font Title { get; } = LoadFont("Oswald_700Bold");

  private static Font LoadFont(string filename)
    => ResourceLoader.Load<Font>($"{Root}fonts/{filename}.ttf") ?? ThemeDB.FallbackFont;

  public static Texture2D Icon(MenuIcon icon)
  {
    if (!Icons.TryGetValue(icon, out var texture))
    {
      texture = ResourceLoader.Load<Texture2D>($"{Root}icons/{icon.ToString().ToLowerInvariant()}.svg");
      Icons.Add(icon, texture);
    }

    return texture;
  }
}
