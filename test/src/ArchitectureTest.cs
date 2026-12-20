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
  public void ComponentsMustDeclareDependenciesWithoutAServiceRegistry()
  {
    var component = typeof(Horror.Framework.Components.Component);
    var classes = component.Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(component));
    foreach (var type in classes)
    {
      foreach (var dependency in type.GetConstructors().SelectMany(ctor => ctor.GetParameters()))
      {
        typeof(Horror.Framework.IServiceRegistry).IsAssignableFrom(dependency.ParameterType).ShouldBeFalse(type.Name);
        dependency.ParameterType.ShouldNotBe(typeof(Horror.Framework.Bootstrap));
      }

      var file = ProjectSettings.GlobalizePath("res://src/game");
      var source = System.IO.Directory.GetFiles(file, $"{type.Name}.cs", System.IO.SearchOption.AllDirectories);
      if (type.Namespace?.StartsWith("Horror.Gameplay.", StringComparison.Ordinal) == true)
      {
        source.Length.ShouldBe(1);
        System.IO.File.ReadAllText(source.Single()).ShouldNotContain("Bootstrap.Instance");
      }
    }
  }

  [Test]
  public void SimulationFeaturesCannotDependOnMenuOrSaveAdapters()
  {
    var root = ProjectSettings.GlobalizePath("res://Horror.Logic");
    foreach (var feature in new[] { "Combat", "Enemies", "Items", "Player", "World" })
    {
      foreach (var path in System.IO.Directory.EnumerateFiles(System.IO.Path.Combine(root, feature), "*.cs", System.IO.SearchOption.AllDirectories))
      {
        var source = System.IO.File.ReadAllText(path);
        source.ShouldNotContain("Horror.Logic.Menu");
        source.ShouldNotContain("Horror.Logic.Save");
        source.ShouldNotContain("using Godot");
      }
    }
  }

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
      foreach (var field in type.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public))
      {
        field.IsInitOnly.ShouldBeTrue($"{type.Name}.{field.Name} must be readonly");
        (field.FieldType.IsValueType || field.FieldType == typeof(string)).ShouldBeTrue(field.Name);
      }

      type.IsValueType.ShouldBeTrue($"{type.Name} must be a struct, not a class");
    }
  }

  [Test]
  public void DomainImportsRespectFeatureBoundaries()
  {
    string[] allowed = [
      "Interaction.Items", "Interaction.Objectives", "Items.Events", "Menus.Game",
      "Objectives.Events", "Objectives.Session", "Player.Game", "Session.Menu", "World.Game"
    ];
    var root = ProjectSettings.GlobalizePath("res://Horror.Logic");
    foreach (var file in System.IO.Directory.EnumerateFiles(root, "*.cs", System.IO.SearchOption.AllDirectories))
    {
      var feature = System.IO.Path.GetRelativePath(root, file).Split(System.IO.Path.DirectorySeparatorChar)[0];
      if (feature is "obj" or "bin")
      {
        continue;
      }

      const string prefix = "using Horror.Logic.";
      foreach (var line in System.IO.File.ReadLines(file).Select(line => line.Trim()).Where(line => line.StartsWith(prefix, StringComparison.Ordinal)))
      {
        var target = line[prefix.Length..].Split('.', ';')[0];
        if (feature != target)
        {
          allowed.ShouldContain($"{feature}.{target}", file);
        }
      }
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
