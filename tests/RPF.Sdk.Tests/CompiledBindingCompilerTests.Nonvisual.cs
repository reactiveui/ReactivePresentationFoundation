// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace RPF.Sdk.Tests;

/// <summary>Executes generated nonvisual bindings in an independently compiled consumer process.</summary>
public sealed partial class CompiledBindingCompilerTests
{
    /// <summary>Checks generated content, brushes, resource options and independent template instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonvisualGeneratedConsumerExecutesContextSourceResourcesAndTemplates()
    {
        const string content = """
            <UserControl.Resources>
              <vm:Model q:Key="Other" Name="resource" />
              <vm:ColorConverter q:Key="ColorConverter" />
              <SolidColorBrush q:Key="ResourceBrush" Color="{q:Bind Accent, Source={StaticResource Other}}" />
              <DataTemplate q:Key="ContextCard" q:DataType="vm:Model">
                <Border><Border.Background><SolidColorBrush Color="{q:Bind Accent}" /></Border.Background></Border>
              </DataTemplate>
              <DataTemplate q:Key="ResourceCard" q:DataType="vm:Model">
                <Border><Border.Background><SolidColorBrush Color="{q:Bind Accent, Source={StaticResource Other}, Converter={StaticResource ColorConverter}}" /></Border.Background></Border>
              </DataTemplate>
              <DataTemplate q:Key="RunCard" q:DataType="vm:Model">
                <TextBlock><Run Text="{q:Bind Name, Source={StaticResource Other}, Converter={StaticResource ColorConverter}}" /></TextBlock>
              </DataTemplate>
            </UserControl.Resources>
            <StackPanel>
              <TextBlock><Run q:Name="TextBlockRun" Text="{q:Bind Name}" /></TextBlock>
              <TextBlock><TextBlock.Inlines><Run q:Name="ExplicitRun" Text="{q:Bind Name}" /></TextBlock.Inlines></TextBlock>
              <RichTextBox><FlowDocument><Paragraph>
                <Run q:Name="ContextRun" Text="{q:Bind Name}" />
                <Run q:Name="SourceRun" Text="{q:Bind Name, Source={StaticResource Other}}" />
                <Run q:Name="NullRun" Text="{q:Bind Name, Source={q:Null}, FallbackValue=no-source}" />
              </Paragraph></FlowDocument></RichTextBox>
              <Border q:Name="InlineBorder"><Border.Background><SolidColorBrush Color="{q:Bind Accent}" /></Border.Background></Border>
            </StackPanel>
            """;
        var source = NonvisualConsumerSource.Replace("\"__REFERENCE_DIRECTORY__\"", JsonSerializer.Serialize(AppContext.BaseDirectory), StringComparison.Ordinal);
        using var fixture = new Fixture(content, source);
        var generated = fixture.Compile();
        await Assert.That(generated).Contains("global::System.Windows.Data.BindingOperations.SetBinding(");
        await Assert.That(generated).Contains("global::System.Windows.Documents.Run.TextProperty");
        await Assert.That(generated).Contains("global::System.Windows.Media.SolidColorBrush.ColorProperty");
        var compilation = CSharpCompilation.Create(
            $"NonvisualCompiledBindingExecution{Guid.NewGuid():N}",
            [CSharpSyntaxTree.ParseText(source), CSharpSyntaxTree.ParseText(generated)],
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
}
