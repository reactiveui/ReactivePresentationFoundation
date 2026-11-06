// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Validation;

/// <summary>Checks generated XAML static-member owner registrations.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Only the genuine static extension property and direct typeof values are discovered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMemberOwnersUseSemanticPropertyIdentity()
    {
        const int expectedSplitCount = 2;
        var result = Generate("""
            using Ext = System.Windows.Markup.StaticExtension;
            public sealed class First { }
            public sealed class Second { }
            public sealed class Ignored { }
            public sealed class Derived : Ext { }
            public sealed class Hidden : Ext { public new System.Type MemberType { get; set; } = null!; }
            public sealed class Other { public System.Type MemberType { get; set; } = null!; }
            public sealed class RpfGeneratedStaticMemberRegistrations { }
            public class Consumer
            {
                public void Build(System.Type indirect)
                {
                    var extension = new Ext { MemberType = typeof(First) };
                    extension.MemberType = (typeof(Second));
                    _ = new Derived { MemberType = typeof(First) };
                    _ = new Hidden { MemberType = typeof(Ignored) };
                    _ = new Other { MemberType = typeof(Ignored) };
                    extension.MemberType = indirect;
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Split("XamlStaticMemberRegistry.Register(typeof(global::First))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Split("XamlStaticMemberRegistry.Register(typeof(global::Second))").Length).IsEqualTo(expectedSplitCount);
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::Ignored))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("internal static class RpfGeneratedStaticMemberRegistrations_", StringComparison.Ordinal)).IsTrue();
    }

    /// <summary>Closed owner types retain their exact runtime identity and unnameable owners are diagnosed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMemberOwnersPreserveIdentityAndDiagnoseUnnameableTypes()
    {
        const int expectedDiagnostics = 6;
        var result = Generate("""
            using System;
            using System.Collections.Generic;
            using System.Windows.Markup;
            public sealed class Owner { }
            [Obsolete("legacy")]
            public sealed class Legacy { }
            [System.Diagnostics.CodeAnalysis.Experimental("RPFTEST001")]
            public sealed class ExperimentalOwner { }
            public class Consumer<T>
            {
                private sealed class Hidden { }
                public void Build(StaticExtension extension)
                {
                    extension.MemberType = typeof(int?);
                    extension.MemberType = typeof(Owner[]);
                    extension.MemberType = typeof(List<Owner>);
                    extension.MemberType = typeof(Hidden);
                    extension.MemberType = typeof(T);
            #pragma warning disable CS0618
                    extension.MemberType = typeof(Legacy);
                    extension.MemberType = typeof(List<Legacy>);
                    extension.MemberType = typeof(Legacy[]);
            #pragma warning restore CS0618
            #pragma warning disable RPFTEST001
                    extension.MemberType = typeof(ExperimentalOwner);
            #pragma warning restore RPFTEST001
                }
            }
            """);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(int?))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::Owner[]))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::System.Collections.Generic.List<global::Owner>))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::Legacy))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::ExperimentalOwner))", StringComparison.Ordinal)).IsFalse();
        var count = 0;
        foreach (var diagnostic in result.Diagnostics)
        {
            if (diagnostic.Id != ExplicitRegistrationDiagnostic)
            {
                continue;
            }

            count++;
            await Assert.That(diagnostic.GetMessage(CultureInfo.InvariantCulture).Contains("RPF.XamlStaticMemberRegistry.Register", StringComparison.Ordinal)).IsTrue();
            var text = await diagnostic.Location.SourceTree!.GetTextAsync();
            await Assert.That(text.ToString(diagnostic.Location.SourceSpan).StartsWith("typeof(", StringComparison.Ordinal)).IsTrue();
        }

        await Assert.That(count).IsEqualTo(expectedDiagnostics);
    }

    /// <summary>Static owner generation also works without a WindowsBase registry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMemberOwnersGenerateForStandaloneSystemXaml()
    {
        const string standaloneContracts = """
            namespace System.Windows.Markup
            {
                public class StaticExtension { public System.Type MemberType { get; set; } = null!; }
            }
            namespace RPF
            {
                public static class XamlStaticMemberRegistry { public static void Register(System.Type type) { } }
            }
            """;
        const string source = """
            public sealed class Owner { }
            public class Consumer
            {
                public object Build() => new System.Windows.Markup.StaticExtension { MemberType = typeof(Owner) };
            }
            """;
        var result = Generate(source, contractSource: standaloneContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register(typeof(global::Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RuntimeTypeRegistry", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A different registry contract does not receive uncompilable generated calls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMemberOwnersIgnoreIncompatibleRegistrationContract()
    {
        const string contracts = """
            namespace System.Windows.Markup
            {
                public class StaticExtension { public System.Type MemberType { get; set; } = null!; }
            }
            namespace RPF
            {
                public static class XamlStaticMemberRegistry { public static void Register<T>(System.Type type) { } }
            }
            """;
        const string source = """
            public sealed class Owner { }
            public class Consumer
            {
                public object Build() => new System.Windows.Markup.StaticExtension { MemberType = typeof(Owner) };
            }
            """;
        var result = Generate(source, contractSource: contracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("XamlStaticMemberRegistry.Register", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Extern-only and colliding names are diagnosed rather than bound to a different type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StaticMemberOwnersRespectExternalAliases()
    {
        const string registration = "XamlStaticMemberRegistry.Register(typeof(global::External.Owner))";
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var external = CSharpCompilation.Create(
            "StaticExternal",
            [CSharpSyntaxTree.ParseText("namespace External { public sealed class Owner { } }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(external.Emit(stream).Success).IsTrue();
        var image = stream.ToArray();
        const string source = """
            extern alias only;
            public sealed class Consumer
            {
                public object Build() => new System.Windows.Markup.StaticExtension { MemberType = typeof(only::External.Owner) };
            }
            """;
        var aliasOnly = Generate(source, MetadataReference.CreateFromImage(image, new(aliases: ["only"])));
        await Assert.That(aliasOnly.Errors).IsEqualTo(string.Empty);
        await Assert.That(aliasOnly.Source.Contains(registration, StringComparison.Ordinal)).IsFalse();
        var diagnostic = Array.Find(aliasOnly.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic);
        await Assert.That(diagnostic).IsNotNull();
        var text = await diagnostic!.Location.SourceTree!.GetTextAsync();
        await Assert.That(text.ToString(diagnostic.Location.SourceSpan)).IsEqualTo("typeof(only::External.Owner)");

        var globallyVisible = MetadataReference.CreateFromImage(image, new(aliases: [GlobalAlias, "only"]));
        var visible = Generate(source, globallyVisible);
        await Assert.That(visible.Errors).IsEqualTo(string.Empty);
        await Assert.That(visible.Source.Contains(registration, StringComparison.Ordinal)).IsTrue();
        const string collisionSource = """
            extern alias only;
            namespace External { public sealed class Owner { } }
            public sealed class Consumer
            {
                public object Build() => new System.Windows.Markup.StaticExtension { MemberType = typeof(only::External.Owner) };
            }
            """;
        var collision = Generate(collisionSource, globallyVisible);
        await Assert.That(collision.Errors).IsEqualTo(string.Empty);
        await Assert.That(collision.Source.Contains(registration, StringComparison.Ordinal)).IsFalse();
        await Assert.That(Array.Exists(collision.Diagnostics, static item => item.Id == ExplicitRegistrationDiagnostic)).IsTrue();
    }
}
