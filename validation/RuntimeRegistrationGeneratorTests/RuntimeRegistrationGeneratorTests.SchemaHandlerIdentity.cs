// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using RPF.Aot.Generators;

namespace RPF.Validation;

/// <summary>Checks assignment handler attribute identity against the paired runtime.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
    /// <summary>Attribute declarations in the destination and impostor assemblies.</summary>
    private const string ForwardedHandlerAttributes = """
        namespace System.Windows.Markup
        {
            public sealed class XamlSetMarkupExtensionAttribute(string name) : System.Attribute { }
            public sealed class XamlSetTypeConverterAttribute(string name) : System.Attribute { }
        }
        """;

    /// <summary>Paired schema runtime forwarding both attribute types.</summary>
    private const string ForwardingHandlerRuntime = """
        [assembly: System.Runtime.CompilerServices.TypeForwardedTo(typeof(System.Windows.Markup.XamlSetMarkupExtensionAttribute))]
        [assembly: System.Runtime.CompilerServices.TypeForwardedTo(typeof(System.Windows.Markup.XamlSetTypeConverterAttribute))]
        namespace System.Xaml
        {
            public class XamlType { }
            public class XamlSchemaContext { public XamlType GetXamlType(System.Type type) => new(); }
        }
        namespace RPF
        {
            public static class XamlSchemaMemberRegistry
            {
                public static bool ReflectionFallbackEnabled => false;
                public static void Register(System.Type type) { }
                public static void RegisterHandlerType(System.Type type) { }
            }
        }
        """;

    /// <summary>Owners compiled against the forwarded attribute destinations.</summary>
    private const string ForwardedHandlerOwners = """
        [System.Windows.Markup.XamlSetMarkupExtension("HandleExtension")]
        public class ExtensionOwner { }
        [System.Windows.Markup.XamlSetTypeConverter("HandleConverter")]
        public class ConverterOwner { }
        public class PlainOwner { }
        """;

    /// <summary>Handler attributes forwarded by the paired runtime retain their identities.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaHandlerAttributesResolveThroughRuntimeTypeForwarders()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        var impostor = await CompileHandlerReference(
            "ImpostorAttributes",
            ForwardedHandlerAttributes + """

            [System.Windows.Markup.XamlSetMarkupExtension("Fake")]
            public class ForwardedImpostorOwner { }
            """,
            references);
        references.Add(await CompileHandlerReference("HandlerAttributes", ForwardedHandlerAttributes, references));
        references.Add(await CompileHandlerReference("HandlerRuntime", ForwardingHandlerRuntime, references));
        references.Add(await CompileHandlerReference(nameof(ForwardedHandlerOwners), ForwardedHandlerOwners, references));
        references.Add(impostor);

        var consumer = CSharpCompilation.Create(
            "ForwardedHandlerConsumer",
            [CSharpSyntaxTree.ParseText("""
                public class Consumer
                {
                    public void Build(System.Xaml.XamlSchemaContext schema)
                    {
                        _ = schema.GetXamlType(typeof(ExtensionOwner));
                        _ = schema.GetXamlType(typeof(ConverterOwner));
                        _ = schema.GetXamlType(typeof(PlainOwner));
                        _ = schema.GetXamlType(typeof(ForwardedImpostorOwner));
                    }
                }
                """)],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        GeneratorDriver driver = CSharpGeneratorDriver.Create(new RuntimeRegistrationGenerator().AsSourceGenerator());
        driver = driver.RunGeneratorsAndUpdateCompilation(consumer, out var output, out var diagnostics);
        List<string> errors = [];
        foreach (var diagnostic in output.GetDiagnostics().AddRange(diagnostics))
        {
            if (diagnostic.Severity == DiagnosticSeverity.Error)
            {
                errors.Add(diagnostic.ToString());
            }
        }

        await Assert.That(string.Join(Environment.NewLine, errors)).IsEqualTo(string.Empty);
        var generated = string.Join(Environment.NewLine, driver.GetRunResult().GeneratedTrees);
        await Assert.That(generated.Contains("RegisterHandlerType(typeof(global::ExtensionOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(generated.Contains("RegisterHandlerType(typeof(global::ConverterOwner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(generated.Contains("RegisterHandlerType(typeof(global::PlainOwner))", StringComparison.Ordinal)).IsFalse();
        await Assert.That(generated.Contains("RegisterHandlerType(typeof(global::ForwardedImpostorOwner))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>A consumer shadow cannot replace the runtime attribute used by an external owner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SchemaHandlerAttributesUsePairedRuntimeIdentity()
    {
        var paths = ((string)AppContext.GetData(TrustedAssemblies)!).Split(Path.PathSeparator);
        List<MetadataReference> references = [];
        foreach (var path in paths)
        {
            references.Add(MetadataReference.CreateFromFile(path));
        }

        references.Add(CreateContractsReference(SchemaMemberContracts, references));
        var external = CSharpCompilation.Create(
            "HandlerExternal",
            [CSharpSyntaxTree.ParseText("namespace External { [System.Windows.Markup.XamlSetMarkupExtension(\"Handle\")] public class Owner { } }")],
            references,
            new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(external.Emit(stream).Success).IsTrue();
        const string source = """
            namespace System.Windows.Markup
            {
                public sealed class XamlSetMarkupExtensionAttribute(string name) : System.Attribute { }
            }
            [System.Windows.Markup.XamlSetMarkupExtension("Fake")]
            public class ImpostorOwner { }
            public class Consumer
            {
                public void Build(System.Xaml.XamlSchemaContext schema)
                {
                    _ = schema.GetXamlType(typeof(External.Owner));
                    _ = schema.GetXamlType(typeof(ImpostorOwner));
                }
            }
            """;
        var result = Generate(source, MetadataReference.CreateFromImage(stream.ToArray()), contractSource: SchemaMemberContracts);
        await Assert.That(result.Errors).IsEqualTo(string.Empty);
        await Assert.That(result.Source.Contains("RegisterHandlerType(typeof(global::External.Owner))", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Source.Contains("RegisterHandlerType(typeof(global::ImpostorOwner))", StringComparison.Ordinal)).IsFalse();
    }

    /// <summary>Compiles a fixture assembly and returns its reference.</summary>
    /// <param name="name">The assembly name.</param>
    /// <param name="source">The fixture source.</param>
    /// <param name="references">The compilation references.</param>
    /// <returns>The emitted fixture assembly.</returns>
    private static async Task<PortableExecutableReference> CompileHandlerReference(string name, string source, List<MetadataReference> references)
    {
        var compilation = CSharpCompilation.Create(name, [CSharpSyntaxTree.ParseText(source)], references, new(OutputKind.DynamicallyLinkedLibrary));
        await using var stream = new MemoryStream();
        await Assert.That(compilation.Emit(stream).Success).IsTrue();
        return MetadataReference.CreateFromImage(stream.ToArray());
    }
}
