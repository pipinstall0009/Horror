namespace Horror.Tests;

using System;
using System.Linq;
using Chickensoft.GoDotTest;
using Godot;
using Horror.Logic.Events;
using Shouldly;

/// <summary>
/// Enforces the two boundaries the project calls hard rules, as a test rather than
/// as a convention: <c>Horror.Logic</c> must not reference the engine, and every
/// event on the bus must be a value type — which is what lets publishing allocate
/// nothing and stops a subscriber mutating an event someone else is reading.
/// </summary>
public class ArchitectureTest : TestClass
{
  public ArchitectureTest(Node testScene) : base(testScene) { }

  [Test]
  public void TheLogicLayerDoesNotReferenceGodot()
  {
    var engineReferences = typeof(EventBus).Assembly
      .GetReferencedAssemblies()
      .Select(assembly => assembly.Name ?? string.Empty)
      .Where(name => name.StartsWith("Godot", StringComparison.Ordinal))
      .ToList();

    engineReferences.ShouldBeEmpty(
      "Horror.Logic must stay engine-agnostic (AGENTS.md rule 1)"
    );
  }

  [Test]
  public void EveryBusEventIsAValueType()
  {
    var events = typeof(GameEvents).GetNestedTypes();

    events.ShouldNotBeEmpty();

    foreach (var type in events)
    {
      type.IsValueType.ShouldBeTrue($"{type.Name} must be a struct, not a class");
    }
  }

  [Test]
  public void PublicDomainContractsStayInsideLogic()
  {
    var assembly = typeof(EventBus).Assembly;
    foreach (var type in assembly.GetExportedTypes())
    {
      // Introspection emits one registry at the assembly root.
      if (type.FullName == "TypeRegistry")
      {
        continue;
      }

      var name = type.Namespace ?? string.Empty;
      (name == "Horror.Logic" || name.StartsWith("Horror.Logic.", StringComparison.Ordinal))
        .ShouldBeTrue($"Unexpected public domain type {type.FullName}");
    }

    assembly.GetReferencedAssemblies()
      .Any(reference => reference.Name == "Horror").ShouldBeFalse();
  }
}
