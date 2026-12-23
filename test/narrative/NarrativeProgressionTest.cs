namespace Horror.Narrative.Tests;

using System.Text;
using System.Text.Json;
using Horror.Logic.Events;
using Horror.Logic.Narrative;
using Horror.Logic.Save;
using NUnit.Framework;
using Shouldly;

public sealed class NarrativeProgressionTest
{
  [Test]
  public void EveryMenuProfileCanStartTheHomeConversation()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.MenuProfiles.Count.ShouldBe(12);
    session.MenuProfiles.Select(profile => profile.Icon).Distinct().Count().ShouldBe(12);
    foreach (var profile in session.MenuProfiles)
    {
      session.SetNextProfile(profile.Id).ShouldBeTrue();
      session.ResetForNewGame();
      session.Profile!.Id.ShouldBe(profile.Id);
      session.CanEnter("home.profile").ShouldBeFalse();
      session.Enter("home.kitchen").ShouldBeTrue();
      session.View!.Options.Count.ShouldBeGreaterThan(0);
    }
  }
  [Test]
  public void SelectedProfileIsAppliedOnceWhenStartingAndRestoredFromSave()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.SetNextProfile("missing").ShouldBeFalse();
    session.SetNextProfile("social").ShouldBeTrue();
    session.SetDefaultNextProfile();
    session.ResetForNewGame();
    session.Profile!.Id.ShouldBe("social");
    session.CanEnter("home.profile").ShouldBeFalse();
    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.Profile!.Id.ShouldBe("social");
  }
  private static NarrativeCatalog LoadGameContent(params (string Name, Stream Data)[] additional)
  {
    var assembly = typeof(NarrativeProgressionTest).Assembly;
    var sources = assembly.GetManifestResourceNames().Order(StringComparer.Ordinal)
      .Select(name => (name, assembly.GetManifestResourceStream(name)!)).ToArray();
    try
    {
      return NarrativeCatalog.Load(sources.Concat(additional));
    }
    finally
    {
      foreach (var (_, data) in sources)
      {
        data.Dispose();
      }
    }
  }

  [Test]
  public void SocialProfileCanReflectThroughIronyAfterTheVisit()
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.profile").ShouldBeTrue();
    Select(session, "@profile.social");
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "joke");
    Select(session, "done");
    session.Enter("visit.arrival").ShouldBeTrue();
    Select(session, "answer");
    Select(session, "play");
    session.Enter("visit.console").ShouldBeTrue();
    Select(session, "stay");
    session.NotebookPrompt.ShouldBeNull();
    session.Enter("home.after_visit").ShouldBeTrue();
    Select(session, "end");
    session.Enter(session.NotebookPrompt!.Id).ShouldBeTrue();
    session.View!.Options[0].Id.ShouldBe("irony");
    Select(session, "irony");
    session.Pages.Last().Id.ShouldBe("evening.irony");
    session.NotebookPrompt.ShouldBeNull();
  }

  [TestCase("send_return", "sit", "home.together")]
  [TestCase("ignore", "space", "home.space")]
  [TestCase("ignore", "admit", "home.supper")]
  public void MessageChangesSupperAfterReload(string response, string reply, string note)
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.CanEnter("visit.phone").ShouldBeFalse();
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");
    session.Enter("visit.arrival").ShouldBeTrue();
    Select(session, "later");
    Select(session, "play");
    session.Enter("visit.console").ShouldBeTrue();
    Select(session, "stay");
    session.Enter("visit.phone").ShouldBeTrue();
    Select(session, response);
    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.CanEnter("visit.phone").ShouldBeFalse();
    restored.Knows("mother", "visit.sent_return").ShouldBe(response == "send_return");
    restored.Knows("mother", "visit.ignored_message").ShouldBeFalse();
    restored.Meter("friend_trust").ShouldBe(3);
    restored.Enter("home.after_visit").ShouldBeTrue();
    Select(restored, reply);
    restored.Pages.Select(page => page.Id).ShouldContain(note);
    restored.NotebookPrompt!.Id.ShouldBe("evening.reflect");
    restored.Enter("evening.reflect").ShouldBeTrue();
    Select(restored, "analysis");
    restored.Beliefs("analysis").ShouldBe(1);
    restored.NotebookPrompt.ShouldBeNull();
    restored.Pages.Last().Id.ShouldBe("evening.analysis");
  }

  [Test]
  public void JournalRecallsOnlyFinishedConversationsAndWhatWasActuallySaid()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "boundary");
    session.Suspend().ShouldBeTrue();
    session.Recollections(false).ShouldBeEmpty();
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "keep_walking");
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "take_time");
    var save = new SaveDocument();
    session.Capture(save);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(save);
    var memories = restored.Recollections(false).ToArray();
    memories.Select(page => page.Id).ShouldBe(["home.yard", "home.kitchen"]);
    memories[1].Text.ShouldContain("Мам, я…");
    memories[1].Text.ShouldNotContain("сам решу");
    memories[1].Text.ShouldContain("Дай мне минуту");
    restored.ResetForNewGame();
    restored.Recollections(false).ShouldBeEmpty();
    restored.PageCount.ShouldBe(0);
  }

  [TestCase("send", "visit.sent")]
  [TestCase("later", "visit.delayed")]
  public void JournalFollowsThePromise(string answer, string expected)
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");
    session.Enter("visit.arrival").ShouldBeTrue();
    Select(session, answer);
    Select(session, "play");
    session.Pages.Select(page => page.Id).ShouldBe(["kitchen.promise", expected]);
    session.CompletedCount.ShouldBe(2);
  }

  [Test]
  public void ProfilesComeFromContentAndAffectAvailableReplies()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.profile").ShouldBeTrue();
    var profileChoices = session.View!.Options.Select(choice => choice.Id).ToHashSet(StringComparer.Ordinal);
    foreach (var profile in new[] { "quiet", "rebel", "achiever", "social", "dreamer" })
    {
      profileChoices.ShouldContain("@profile." + profile);
    }
    Select(session, "@profile.social");
    session.Profile!.Id.ShouldBe("social");
    session.Meter("tension").ShouldBe(12);
    session.Enter("home.profile").ShouldBeFalse();
    session.Enter("home.kitchen").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldContain("joke");

    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.Profile!.Id.ShouldBe("social");
    restored.Meter("tension").ShouldBe(12);
    restored.View!.Options.Select(choice => choice.Id).ShouldContain("joke");
  }

  [Test]
  public void SuspendedSceneKeepsItsNodeAcrossOtherScenesAndDiskRoundTrip()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "boundary");
    session.View!.InterruptedLine.ShouldBe("Мам, я…");
    session.Suspend().ShouldBeTrue();
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "keep_walking");
    var document = new SaveDocument();
    session.Capture(document);

    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.Enter("home.kitchen").ShouldBeTrue();
    restored.View!.Options.Select(choice => choice.Id).ShouldContain("take_time");
    Select(restored, "take_time");
    restored.Meter("awareness").ShouldBe(10);
    restored.Pages.Count(page => page.Id == "kitchen.boundary").ShouldBe(1);
  }

  [Test]
  public void ReadingPracticeAndReflectionOpenDifferentWaysToReturn()
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.practice").ShouldBeFalse();
    session.Enter("home.reading").ShouldBeTrue();
    Select(session, "close");
    session.View.ShouldBeNull();
    session.Enter("home.reading").ShouldBeTrue();
    Select(session, "keep");
    session.Enter("home.practice").ShouldBeTrue();
    Select(session, "try");
    Select(session, "finish");
    session.Meter("assertiveness").ShouldBe(75);
    session.Knows("hero", "skill.boundaries_rehearsed").ShouldBeTrue();

    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "listen");
    Select(session, "done");
    session.Enter("home.friend").ShouldBeTrue();
    Select(session, "skip");
    session.Enter("home.reflection").ShouldBeTrue();
    Select(session, "analysis");
    session.Beliefs("analysis").ShouldBe(1);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "leave");
    session.Enter("home.return").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldContain("observed");
    Select(session, "boundary");
    session.Decisions[^1].Fumbled.ShouldBeFalse();
    session.Knows("hero", "home.boundary_kept").ShouldBeTrue();
  }

  [Test]
  public void RandomOutcomeIsStableOnReloadAndCanDifferBySeed()
  {
    const string json = """
      {"version":1,"entries":[{"id":"scene","start":"start","prompt":"Начать"}],"pages":[],
       "nodes":[{"id":"start","speaker":"Герой","text":"Текст","choices":[
        {"id":"prepare","text":"Собраться","effects":[{"kind":"adjust","id":"skill","value":35}],"next":"attempt"}]},
        {"id":"attempt","speaker":"Герой","text":"Текст","choices":[
         {"id":"talk","text":"Сказать","attempt":{"resource":"skill","minimum":35,"onFumble":"fail","performed":"Да","interrupted":"Д...","risk":
          {"basePercent":50,"stress":"tension","stressWeight":0,"skill":"skill","skillWeight":0}}}]},
        {"id":"fail","speaker":"Герой","text":"Текст","choices":[{"id":"leave","text":"Уйти"}]}]}
      """;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
    var catalog = NarrativeCatalog.Load(stream, "risk.json");
    using var events = new EventBus();

    bool run(uint seed)
    {
      var session = new NarrativeSession(catalog, events, () => seed);
      session.Enter("scene").ShouldBeTrue();
      Select(session, "prepare");
      var document = new SaveDocument();
      session.Capture(document);
      Select(session, "talk");
      var outcome = session.Decisions[^1].Fumbled;
      var restored = new NarrativeSession(catalog, events, () => 400);
      restored.Restore(document);
      Select(restored, "talk");
      restored.Decisions[^1].Fumbled.ShouldBe(outcome);
      return outcome;
    }

    run(1).ShouldBeTrue();
    run(uint.MaxValue / 2).ShouldBeFalse();
  }

  [Test]
  public void TerminalEffectPicksAuthoredEndingAndPreservesItOnLoad()
  {
    const string fixture = """
      {"version":1,"entries":[{"id":"final","start":"end","prompt":"Выбрать"}],"pages":[],
       "nodes":[{"id":"end","speaker":"Герой","text":"Текст","choices":[
        {"id":"own_plan","text":"Сохранить свои планы","voice":"analysis","effects":[
          {"kind":"learn","actor":"hero","id":"ending.kept_my_plan"},{"kind":"ending","id":"resolve"}]},
        {"id":"drift","text":"Промолчать","effects":[{"kind":"ending","id":"resolve"}]}]}]}
      """;
    using var fixtureStream = new MemoryStream(Encoding.UTF8.GetBytes(fixture));
    var catalog = LoadGameContent(("fixture", fixtureStream));
    using var events = new EventBus();
    var session = new NarrativeSession(catalog, events);
    session.Enter("final").ShouldBeTrue();
    Select(session, "own_plan");
    session.Ending!.Id.ShouldBe("separation");
    session.Ending.Letter.ShouldNotBeNullOrWhiteSpace();
    var document = new SaveDocument();
    session.Capture(document);

    session.ResetForNewGame();
    session.Enter("final").ShouldBeTrue();
    Select(session, "drift");
    session.Ending!.Id.ShouldBe("drift");
    session.Restore(document);
    session.Ending!.Id.ShouldBe("separation");
  }

  [Test]
  public void SofteningRespectsWordBoundariesCapitalizationAndPunctuation()
  {
    var language = LoadGameContent().Language;
    language.Soften("Заебался? ХУЙ; хуйня. нехуй Костя.").ShouldBe("Устал? ХРЕН; ерунда. нехуй Костя.");
  }

  [Test]
  public void InvalidSuspendedNodeCannotReplaceCurrentState()
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.yard").ShouldBeTrue();
    using var invalid = JsonDocument.Parse("""{"Version":1,"Suspended":{"home.kitchen":{"Node":"yard.voice"}}}""");
    var document = new SaveDocument();
    document.Chunks[session.ChunkId] = invalid.RootElement.Clone();
    Should.Throw<InvalidDataException>(() => session.Restore(document));
    session.View!.Entry.ShouldBe("home.yard");
  }

  [Test]
  public void CascadeSurvivesTwoSavesWithFrozenJournalVariant()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "leave");
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "listen");
    Select(session, "done");
    session.Enter("home.friend").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");

    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.Enter("home.followup").ShouldBeTrue();
    Select(restored, "wait");
    restored.View.ShouldBeNull();
    restored.Enter("home.reflection").ShouldBeTrue();
    Select(restored, "analysis");
    restored.Pages.Single(page => page.Id == "thought.analysis").Mood.ShouldBe("собранно");
    restored.Capture(document);
    session.Restore(document);

    session.Enter("home.return").ShouldBeTrue();
    session.Knows("hero", "home.return_remembers_reply").ShouldBeTrue();
    Select(session, "leave");
    session.Enter("home.followup").ShouldBeTrue();
    Select(session, "reply");
    session.Pages.Count(page => page.Id == "friend.response").ShouldBe(1);
    session.Pages.Single(page => page.Id == "thought.analysis").Text.ShouldStartWith("Голос был.");
  }

  [Test]
  public void ConfrontationOffersGroundingAndEmitsACommittedDecision()
  {
    using var events = new EventBus();
    NarrativeChoiceResolved? resolved = null;
    using var binding = events.Subscribe<NarrativeChoiceResolved>(choice => resolved = choice);
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.profile").ShouldBeTrue();
    Select(session, "@profile.rebel");
    session.Enter("home.reading").ShouldBeTrue();
    Select(session, "keep");
    session.Enter("home.grounding").ShouldBeTrue();
    Select(session, "keep");
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "keep_walking");
    session.Enter("home.friend").ShouldBeTrue();
    Select(session, "skip");
    session.Enter("home.reflection").ShouldBeTrue();
    session.View!.Options[0].Id.ShouldBe("anger");
    Select(session, "anger");
    session.Enter("home.confrontation").ShouldBeTrue();
    session.View!.BodyReaction.ShouldNotBeNull().ShouldContain("Горло");
    var tension = session.Meter("tension");
    Select(session, "ground");
    resolved!.Value.Decision.Choice.ShouldBe("ground");
    session.Meter("tension").ShouldBe(tension - 15);
    session.Pages.Any(page => page.Id == "confrontation.line").ShouldBeTrue();
  }

  [Test]
  public void AConversationCycleWithoutAnExitIsRejected()
  {
    const string json = """
      {"version":1,"entries":[{"id":"scene","start":"loop","prompt":"Начать"}],"pages":[],
       "nodes":[{"id":"loop","speaker":"Герой","text":"Текст","choices":[{"id":"again","text":"Ещё раз","next":"loop"}]}]}
      """;
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
    Should.Throw<InvalidDataException>(() => NarrativeCatalog.Load(stream, "cycle.json"))
      .Message.ShouldContain("no unconditional path");
  }

  [Test]
  public void TheOverlayFlowRejectsAnUnrequestedOpeningOnStart()
  {
    var flow = new NarrativeOverlayFlow();
    flow.Start();
    flow.Value.ShouldBeOfType<NarrativeOverlayFlow.State.Closed>();
    flow.Input(new NarrativeOverlayFlow.ShowDialogue());
    flow.Value.ShouldBeOfType<NarrativeOverlayFlow.State.Dialogue>();
    flow.Input(new NarrativeOverlayFlow.Close());
    flow.Input(new NarrativeOverlayFlow.ShowJournal());
    flow.Value.ShouldBeOfType<NarrativeOverlayFlow.State.Journal>();
    flow.Stop();
  }

  [Test]
  public void AuthoredOpeningCanBeReplayedForManySeeds()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    string[] entries = ["home.profile", "home.reading", "home.practice", "home.grounding", "home.kitchen",
      "home.yard", "home.friend", "home.followup", "home.reflection", "home.confrontation", "home.return"];
    for (var seed = 1u; seed <= 128; seed++)
    {
      var random = new Random((int)seed);
      var session = new NarrativeSession(catalog, events, () => seed);
      var replay = new NarrativeSession(catalog, events);
      var save = new SaveDocument();

      foreach (var entry in entries)
      {
        if (!session.Enter(entry))
        {
          continue;
        }

        for (var step = 0; session.View is { } view; step++)
        {
          step.ShouldBeLessThan(16, $"seed {seed}, entry {entry}");
          view.Options.ShouldNotBeEmpty($"seed {seed}, entry {entry}");
          var option = view.Options[random.Next(view.Options.Count)].Id;
          session.Capture(save);
          replay.Restore(save);
          Select(session, option);
          Select(replay, option);
          session.Decisions.ShouldBe(replay.Decisions);
          session.View?.Text.ShouldBe(replay.View?.Text);
          session.Pages.Select(page => page.Text).ShouldBe(replay.Pages.Select(page => page.Text));
        }
      }
    }
  }

  [Test]
  public void MirrorDeadlineIsSavedAndTimesOutExactlyOnce()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.reading").ShouldBeTrue();
    Select(session, "keep");
    session.Enter("home.practice").ShouldBeTrue();
    Select(session, "try");
    session.View!.Options.Select(choice => choice.Id).ShouldNotContain("miss");
    session.Choose(session.View.Revision, "miss").ShouldBeFalse();
    session.AdvanceDeadline(1.5);
    session.RemainingMilliseconds.ShouldBe(3000);
    session.Suspend().ShouldBeTrue();
    session.AdvanceDeadline(30);
    var save = new SaveDocument();
    session.Capture(save);

    var restored = new NarrativeSession(catalog, events);
    restored.Restore(save);
    restored.Enter("home.practice").ShouldBeTrue();
    restored.RemainingMilliseconds.ShouldBe(3000);
    var revision = restored.View!.Revision;
    restored.AdvanceDeadline(3);
    restored.AdvanceDeadline(30);
    restored.Decisions.Count(choice => choice.Choice == "miss").ShouldBe(1);
    restored.Decisions[^1].Lane.ShouldBe("automatic");
    restored.Choose(revision, "finish").ShouldBeFalse();
    Select(restored, "calm");
    Select(restored, "finish");
    restored.Knows("hero", "skill.boundaries_rehearsed").ShouldBeTrue();
  }

  [Test]
  public void FriendVisitPaysOffThePromiseAndTheChoiceToListen()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "listen");
    Select(session, "done");

    session.Enter("visit.arrival").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldContain("send");
    Select(session, "send");
    session.Knows("mother", "visit.checked_in").ShouldBeTrue();
    Select(session, "go_window");
    session.CanEnter("visit.console").ShouldBeFalse();
    session.Enter("visit.window").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldContain("tell");
    session.Knows("friend", "yard.heard_voice").ShouldBeFalse();

    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.View!.Entry.ShouldBe("visit.window");
    Select(restored, "tell");
    Select(restored, "finish");
    restored.Knows("friend", "yard.heard_voice").ShouldBeTrue();
    restored.Enter("home.after_visit").ShouldBeTrue();
    Select(restored, "explain");
    restored.Pages.Select(page => page.Id).ShouldContain("visit.home_memory");
  }

  [Test]
  public void AVisitWithoutTheYardSceneStillOffersTheSharedActivity()
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("visit.arrival").ShouldBeTrue();
    Select(session, "answer");
    session.View!.Options.Select(choice => choice.Id).ShouldNotContain("go_window");
    Select(session, "play");
    session.CanEnter("visit.window").ShouldBeFalse();
    session.Enter("visit.console").ShouldBeTrue();
    Select(session, "stay");
    session.Pages.Select(page => page.Id).ShouldContain("visit.game_memory");
    session.Enter("home.after_visit").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldNotContain("explain");
    Select(session, "end");
  }

  [Test]
  public void ThePreviouslySentMessageChangesTheConversationAtTheWindow()
  {
    using var events = new EventBus();
    var session = new NarrativeSession(LoadGameContent(), events);
    session.Enter("home.kitchen").ShouldBeTrue();
    Select(session, "boundary");
    Select(session, "yield");
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "listen");
    Select(session, "done");
    session.Enter("home.friend").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");
    session.Enter("visit.arrival").ShouldBeTrue();
    session.View!.Options.Select(choice => choice.Id).ShouldContain("need_time");
    Select(session, "need_time");
    Select(session, "go_window");
    session.Enter("visit.window").ShouldBeTrue();
    session.View!.Text.ShouldContain("из сообщения");
    Select(session, "listen");
    Select(session, "finish");
  }

  [Test]
  public void AuthoredEchoSurvivesSavingAndPrecedesItsConsequence()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    session.Enter("home.yard").ShouldBeTrue();
    Select(session, "listen");
    Select(session, "done");
    session.Enter("home.friend").ShouldBeTrue();
    Select(session, "tell");
    Select(session, "done");

    var document = new SaveDocument();
    session.Capture(document);
    var restored = new NarrativeSession(catalog, events);
    restored.Restore(document);
    restored.Enter("visit.arrival").ShouldBeTrue();
    restored.View!.Echoes!.Single().ShouldContain("телефону");
    restored.Inspect().Queue.Single().EchoPlayed.ShouldBeTrue();
    restored.Pages.Any(page => page.Id == "friend.response").ShouldBeFalse();

    restored.Suspend().ShouldBeTrue();
    restored.Capture(document);
    restored.Restore(document);
    restored.Enter("visit.arrival").ShouldBeTrue();
    restored.View!.Echoes.ShouldBeNull();
    Select(restored, "answer");
    Select(restored, "leave");
    restored.Enter("home.followup").ShouldBeTrue();
    restored.Pages.Any(page => page.Id == "friend.response").ShouldBeTrue();
    restored.View!.Echoes.ShouldBeNull();
  }

  [Test]
  public void AuthoredDependenciesHaveNoOrphansOrUnusedLines()
  {
    var audit = LoadGameContent().Audit;
    audit.UnreachableNodes.ShouldBeEmpty();
    audit.UnusedLines.ShouldBeEmpty();
    var dependency = audit.Dependencies.Single(link => link.Variable == "fact:hero/yard.heard_voice");
    dependency.Writes.ShouldContain("yard.notice/listen");
    dependency.Reads.ShouldContain("visit.choose_activity/go_window");
    audit.Dependencies.Any(link => link.Endings.Count > 0).ShouldBeTrue();
    var output = Path.Combine(TestContext.CurrentContext.TestDirectory, "narrative-dependencies.md");
    File.WriteAllText(output, audit.ToMarkdown());
    TestContext.AddTestAttachment(output);
  }

  [Test]
  public void AuthoredVisitPresetSelectsMostSpecificStorylet()
  {
    using var events = new EventBus();
    var catalog = LoadGameContent();
    var session = new NarrativeSession(catalog, events);
    var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "presets", "high_tension_visit.json");
    using var snapshot = JsonDocument.Parse(File.ReadAllText(path));
    var document = new SaveDocument();
    document.Chunks[session.ChunkId] = snapshot.RootElement;
    session.Restore(document);
    session.Meter("tension").ShouldBe(92);
    session.SetRiskSeed(21);
    session.Inspect().Seed.ShouldBe(21u);
    session.Enter("visit.arrival").ShouldBeTrue();
    session.View!.Text.ShouldContain("написал и сразу пропал");
  }

  private static void Select(NarrativeSession session, string id)
    => session.Choose(session.View!.Revision, id).ShouldBeTrue();
}
