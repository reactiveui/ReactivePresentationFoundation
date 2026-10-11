// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Checks typed compiler diagnostics and executes emitted bindings against portable controls.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>Checks fresh templates, inherited scopes, null guards and ordinary binding preservation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypedDelegatesCompileAndExecuteWithMetadataDefaults()
    {
        const string content = """
            <UserControl.Resources>
              <vm:Model q:Key="Other" />
              <vm:FormattingConverter q:Key="Format" />
              <DataTemplate q:Key="Card" q:DataType="vm:Model">
                <TextBlock Text="{q:Bind People[0].City, FallbackValue=empty}" />
              </DataTemplate>
            </UserControl.Resources>
            <StackPanel>
              <TextBlock q:Name="StaticSource" Text="{q:Bind Name, Source={StaticResource Other}}" />
              <TextBlock q:Name="NullSource" Text="{q:Bind Name, Source={q:Null}, FallbackValue=no-source}" />
              <vm:Badge q:Name="Custom" Caption="{q:Bind Name}" />
              <TextBlock q:Name="GridRow" Grid.Row="{q:Bind Values[0]}" />
              <TextBlock q:Name="Attached" vm:Attached.Label="{q:Bind Name}" />
              <TextBlock q:Name="DependencySource" Text="{q:Bind Title}" />
              <TextBlock q:Name="Converted" Text="{q:Bind Name, Converter={StaticResource Format}, ConverterParameter=suffix, ConverterCulture=fr-FR, StringFormat={}value:{0}}" />
              <TextBox q:Name="Edit" Text="{q:Bind Name}" />
              <TextBlock q:Name="Display" Text="{q:Bind Name}" />
              <TextBlock q:Name="ReadOnly" Text="{q:Bind DisplayName}" />
              <TextBlock q:Name="Nested" Text="{q:Bind Address.City, FallbackValue=missing}" />
              <TextBlock q:Name="Legacy" Text="{Binding Name}" />
              <TextBox q:Name="IndexEdit" Text="{q:Bind Values[1], UpdateSourceTrigger=PropertyChanged}" />
              <TextBlock q:Name="MissingKey" Text="{q:Bind Map['absent'].City, FallbackValue=unknown}" />
              <TextBlock q:Name="NullLeaf" Text="{q:Bind Address, TargetNullValue=no-address}" />
              <TextBlock q:Name="Indexed" Text="{q:Bind People[0].City, FallbackValue=empty}" />
              <TextBlock q:Name="Keyed" Text="{q:Bind Map['active'].City}" />
            </StackPanel>
            """;
        using var fixture = new Fixture(content);
        var generated = fixture.Compile();
        await Assert.That(generated).Contains("static (source, value)");
        await Assert.That(generated).Contains("return false;");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"Name\")");
        await Assert.That(generated).Contains("#line");
        var compilation = CSharpCompilation.Create(
            $"CompiledBindingExecution{Guid.NewGuid():N}",
            [CSharpSyntaxTree.ParseText(Fixture.CodeBehind), CSharpSyntaxTree.ParseText(generated)],
            fixture.References,
            new(OutputKind.ConsoleApplication, nullableContextOptions: NullableContextOptions.Enable));
        await using (var output = File.Create(fixture.AssemblyPath))
        {
            var result = compilation.Emit(output);
            await Assert.That(result.Success).IsTrue().Because(string.Join(Environment.NewLine, result.Diagnostics));
        }

        var execution = await fixture.ExecuteAsync();
        await Assert.That(execution.ExitCode).IsEqualTo(0).Because(execution.Output);
    }

    /// <summary>Reports unsupported or invalid paths at their XAML source location.</summary>
    /// <param name="markup">The binding markup.</param>
    /// <param name="diagnostic">The expected diagnostic fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("{q:Bind Missing}", "Unknown or inaccessible")]
    [Arguments("{q:Bind Dynamic}", "cannot use dynamic")]
    [Arguments("{q:Bind Name, Mode=Bad}", "Unsupported x:Bind Mode")]
    [Arguments("{q:Bind Name, Mode=OneWay, Mode=TwoWay}", "duplicate")]
    [Arguments("{q:Bind DisplayName, Mode=TwoWay}", "read-only")]
    [Arguments("{q:Bind Name, ElementName=anything}", "Unsupported x:Bind option")]
    [Arguments("{q:Bind Address[0]}", "indexer")]
    [Arguments("{q:Bind People[Name]}", "constant integer/string indexers")]
    public async Task InvalidCompiledMarkupReportsSource(string markup, string diagnostic)
    {
        using var fixture = new Fixture($"<TextBlock Text=\"{markup}\" />");
        var failure = await Assert.That(() => fixture.Compile()).Throws<InvalidDataException>();
        await Assert.That(failure!.Message).Contains(diagnostic);
        await Assert.That(failure.Message).Contains("View.xaml(");
    }

    /// <summary>Generates a real nonvisual dependency-property attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonvisualTargetEmitsBindingOperationsAttachment()
    {
        using var fixture = new Fixture("<Run Text=\"{q:Bind Name}\" />");
        var generated = fixture.Compile();
        await Assert.That(generated).Contains("global::System.Windows.Data.BindingOperations.SetBinding(");
        await Assert.That(generated).Contains("global::System.Windows.Documents.Run.TextProperty");
    }

    /// <summary>Requires an independent source declaration on each template.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TemplateScopesRequireTheirOwnDataType()
    {
        const string missing = """
            <UserControl.Resources>
              <DataTemplate q:Key="Item"><TextBlock Text="{q:Bind Name}" /></DataTemplate>
            </UserControl.Resources>
            """;
        using var fixture = new Fixture(missing);
        var failure = await Assert.That(() => fixture.Compile()).Throws<InvalidDataException>();
        await Assert.That(failure!.Message).Contains("templates require their own declaration");
        const string scoped = """
            <UserControl.Resources>
              <DataTemplate q:Key="Item" q:DataType="{q:Type vm:Model}"><TextBlock Text="{q:Bind Name}" /></DataTemplate>
            </UserControl.Resources>
            """;
        using var valid = new Fixture(scoped);
        await Assert.That(valid.Compile()).Contains("SetTemplateBinding");
    }
}
