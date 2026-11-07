// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Validation;

/// <summary>Checks factory constructor metadata discovery.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The minimal factory and registry contracts.</summary>
    private const string FactoryContracts = """
        namespace System.Windows
        {
            public class FrameworkElementFactory
            {
                public FrameworkElementFactory() { }
                public FrameworkElementFactory(System.Type type) { }
                public FrameworkElementFactory(System.Type type, string name) { }
                public FrameworkElementFactory(string text) { }
                public System.Type Type { get; set; } = null!;
            }
        }
        namespace RPF
        {
            public static class FrameworkElementFactoryTypeRegistry { public static void Register(System.Type type) { } }
        }
        """;

    /// <summary>Discovers direct constructor arguments and real property assignments only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryDirectTypesUseBoundApiIdentity()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using F = System.Windows.FrameworkElementFactory;
            public class First { }
            public class Second { }
            public class Third { }
            public class Fourth { }
            public class Ignored { }
            public class RpfGeneratedFactoryTypeRegistrations { }
            public class Derived : F { public Derived() : base(typeof(Fourth)) { } }
            public class Hidden : F { public new System.Type Type { get; set; } = null!; }
            public class Other { public System.Type Type { get; set; } = null!; }
            public class Consumer
            {
                public void Build(System.Type indirect)
                {
                    _ = new F(typeof(First));
                    F f = new(name: "part", type: typeof(Second));
                    f.Type = (typeof(Third));
                    _ = new F { Type = typeof(First) };
                    _ = new Hidden { Type = typeof(Ignored) };
                    _ = new Other { Type = typeof(Ignored) };
                    _ = new F(indirect);
                    _ = new F("text");
                }
            }
            """,
            contractSource: FactoryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var type in new[] { "First", "Second", "Third", "Fourth" })
        {
            await Assert.That(result.Source.Split($"FrameworkElementFactoryTypeRegistry.Register(typeof(global::{type}))").Length).IsEqualTo(expectedSplitCount);
        }

        await Assert.That(result.Source.Contains("FrameworkElementFactoryTypeRegistry.Register(typeof(global::Ignored))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedFactoryTypeRegistrations_", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Inaccessible and open types report explicit registration requirements.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryUnnameableTypesAreDiagnosed()
    {
        var result = Generate(
            """
            using System.Windows;
            public class Consumer<T>
            {
                private class Hidden { }
                public void Build()
                {
                    _ = new FrameworkElementFactory(typeof(Hidden));
                    _ = new FrameworkElementFactory { Type = typeof(T) };
                }
            }
            """,
            contractSource: FactoryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static d =>
            d.Id == ExplicitRegistrationDiagnostic && d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Hidden", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Array.Exists(result.Diagnostics, static d =>
            d.Id == ExplicitRegistrationDiagnostic && d.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("T", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>An unavailable registration contract does not produce generated calls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryRequiresMatchingRegistrationContract()
    {
        var contract = FactoryContracts.Replace("public static class FrameworkElementFactoryTypeRegistry", "internal static class FrameworkElementFactoryTypeRegistry", StringComparison.Ordinal);
        var result = Generate("public class C { public object Build() => new System.Windows.FrameworkElementFactory(typeof(C)); }", contractSource: contract);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("FrameworkElementFactoryTypeRegistry.Register(", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A consumer type cannot redirect generated registration to a lookalike registry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactoryRegistryShadowRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF
            {
                public static class FrameworkElementFactoryTypeRegistry { public static void Register(System.Type type) { } }
            }
            public class Consumer { public object Build() => new System.Windows.FrameworkElementFactory(typeof(Consumer)); }
            """,
            contractSource: FactoryContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("FrameworkElementFactoryTypeRegistry.Register(", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static d => d.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>A source-linked registry can be referenced from the same assembly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FactorySourceLinkedContractIsSupported()
    {
        var result = Generate($"{FactoryContracts}\npublic class C {{ public object Build() => new System.Windows.FrameworkElementFactory(typeof(C)); }}", contractSource: string.Empty);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("FrameworkElementFactoryTypeRegistry.Register(typeof(global::C))", StringComparison.Ordinal)).IsTrue();
    }
}
