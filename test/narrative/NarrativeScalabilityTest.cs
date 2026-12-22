namespace Horror.Narrative.Tests;

using System.Text;
using Horror.Logic.Events;
using Horror.Logic.Narrative;
using Horror.Logic.Save;
using NUnit.Framework;
using Shouldly;

public sealed class NarrativeScalabilityTest
{
  private const string LOCALIZED_GRAPH = """
    {"version":1,"entries":[{"id":"scene","start":"line","promptKey":"prompt"}],"pages":[],
     "nodes":[{"id":"line","textKey":"line","choices":[{"id":"done","textKey":"done"}]}]}
    """;

  private const string RUSSIAN = """
    {"locale":"ru","lines":{"line":{"text":"Обычная речь","softened":"Мягкая речь","speaker":"Друг","voiceTag":"hello"},
     "done":{"text":"Уйти"},"prompt":{"text":"Заговорить"}}}
    """;

  private const string STORYLETS = """
    {"version":1,"entries":[
      {"id":"hub","start":"base","prompt":"Talk","onceOnly":false,"storylets":[
        {"id":"one","node":"once","when":[],"salience":10,"onceOnly":true},
        {"id":"z","node":"extra","when":[],"cooldown":1},
        {"id":"a","node":"cool","when":[],"cooldown":1}]},
      {"id":"outside","start":"base","prompt":"Back","onceOnly":false}],
      "pages":[],"nodes":[
        {"id":"once","speaker":"Friend","text":"Once","choices":[{"id":"done","text":"OK"}]},
        {"id":"cool","speaker":"Friend","text":"Cooldown","choices":[{"id":"done","text":"OK"}]},
        {"id":"extra","speaker":"Friend","text":"Next","choices":[{"id":"done","text":"OK"}]},
        {"id":"base","speaker":"Friend","text":"Fallback","choices":[{"id":"done","text":"OK"}]}]}
    """;

  [Test]
  public void LocalizedTextHasMetadataFallbackAndExplicitSoftening()
  {
    const string english = """
      {"locale":"en","lines":{"line":{"text":"Normal","softened":"Gentle"}}}
      """;
    using var graph = Json(LOCALIZED_GRAPH);
    using var ru = Json(RUSSIAN);
    using var en = Json(english);
    var catalog = NarrativeCatalog.Load([("graph", graph), ("ru.lines.json", ru), ("en.lines.json", en)], "en-US");
    using var events = new EventBus();
    var session = new NarrativeSession(catalog, events);
    session.Enter("scene").ShouldBeTrue();
    session.View!.Text.ShouldBe("Normal");
    session.GetView(softened: true)!.Text.ShouldBe("Gentle");
    session.View.Line!.VoiceTag.ShouldBe("hello");
    session.View.TextKey.ShouldBe("line");
    session.View.Options.Single().Text.ShouldBe("Уйти");
  }

  [Test]
  public void MissingLineKeyFailsWhileLoading()
  {
    using var graph = Json(LOCALIZED_GRAPH);
    Should.Throw<InvalidDataException>(() => NarrativeCatalog.Load(graph, "graph"))
      .Message.ShouldContain("unknown line");
  }

  [Test]
  public void StoryletPriorityCooldownAndOneShotSurviveSaves()
  {
    using var graph = Json(STORYLETS);
    var catalog = NarrativeCatalog.Load(graph, "graph");
    using var events = new EventBus();
    var session = new NarrativeSession(catalog, events);
    enterThenFinish(session, "hub", "Once");
    session.Enter("hub").ShouldBeTrue();
    session.View!.Text.ShouldBe("Cooldown");
    session.Suspend().ShouldBeTrue();
    var save = new SaveDocument();
    session.Capture(save);
    session.Restore(save);
    enterThenFinish(session, "hub", "Cooldown");
    enterThenFinish(session, "hub", "Next");
    enterThenFinish(session, "hub", "Cooldown");
    enterThenFinish(session, "outside", "Fallback");
    enterThenFinish(session, "hub", "Cooldown");

    static void enterThenFinish(NarrativeSession session, string entry, string expected)
    {
      session.Enter(entry).ShouldBeTrue();
      session.View!.Text.ShouldBe(expected);
      session.Choose(session.View.Revision, "done").ShouldBeTrue();
    }
  }

  [Test]
  public void ReloadReusesCurrentCursorAndRejectsRemovingSceneEntries()
  {
    using var graph = Json(LOCALIZED_GRAPH);
    using var ru = Json(RUSSIAN);
    var catalog = NarrativeCatalog.Load([("graph", graph), ("ru.lines.json", ru)]);
    using var events = new EventBus();
    var session = new NarrativeSession(catalog, events);
    session.Enter("scene").ShouldBeTrue();
    var revision = session.Revision;
    using var newGraph = Json(LOCALIZED_GRAPH);
    using var newText = Json(RUSSIAN.Replace("Обычная речь", "Правка", StringComparison.Ordinal));
    var replacement = NarrativeCatalog.Load([("graph", newGraph), ("ru.lines.json", newText)]);
    session.ReplaceContent(replacement);
    session.View!.Text.ShouldBe("Правка");
    session.Choose(revision, "done").ShouldBeFalse();

    using var invalidGraph = Json(STORYLETS);
    var incompatible = NarrativeCatalog.Load(invalidGraph, "other");
    Should.Throw<InvalidDataException>(() => session.ReplaceContent(incompatible));
    session.View!.Text.ShouldBe("Правка");
    session.Choose(session.View.Revision, "done").ShouldBeTrue();
  }

  [TestCase("fact", "unknown actor or fact")]
  [TestCase("meter", "unknown meter")]
  [TestCase("cycle", "repeatable state mutation")]
  [TestCase("orphan", "unreachable nodes")]
  public void RegistryAndAuditRejectBadGraphs(string fault, string message)
  {
    const string baseline = """
      {"version":1,"entries":[{"id":"test","start":"start","prompt":"Go"}],"pages":[],
      "nodes":[{"id":"start","speaker":"A","text":"A","choices":[{"id":"end","text":"End"}]}]}
      """;
    var source = fault switch
    {
      "fact" => baseline.Replace("\"prompt\":\"Go\"", """
        "prompt":"Go","when":[{"kind":"knows","actor":"hero","id":"typo"}]
        """, StringComparison.Ordinal),
      "meter" => baseline.Replace("\"text\":\"End\"", """
        "text":"End","effects":[{"kind":"adjust","id":"typo","value":1}]
        """, StringComparison.Ordinal),
      "cycle" => baseline.Replace("\"id\":\"end\"", """
        "id":"loop","text":"Loop","next":"start","effects":[{"kind":"adjust","id":"tension","value":1}]},{"id":"end"
        """, StringComparison.Ordinal),
      _ => baseline.Replace("\"nodes\":[", """
        "nodes":[{"id":"orphan","speaker":"A","text":"Gone","choices":[{"id":"end","text":"End"}]},
        """, StringComparison.Ordinal)
    };

    using var graph = Json(source);
    using var schema = Json("""{"version":1,"actors":["hero"],"facts":["seen"],"meters":["tension"]}""");
    Should.Throw<InvalidDataException>(() => NarrativeCatalog.Load([("graph", graph), ("facts.schema.json", schema)]))
      .Message.ShouldContain(message);
  }

  private static MemoryStream Json(string content) => new(Encoding.UTF8.GetBytes(content));
}
