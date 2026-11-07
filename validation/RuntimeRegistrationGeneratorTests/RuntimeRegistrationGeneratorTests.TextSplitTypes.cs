// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Validation;

/// <summary>Checks generation of exact text split constructor registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>The minimal text and registry contracts.</summary>
    private const string TextSplitContracts = """
        namespace System.Windows.Documents
        {
            public class Run { }
            public class Span { }
        }
        namespace RPF
        {
            public static class TextElementSplitTypeRegistry { public static void Register(System.Type type) { } }
        }
        """;

    /// <summary>Declared and directly constructed closed subtypes are registered once without switch gating.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextSplitTypesDiscoverDeclarationsAndClosedConstructions()
    {
        const int ExpectedSplitCount = 2;
        var result = Generate(
            """
            using System.Windows.Documents;
            public abstract class AbstractRun : Run { }
            public partial class PlainRun : Run { }
            public partial class PlainRun { }
            public sealed class NoDefaultSpan : Span { public NoDefaultSpan(int value) { } }
            public class GenericRun<T> : Run { }
            public class Outer<T> { public class Nested : Span { } }
            public class Other { }
            public class RpfGeneratedTextSplitRegistrations { }
            public class Consumer
            {
                public void Build()
                {
                    _ = new PlainRun();
                    GenericRun<int> first = new();
                    _ = new GenericRun<int>();
                    _ = new Outer<string>.Nested();
                    _ = new Other();
                }
            }
            """,
            contractSource: TextSplitContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        foreach (var type in new[] { "global::PlainRun", "global::NoDefaultSpan", "global::GenericRun<int>", "global::Outer<string>.Nested" })
        {
            await Assert.That(result.Source.Split($"TextElementSplitTypeRegistry.Register(typeof({type}))").Length).IsEqualTo(ExpectedSplitCount);
        }

        await Assert.That(result.Source.Contains("TextElementSplitTypeRegistry.Register(typeof(global::AbstractRun))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("TextElementSplitTypeRegistry.Register(typeof(global::Other))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedTextSplitRegistrations_", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RPF.ReflectionFallbackEnabled", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Unnameable source types request explicit registrations rather than emitting invalid code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextSplitUnnameableTypesAreDiagnosed()
    {
        var result = Generate(
            """
            using System.Windows.Documents;
            public class Container<T>
            {
                private sealed class Hidden : Run { }
                public sealed class Open : Span { }
                public object Build() => new Hidden();
            }
            """,
            contractSource: TextSplitContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic &&
            diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("TextElementSplitTypeRegistry.Register", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>A shadowed global registry cannot redirect generated registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextSplitRegistryShadowRequiresExplicitRegistration()
    {
        var result = Generate(
            """
            public class RPF { public static class TextElementSplitTypeRegistry { public static void Register(System.Type type) { } } }
            public sealed class UserRun : System.Windows.Documents.Run { }
            """,
            contractSource: TextSplitContracts);

        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("TextElementSplitTypeRegistry.Register(typeof(global::UserRun))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>External constructed subtypes require a safe global binding before generated registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextSplitExternalTypesRespectAliases()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(CreateContractsReference(TextSplitContracts, references));
        var external = CSharpCompilation.Create(
            "ExternalTextSplit",
            [CSharpSyntaxTree.ParseText("namespace External { public sealed class UserRun : System.Windows.Documents.Run { } }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(external.Emit(stream).Success).IsTrue();
        var image = stream.ToArray();
        const string Source = "extern alias only; public class Consumer { public object Build() => new only::External.UserRun(); }";
        const string Registration = "TextElementSplitTypeRegistry.Register(typeof(global::External.UserRun))";
        var aliasOnly = Generate(Source, MetadataReference.CreateFromImage(image, new(aliases: ["only"])), contractSource: TextSplitContracts);
        await Assert.That(aliasOnly.Errors).IsEqualTo(string.Empty);
        await Assert.That(aliasOnly.Source.Contains(Registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(aliasOnly.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsTrue();

        var visible = Generate(Source, MetadataReference.CreateFromImage(image, new(aliases: [GlobalAlias, "only"])), contractSource: TextSplitContracts);
        await Assert.That(visible.Errors).IsEqualTo(string.Empty);
        await Assert.That(visible.Source.Contains(Registration, StringComparison.Ordinal)).IsTrue();
    }
}
