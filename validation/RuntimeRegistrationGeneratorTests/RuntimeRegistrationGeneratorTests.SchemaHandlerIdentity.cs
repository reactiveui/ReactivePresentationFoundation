// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Validation;

/// <summary>Checks assignment handler attribute identity against the paired runtime.</summary>
public sealed partial class RuntimeRegistrationGeneratorTests
{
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
}
