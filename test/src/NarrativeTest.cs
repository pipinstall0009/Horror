namespace Horror.Tests;

using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Framework;
using Horror.Gameplay.Narrative;
using Horror.Logic.Events;
using Horror.Logic.Narrative;
using Horror.Logic.Save;
using Shouldly;

public sealed class NarrativeTest(Node scene) : TestClass(scene)
{
  private static NarrativeSession NewSession(EventBus events)
    => new(Bootstrap.Instance.Services.Get<NarrativeModule>().Catalog, events);

  private static void Pick(NarrativeSession session, string id)
    => session.Choose(session.View!.Revision, id).ShouldBeTrue();

  [Test]
  public void SurrenderAfterFumbleRecordsAttemptAndRestoresFallback()
  {
    using var events = new EventBus();
    var session = NewSession(events);
    session.Enter("home.kitchen").ShouldBeTrue();
    var oldRevision = session.View!.Revision;
    Pick(session, "boundary");
    session.Decisions.Single().Fumbled.ShouldBeTrue();
    session.Decisions.Single().Performed.ShouldBe("Мам, я…");
    session.Pages.Single().Id.ShouldBe("kitchen.boundary");
    session.Choose(oldRevision, "yield").ShouldBeFalse();

    var document = new SaveDocument();
    session.Capture(document);
    var restored = NewSession(events);
    restored.Restore(document);
    restored.View!.Options.Select(option => option.Id).ShouldContain("yield");
    restored.Decisions.Count.ShouldBe(1);
    Pick(restored, "yield");
    restored.Meter("self_blame").ShouldBe(8);
    restored.View.ShouldBeNull();
    restored.Enter("home.kitchen").ShouldBeFalse();
  }

  [Test]
  public void ObservationChangesTheFriendDialogueAndPersistsDelayedEffect()
  {
    using var events = new EventBus();
    var session = NewSession(events);
    session.Enter("home.friend").ShouldBeFalse();
    session.Enter("home.yard").ShouldBeTrue();
    Pick(session, "listen");
    Pick(session, "done");
    session.Enter("home.friend").ShouldBeTrue();
    Pick(session, "tell");
    Pick(session, "done");
    session.Knows("friend", "yard.heard_voice").ShouldBeTrue();
    session.Pages.Count().ShouldBe(1);

    var document = new SaveDocument();
    session.Capture(document);
    var restored = NewSession(events);
    restored.Restore(document);
    restored.Enter("home.followup").ShouldBeTrue();
    restored.Enter("home.followup").ShouldBeTrue();
    restored.Pages.Count(page => page.Id == "friend.response").ShouldBe(1);
    restored.Capture(document);
    restored.Restore(document);
    restored.Enter("home.followup").ShouldBeTrue();
    restored.Pages.Count(page => page.Id == "friend.response").ShouldBe(1);
    Pick(restored, "reply");
    restored.Enter("home.followup").ShouldBeFalse();
  }

  [Test]
  public void SkippingObservationStillAllowsConversationAndOldSaveResetsState()
  {
    using var events = new EventBus();
    var session = NewSession(events);
    session.Enter("home.yard").ShouldBeTrue();
    Pick(session, "keep_walking");
    session.Enter("home.friend").ShouldBeTrue();
    session.View!.Options.Select(option => option.Id).ShouldNotContain("tell");
    Pick(session, "skip");
    session.Enter("home.followup").ShouldBeFalse();
    session.Restore(new SaveDocument());
    session.Pages.ShouldBeEmpty();
    session.Decisions.ShouldBeEmpty();
    session.Enter("home.yard").ShouldBeTrue();
  }

  [Test]
  public void NewPackCanLinkToExistingContentWithoutAddingCode()
  {
    const string first = """
      {"version":1,"entries":[{"id":"intro","start":"scene","prompt":"Читать"}],"nodes":[],"pages":[]}
      """;
    const string second = """
      {"version":1,"entries":[],"nodes":[
        {"id":"scene","speaker":"Герой","text":"Текст","choices":[{"id":"close","text":"Закрыть"}]}
      ],"pages":[]}
      """;
    using var firstPack = new MemoryStream(Encoding.UTF8.GetBytes(first));
    using var secondPack = new MemoryStream(Encoding.UTF8.GetBytes(second));
    using var events = new EventBus();
    var catalog = NarrativeCatalog.Load([("first.json", firstPack), ("second.json", secondPack)]);
    var session = new NarrativeSession(catalog, events);
    session.Enter("intro").ShouldBeTrue();
    session.View!.Text.ShouldBe("Текст");
    Pick(session, "close");
    session.CanEnter("intro").ShouldBeFalse();
  }

  [Test]
  public void InvalidContentReportsChoiceLocation()
  {
    const string json = """
      {"version":1,"entries":[],"pages":[],"nodes":[
        {"id":"start","speaker":"Герой","text":"Текст","choices":[{"id":"go","text":"Дальше","next":"missing"}]}
      ]}
      """;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
    var failure = Should.Throw<InvalidDataException>(() => NarrativeCatalog.Load(stream, "broken.json"));
    failure.Message.ShouldContain("broken.json.nodes[start].choices[go].next");
  }

  [Test]
  public void InvalidSaveDoesNotOverwriteCurrentState()
  {
    using var events = new EventBus();
    var session = NewSession(events);
    session.Enter("home.kitchen").ShouldBeTrue();
    var document = new SaveDocument();
    using var invalid = JsonDocument.Parse("""{"Version":1,"ActiveEntry":"invalid","ActiveNode":"missing"}""");
    document.Chunks[session.ChunkId] = invalid.RootElement.Clone();

    Should.Throw<InvalidDataException>(() => session.Restore(document));
    session.View!.Entry.ShouldBe("home.kitchen");
  }
}
