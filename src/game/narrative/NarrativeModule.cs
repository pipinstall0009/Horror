namespace Horror.Gameplay.Narrative;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
#if RUN_TESTS
using System.Text.Json;
using Godot;
#endif
using Horror.Framework.Modules;
using Horror.Logic.Narrative;

public sealed class NarrativeModule : GameModule
{
  private const string CONTENT_PREFIX = "Horror.Narrative.Content.";
  public NarrativeCatalog Catalog { get; private set; } = null!;

  public override string Name => "Сюжет";
  public override int Order => 28;

  public override void RegisterServices(ModuleContext context)
  {
    var assembly = typeof(NarrativeModule).Assembly;
    var names = assembly.GetManifestResourceNames()
      .Where(name => name.StartsWith(CONTENT_PREFIX, StringComparison.Ordinal))
      .Order(StringComparer.Ordinal);
    Catalog = Load(names, name => assembly.GetManifestResourceStream(name)
      ?? throw new InvalidDataException($"Missing narrative content: {name}"));
    context.Services.RegisterApp(this);
    context.Services.Require<NarrativeModule>();
  }

  private static NarrativeCatalog Load(IEnumerable<string> names, Func<string, Stream> open)
  {
    var sources = new List<(string Name, Stream Data)>();
    try
    {
      foreach (var name in names)
      {
        sources.Add((name, open(name)));
      }
      var locale = CultureInfo.CurrentUICulture.Name;
      return NarrativeCatalog.Load(sources, locale.Length == 0 ? "ru" : locale);
    }
    finally
    {
      foreach (var (_, data) in sources)
      {
        data.Dispose();
      }
    }
  }

#if RUN_TESTS
  private ModuleContext? _watchContext;
  private double _elapsed;
  private SourceFile[] _observed = [];
  private SourceFile[] _attempted = [];
  private sealed record SourceFile(string Path, long Length, DateTime WriteTime);

  public override void RegisterCommands(Horror.Framework.GameConsole console, ModuleContext context)
  {
    var debugger = new NarrativeDebugPanel { Name = "NarrativeDebugger" };
    console.AddChild(debugger);
    debugger.Bind(() => context.Services.TryGet<NarrativeSession>(out var session) ? session : null, context.Bootstrap.Events);
    console.RegisterCommand("narrative_status", _ => debugger.Open(), "открыть панель состояния сюжета");

    console.RegisterCommand("narrative_seed", args => WithSession(context, session =>
    {
      if (args.Length != 1 || !uint.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var seed) || seed == 0)
      {
        context.Logger.Log("narrative_seed <1–4294967295>");
        return;
      }
      session.SetRiskSeed(seed);
      context.Logger.Log($"Текущее состояние RNG {seed}.");
    }), "задать последовательность RNG для воспроизведения");

    console.RegisterCommand("narrative_reload", _ => TryWork(context, () => Reload(context, ReadFiles())),
      "перечитать сюжетные JSON и проверить текущую сессию");

    console.RegisterCommand("narrative_watch", args => TryWork(context, () =>
    {
      if (args.Length != 1 || args[0] is not ("on" or "off"))
      {
        context.Logger.Log("narrative_watch <on|off>");
        return;
      }
      _watchContext = null;
      if (args[0] == "on")
      {
        _observed = _attempted = ReadFiles();
        _watchContext = context;
      }
      context.Logger.Log($"Наблюдение за сюжетными JSON {args[0]}.");
    }), "включить автоматическое обновление сюжетного контента");

    console.RegisterCommand("narrative_preset", args => WithSession(context, session => TryWork(context, () =>
    {
      if (args.Length != 1 || args[0].Length == 0
        || args[0].Any(character => !char.IsAsciiLetterOrDigit(character) && character != '_'))
      {
        context.Logger.Log("narrative_preset <имя файла без .json>");
        return;
      }
      using var file = File.OpenRead(ProjectSettings.GlobalizePath($"res://test/narrative/presets/{args[0]}.json"));
      using var snapshot = JsonDocument.Parse(file);
      var save = new Horror.Logic.Save.SaveDocument();
      save.Chunks[session.ChunkId] = snapshot.RootElement;
      session.Restore(save);
      context.Logger.Log($"Сюжетное состояние заменено пресетом {args[0]}.");
    })), "заменить состояние сюжета тестовым пресетом");

    console.RegisterCommand("narrative_audit", _ => TryWork(context, () =>
    {
      var destination = ProjectSettings.GlobalizePath("user://narrative-dependencies.md");
      File.WriteAllText(destination, Catalog.Audit.ToMarkdown());
      context.Logger.Log($"Отчёт записан в {destination}");
    }), "записать Markdown со связями фактов и эпилогов");
  }

  public override void Process(double delta)
  {
    if (_watchContext is not { } context)
    {
      return;
    }
    _elapsed += delta;
    if (_elapsed < 0.75)
    {
      return;
    }
    _elapsed = 0;
    TryWork(context, () =>
    {
      var files = ReadFiles();
      if (files.SequenceEqual(_observed) && !files.SequenceEqual(_attempted))
      {
        _attempted = files;
        Reload(context, files);
      }
      _observed = files;
    });
  }

  private static SourceFile[] ReadFiles()
  {
    var root = ProjectSettings.GlobalizePath("res://src/game/narrative");
    return Directory.EnumerateFiles(Path.Combine(root, "content"), "*.json")
      .Concat(Directory.EnumerateFiles(Path.Combine(root, "locale"), "*.lines.json", SearchOption.AllDirectories))
      .Order(StringComparer.Ordinal)
      .Select(path => new FileInfo(path)).Select(info => new SourceFile(info.FullName, info.Length, info.LastWriteTimeUtc)).ToArray();
  }

  private void Reload(ModuleContext context, SourceFile[] files)
  {
    var replacement = Load(files.Select(file => file.Path), File.OpenRead);
    if (context.Services.TryGet<NarrativeSession>(out var session) && session is not null)
    {
      session.ReplaceContent(replacement);
    }
    Catalog = replacement;
    context.Logger.Log("Сюжетный контент проверен и обновлён.");
  }

  private static void TryWork(ModuleContext context, Action action)
  {
    try
    {
      action();
    }
    catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
    {
      context.Logger.Warn($"Сюжет: {exception.Message}");
    }
  }

  private static void WithSession(ModuleContext context, Action<NarrativeSession> action)
  {
    if (context.Services.TryGet<NarrativeSession>(out var session) && session is not null)
    {
      action(session);
    }
    else
    {
      context.Logger.Log("Сюжетная сессия ещё не создана.");
    }
  }
#endif
}
