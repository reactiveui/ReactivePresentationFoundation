// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks ordered priority-binding lowering and source diagnostics.</summary>
public sealed class PriorityBindingCompilerTests
{
    /// <summary>Emits direct or explicit ordered children and inherited parent policies.</summary>
    /// <param name="explicitCollection">Whether to spell the Bindings property explicitly.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OrderedChildrenPreserveParentPolicies(bool explicitCollection)
    {
        const string children = "<Binding Path=\"Preferred\" /><Binding Path=\"Backup\" />";
        var body = explicitCollection ? $"<PriorityBinding.Bindings>{children}</PriorityBinding.Bindings>" : children;
        var generated = Emit($$"""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBlock.Text><PriorityBinding FallbackValue="missing" TargetNullValue="{x:Null}"
                  StringFormat="{}{0}!" BindingGroupName="editing">{{body}}</PriorityBinding></TextBlock.Text>
            </TextBlock>
            """);
        await Assert.That(generated).Contains("new global::System.Windows.Data.PriorityBinding()");
        await Assert.That(generated).Contains("FallbackValue = \"missing\"");
        await Assert.That(generated).Contains("TargetNullValue = null");
        await Assert.That(generated).Contains("StringFormat = \"{0}!\"");
        await Assert.That(generated).Contains("BindingGroupName = \"editing\"");
        await Assert.That(generated.IndexOf("Binding(\"Backup\")", StringComparison.Ordinal))
            .IsGreaterThan(generated.IndexOf("Binding(\"Preferred\")", StringComparison.Ordinal));
        await Assert.That(generated).Contains(".Bindings.Add(");
        await Assert.That(generated).Contains(".SetBinding(\"Text\",");
    }

    /// <summary>Preserves dictionary resource lookup for parent policies and child sources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyedResourcePreservesDictionaryLookup()
    {
        var generated = Emit("""
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <Window.Resources>
                <x:String x:Key="Backup">backup</x:String>
                <PriorityBinding x:Key="Choice" FallbackValue="{StaticResource Backup}">
                  <Binding Source="{StaticResource Backup}" />
                </PriorityBinding>
              </Window.Resources>
            </Window>
            """);
        await Assert.That(generated).Contains("FallbackValue = rpf0.Resources[\"Backup\"]");
        await Assert.That(generated).Contains("Source = rpf0.Resources[\"Backup\"]");
        await Assert.That(generated).Contains("[\"Choice\"] =");
    }

    /// <summary>Uses lexical fallback lookup expressions within child and parent policies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PropertyPreservesLexicalLookupAndAttachedOwner()
    {
        var generated = Emit("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
              <UserControl.Resources><x:String x:Key="Backup">3</x:String></UserControl.Resources>
              <Button><Grid.Row><PriorityBinding FallbackValue="{StaticResource Backup}">
                <Binding Path="Row" />
              </PriorityBinding></Grid.Row></Button>
            </UserControl>
            """);
        await Assert.That(generated).Contains(".Resources.TryGetValue(resourceKey");
        await Assert.That(generated).Contains("SetBinding(global::System.Windows.Controls.Grid.RowProperty");
    }

    /// <summary>Rejects unsupported collections, namespaces, text and policy options.</summary>
    /// <param name="binding">The invalid object markup.</param>
    /// <param name="detail">The expected diagnostic fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("<PriorityBinding Delay=\"1\" />", "Unsupported PriorityBinding option 'Delay'")]
    [Arguments("<PriorityBinding Mode=\"OneWay\" />", "Unsupported PriorityBinding option 'Mode'")]
    [Arguments("<PriorityBinding p:FallbackValue=\"x\" />", "attributes must be unqualified")]
    [Arguments("<PriorityBinding>text</PriorityBinding>", "cannot contain direct text")]
    [Arguments("<PriorityBinding><MultiBinding /></PriorityBinding>", "accepts only Binding children")]
    [Arguments("<PriorityBinding><PriorityBinding /></PriorityBinding>", "accepts only Binding children")]
    [Arguments("<PriorityBinding><p:Binding /></PriorityBinding>", "accepts only Binding children")]
    [Arguments("<PriorityBinding><Binding /><PriorityBinding.Bindings /></PriorityBinding>", "cannot mix direct")]
    [Arguments("<PriorityBinding><PriorityBinding.Bindings /><PriorityBinding.Bindings /></PriorityBinding>", "accepts only Binding children")]
    [Arguments("<PriorityBinding><PriorityBinding.Bindings Path=\"x\" /></PriorityBinding>", "cannot contain attributes")]
    [Arguments("<PriorityBinding><PriorityBinding.Bindings>text</PriorityBinding.Bindings></PriorityBinding>", "cannot contain text")]
    [Arguments("<PriorityBinding FallbackValue=\"{StaticResource {x:Type Button}}\" />", "requires a string resource key")]
    public async Task InvalidObjectsReportSourceLocation(string binding, string detail)
    {
        var source = $$"""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:p="urn:foreign">
              <TextBlock.Text>{{binding}}</TextBlock.Text>
            </TextBlock>
            """;
        var failure = await Assert.That(() => Emit(source)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("PriorityView.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Rejects duplicate assignments and multiple object values.</summary>
    /// <param name="attributes">The target attributes.</param>
    /// <param name="properties">The target property elements.</param>
    /// <param name="detail">The expected diagnostic fragment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("Text=\"literal\"", "<TextBlock.Text><PriorityBinding /></TextBlock.Text>", "both an attribute and a property element")]
    [Arguments("", "<TextBlock.Text><PriorityBinding /><Binding /></TextBlock.Text>", "exactly one PriorityBinding child")]
    [Arguments("", "<TextBlock.Text><PriorityBinding /></TextBlock.Text><TextBlock.Text><PriorityBinding /></TextBlock.Text>", "assigned only once")]
    public async Task DuplicateAssignmentsFail(string attributes, string properties, string detail)
    {
        var failure = await Assert.That(() => Emit($$"""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" {{attributes}}>{{properties}}</TextBlock>
            """)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Emits one source with retained diagnostic locations.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The generated statements.</returns>
    private static string Emit(string source)
    {
        var emitter = new XamlEmitter(new("PriorityView.xaml"));
        _ = emitter.Emit(XamlDocument.Parse(source), null, false);
        return emitter.Statements.ToString();
    }
}
