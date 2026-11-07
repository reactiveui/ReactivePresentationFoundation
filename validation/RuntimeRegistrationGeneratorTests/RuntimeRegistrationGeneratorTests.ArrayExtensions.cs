// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Validation;

/// <summary>Checks automatic registrations for ArrayExtension element types.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Provides standalone ArrayExtension and registration contracts.</summary>
    private const string ArrayExtensionContracts = """
        namespace System.Windows.Markup
        {
            public class ArrayExtension
            {
                public ArrayExtension() { }
                public ArrayExtension(System.Type arrayType) { }
                public ArrayExtension(System.Array elements) { }
                public System.Type Type { get; set; } = null!;
            }
        }
        namespace RPF
        {
            public static class XamlArrayRegistry
            {
                public static bool DynamicCodeFallbackEnabled => false;
            }
            public static class XamlArrayRegistration<T>
            {
                public static void Register() { }
            }
        }
        """;

    /// <summary>Only the actual ArrayExtension Type property and direct typeof values are discovered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionTypeUsesSemanticPropertyIdentity()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using Ext = System.Windows.Markup.ArrayExtension;
            public sealed class First { }
            public sealed class Second { }
            public sealed class Ignored { }
            public sealed class RpfGeneratedArrayRegistrations { }
            public sealed class Derived : Ext { }
            public sealed class Hidden : Ext { public new System.Type Type { get; set; } = null!; }
            public sealed class Other { public System.Type Type { get; set; } = null!; }
            public class OtherBase { public OtherBase(System.Type type) { } }
            public sealed class OtherDerived : OtherBase { public OtherDerived() : base(typeof(Ignored)) { } }
            public class Consumer
            {
                public void Build(System.Type indirect)
                {
                    var extension = new Ext { Type = typeof(First) };
                    extension.Type = (typeof(Second));
                    _ = new Derived { Type = typeof(First) };
                    _ = new Hidden { Type = typeof(Ignored) };
                    _ = new Other { Type = typeof(Ignored) };
                    extension.Type = indirect;
                }
            }
            """,
            contractSource: ArrayExtensionContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlArrayRegistration<global::First>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlArrayRegistration<global::Second>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::Ignored>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("!global::RPF.XamlArrayRegistry.DynamicCodeFallbackEnabled", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedArrayRegistrations_", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Constructor arguments preserve nullable, array, and closed generic element identities.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionConstructorsDiscoverExactElementTypes()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows.Markup;
            public sealed class Item { }
            public sealed class BaseItem { }
            public sealed class BaseArrayItem { }
            public sealed class ParentItem { }
            public sealed class FromBase : ArrayExtension { public FromBase() : base(typeof(BaseItem)) { } }
            public sealed class FromArrayBase : ArrayExtension { public FromArrayBase() : base(new BaseArrayItem[0]) { } }
            public class Consumer
            {
                public void Build(System.Array unknown)
                {
                    _ = new ArrayExtension(typeof(Item));
                    ArrayExtension targetTyped = new(typeof(Item));
                    _ = new ArrayExtension(arrayType: typeof(Item));
                    _ = new ArrayExtension((typeof(Item)));
                    _ = new ArrayExtension(arrayType: typeof(int?));
                    _ = new ArrayExtension(typeof(List<Item>));
                    _ = new ArrayExtension(typeof(Item[]));
                    _ = new ArrayExtension(elements: new Item[0]);
                    _ = new ArrayExtension((new ParentItem[0]));
                    _ = new ArrayExtension(new int?[0]);
                    _ = new ArrayExtension(new Item[0][]);
                    _ = new ArrayExtension(new[,] { { 1 } });
                    _ = new ArrayExtension(unknown);
                    object[] covariant = new string[0];
                    _ = new ArrayExtension(covariant);
                }
            }
            """,
            contractSource: ArrayExtensionContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlArrayRegistration<global::Item>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlArrayRegistration<int?>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlArrayRegistration<global::Item[]>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::System.Collections.Generic.List<global::Item>>.Register()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<int>.Register()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::BaseItem>.Register()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::BaseArrayItem>.Register()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::ParentItem>.Register()", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<object>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::System.Array>", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Inaccessible and open element types are diagnosed instead of emitting invalid generic arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionUnnameableElementTypesRequireExplicitRegistration()
    {
        var result = Generate(
            """
            using System.Windows.Markup;
            public class Consumer<T>
            {
                private sealed class Hidden { }
                public void Build()
                {
                    _ = new ArrayExtension(typeof(Hidden));
                    _ = new ArrayExtension { Type = typeof(T) };
                }
            }
            """,
            contractSource: ArrayExtensionContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlArrayRegistration<global::Consumer", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlArrayRegistration<T>", StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic =>
            diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("Hidden", StringComparison.Ordinal))).IsTrue();
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic =>
            diagnostic.Id == ExplicitRegistrationDiagnostic && diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture).Contains("T", StringComparison.Ordinal))).IsTrue();
    }

    /// <summary>Non-generic-compatible types are diagnosed without emitting uncompilable registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionUnsupportedGenericArgumentsAreDiagnosed()
    {
        const int expectedCount = 6;
        var result = Generate(
            """
            using System;
            using System.Collections.Generic;
            using System.Windows.Markup;
            public static class StaticOwner { }
            public unsafe class Consumer
            {
                public void Build()
                {
                    _ = new ArrayExtension(typeof(void));
                    _ = new ArrayExtension(typeof(Span<int>));
                    _ = new ArrayExtension(typeof(StaticOwner));
                    _ = new ArrayExtension(typeof(int*));
                    _ = new ArrayExtension(typeof(delegate*<void>));
                    _ = new ArrayExtension(typeof(List<>));
                }
            }
            """,
            contractSource: ArrayExtensionContracts,
            allowUnsafe: true);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        var count = 0;
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Id == "RPFAOT004")
            {
                count++;
            }
        }

        await Assert.That(count).IsEqualTo(expectedCount);
        await Assert.That(result.Source.Contains("XamlArrayRegistration<", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Missing or constrained registration contracts do not produce broken source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionRequiresAccessibleUnconstrainedRegistrationContract()
    {
        const string source = "public class Consumer { public object Build() => new System.Windows.Markup.ArrayExtension(typeof(int)); }";
        var hiddenRegistry = ArrayExtensionContracts.Replace("public static class XamlArrayRegistry", "internal static class XamlArrayRegistry", StringComparison.Ordinal);
        var constrained = ArrayExtensionContracts.Replace("public static class XamlArrayRegistration<T>", "public static class XamlArrayRegistration<T> where T : class", StringComparison.Ordinal);
        var wrongMethod = ArrayExtensionContracts.Replace("public static void Register() { }", "public static void Register(int value) { }", StringComparison.Ordinal);
        foreach (var contract in new[] { hiddenRegistry, constrained, wrongMethod })
        {
            var result = Generate(source, contractSource: contract);
            await Assert.That(result.Errors).IsEqualTo(string.Empty);
            await Assert.That(result.Source.Contains("XamlArrayRegistration<", StringComparison.Ordinal)).IsFalse();
        }
    }

    /// <summary>Extern-only and colliding element names are diagnosed rather than rebound.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionRespectsExternalAliases()
    {
        const string registration = "XamlArrayRegistration<global::External.Item>.Register()";
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var external = CSharpCompilation.Create(
            "ArrayExternal",
            [CSharpSyntaxTree.ParseText("namespace External { public sealed class Item { } }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(external.Emit(stream).Success).IsTrue();
        var image = stream.ToArray();
        const string source = """
            extern alias only;
            public sealed class Consumer
            {
                public object Build() => new System.Windows.Markup.ArrayExtension(typeof(only::External.Item));
            }
            """;
        var aliasOnly = Generate(source, MetadataReference.CreateFromImage(image, new(aliases: ["only"])), contractSource: ArrayExtensionContracts);
        await Assert.That(aliasOnly.Errors).IsEqualTo(string.Empty);
        await Assert.That(aliasOnly.Source.Contains(registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(aliasOnly.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();

        var visibleReference = MetadataReference.CreateFromImage(image, new(aliases: [GlobalAlias, "only"]));
        var visible = Generate(source, visibleReference, contractSource: ArrayExtensionContracts);
        await Assert.That(visible.Errors).IsEqualTo(string.Empty);
        await Assert.That(visible.Source.Contains(registration, StringComparison.Ordinal)).IsTrue();
        const string collisionSource = """
            extern alias only;
            namespace External { public sealed class Item { } }
            public sealed class Consumer
            {
                public object Build() => new System.Windows.Markup.ArrayExtension(typeof(only::External.Item));
            }
            """;
        var collision = Generate(collisionSource, visibleReference, contractSource: ArrayExtensionContracts);
        await Assert.That(collision.Errors).IsEqualTo(string.Empty);
        await Assert.That(collision.Source.Contains(registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(collision.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }

    /// <summary>Dynamic array element identities normalize to their CLR object equivalents.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrayExtensionNormalizesNestedDynamicElements()
    {
        const int expectedSplitCount = 2;
        var result = Generate(
            """
            using System.Collections.Generic;
            using System.Windows.Markup;
            public class Consumer
            {
                public void Build()
                {
                    _ = new ArrayExtension(new List<dynamic>[0]);
                    _ = new ArrayExtension(new List<object>[0]);
                    _ = new ArrayExtension(new dynamic[0][]);
                    _ = new ArrayExtension(new object[0][]);
                }
            }
            """,
            contractSource: ArrayExtensionContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlArrayRegistration<global::System.Collections.Generic.List<object>>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlArrayRegistration<object[]>.Register()").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(Array.Exists(result.Diagnostics, static diagnostic => diagnostic.Id == ExplicitRegistrationDiagnostic)).IsFalse();
    }
}
