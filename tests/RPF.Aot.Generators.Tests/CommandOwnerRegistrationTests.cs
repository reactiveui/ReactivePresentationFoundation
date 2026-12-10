// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Aot.Generators.Tests;

/// <summary>Checks the registration of the classes that own commands, which lets <c>CommandConverter</c> resolve them without reflection.</summary>
public sealed class CommandOwnerRegistrationTests
{
    /// <summary>The registry that accepts static member registrations.</summary>
    private const string Contracts = """
        namespace RPF
        {
            public static class XamlStaticMemberRegistry
            {
                public static void Register(System.Type type) { }
            }
        }
        """;

    /// <summary>An assembly with command owners of every shape and classes that own no command.</summary>
    private const string OwnersSource = """
        using System;
        using System.Windows.Input;
        namespace Sample
        {
            public sealed class FieldOwner { public static readonly ICommand Save = null!; }
            public static class PropertyOwner { public static ICommand Open { get; } = null!; }
            public sealed class Run : ICommand
            {
                public event EventHandler? CanExecuteChanged { add { } remove { } }
                public bool CanExecute(object? parameter) => true;
                public void Execute(object? parameter) { }
            }
            public static class DerivedOwner { public static Run Start { get; } = null!; }
            internal static class InternalOwner { public static ICommand Close = null!; }
            public sealed class NoCommands
            {
                public static int Count;
                public static string Name => string.Empty;
                public ICommand Instance = null!;
                public static ICommand Write { set { } }
            }
            public sealed class Generic<T> { public static ICommand Run = null!; }
            public sealed class Outer { private sealed class Secret { public static ICommand Run = null!; } }
        }
        """;

    /// <summary>An assembly that declares a command owner without referencing the registry.</summary>
    private const string PlainSource = """
        using System.Windows.Input;
        namespace Sample
        {
            public sealed class FieldOwner { public static readonly ICommand Save = null!; }
        }
        """;

    /// <summary>Classes with a public static command field or property are registered, whether the member type is the interface or an implementation.</summary>
    /// <param name="owner">The name of the owner class.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("FieldOwner")]
    [Arguments("PropertyOwner")]
    [Arguments("DerivedOwner")]
    [Arguments("InternalOwner")]
    public async Task CommandOwnersAreRegistered(string owner)
    {
        var result = GeneratorRun.Generate(OwnersSource, Contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains($"global::RPF.XamlStaticMemberRegistry.Register(typeof(global::Sample.{owner}));", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Classes without a readable public static command member, generic classes and hidden classes are not registered.</summary>
    /// <param name="owner">The name of the class.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("NoCommands")]
    [Arguments("Generic")]
    [Arguments("Outer.Secret")]
    [Arguments("Run")]
    public async Task OtherClassesAreNotRegistered(string owner)
    {
        var result = GeneratorRun.Generate(OwnersSource, Contracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains($"Sample.{owner}", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>The registrations run only when reflection discovery is off, like the other generated registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationsAreGuardedByTheReflectionSwitch()
    {
        var result = GeneratorRun.Generate(OwnersSource, Contracts);

        await Assert.That(result.Source.Contains("[global::System.Runtime.CompilerServices.ModuleInitializer]", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("TryGetSwitch(\"RPF.ReflectionFallbackEnabled\"", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Without the registry there is nothing to register with, so nothing is generated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NothingIsGeneratedWithoutTheRegistry()
    {
        var result = GeneratorRun.Generate(PlainSource, "namespace Unrelated { public sealed class Marker { } }");

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry", StringComparison.Ordinal)).IsFalse();
    }
}
