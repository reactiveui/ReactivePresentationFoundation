// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Checks command literals on the properties of application-defined elements, which resolve their owner type at build time.</summary>
public sealed class CustomCommandLiteralCompilerTests
{
    /// <summary>The independent application declarations.</summary>
    private const string Model = """
        #nullable enable
        namespace Fixture
        {
            public class Commands { public static object Save { get; } = new(); }
            public class Host { public object? Command { get; set; } public string? Caption { get; set; } }
        }
        """;

    /// <summary>The XAML namespace declarations of the checks.</summary>
    private const string Declarations = "xmlns=\"http://schemas.microsoft.com/winfx/2006/xaml/presentation\" xmlns:f=\"clr-namespace:Fixture\"";

    /// <summary>A literal that names a type of the project passes the type to the conversion, with the attribute and its position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerOfACustomCommandLiteralIsResolvedAtBuildTime()
    {
        var emitter = Emitter(withSymbols: true);
        _ = emitter.Emit(Parse("Command=\"f:Commands.Save\""), null, false);
        var source = emitter.Statements.ToString();

        await Assert.That(source).Contains("XamlLiteralConverter.SetWithOwner(");
        await Assert.That(source).Contains("\"f:Commands.Save\", typeof(global::Fixture.Commands), \"Command\", \"Fixture.xaml\", ");
    }

    /// <summary>Text that does not name a type of the project, or a build without symbols, keeps the plain literal conversion.</summary>
    /// <param name="attribute">The attribute text.</param>
    /// <param name="withSymbols">Whether the project symbols are available.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Caption=\"Version.Name\"", true)]
    [Arguments("Caption=\"f:Missing.Name\"", true)]
    [Arguments("Command=\"f:Commands.Save\"", false)]
    [Arguments("Caption=\"plain\"", true)]
    public async Task OtherLiteralsKeepThePlainConversion(string attribute, bool withSymbols)
    {
        var emitter = Emitter(withSymbols);
        _ = emitter.Emit(Parse(attribute), null, false);
        var source = emitter.Statements.ToString();

        await Assert.That(source).Contains("XamlLiteralConverter.Set(");
        await Assert.That(source).DoesNotContain("SetWithOwner");
    }

    /// <summary>The generated converter resolves the command of a property whose type is the command interface and reports a failure with its position.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GeneratedConverterRoutesCommandPropertiesThroughTheResolver()
    {
        var directory = Path.Combine(Path.GetTempPath(), "RPF", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(directory, "View.xaml"),
                $"<UserControl {Declarations} xmlns:x=\"http://schemas.microsoft.com/winfx/2006/xaml\" x:Class=\"Fixture.View\"><f:Host Command=\"f:Commands.Save\"/></UserControl>");
            Compiler.Compile(directory, Path.Combine(directory, "obj"));
            var converter = await File.ReadAllTextAsync(Path.Combine(directory, "obj", "RpfXamlLiteralConverter.g.cs"));

            await Assert.That(converter).Contains("typeof(TValue) == typeof(global::System.Windows.Input.ICommand)");
            await Assert.That(converter).Contains("global::RPF.CompiledCommandResolver.Resolve(text, owner, attribute, file, line, position)");
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>Parses an element of the fixture namespace.</summary>
    /// <param name="attribute">The attribute declaration.</param>
    /// <returns>The element.</returns>
    private static XamlElement Parse(string attribute) => XamlDocument.Parse($"<f:Host {Declarations} {attribute}/>");

    /// <summary>Creates an emitter, with or without the symbols of the project.</summary>
    /// <param name="withSymbols">Whether the project symbols are available.</param>
    /// <returns>The emitter.</returns>
    private static XamlEmitter Emitter(bool withSymbols)
    {
        var compilation = CSharpCompilation.Create(
            "Fixture",
            [CSharpSyntaxTree.ParseText(Model)],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new(OutputKind.DynamicallyLinkedLibrary));
        return new(new XamlSyntax("Fixture.xaml", withSymbols ? new CompiledBindingSemantics(compilation) : null), "Fixture.xaml");
    }
}
