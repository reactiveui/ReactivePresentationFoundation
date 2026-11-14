// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Sdk.Tests;

/// <summary>Checks canonical MultiBinding object-element lowering and diagnostics.</summary>
public sealed class MultiBindingCompilerTests
{
    /// <summary>Emits a parent delay for coalesced MultiBinding source updates.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementEmitsDelay()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text><MultiBinding Delay="250" Mode="TwoWay" UpdateSourceTrigger="PropertyChanged"><Binding Path="Name" /></MultiBinding></TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("DelayedMultiBinding.xaml"));
        _ = emitter.Emit(root, null, false);
        await Assert.That(emitter.Statements.ToString()).Contains("Delay = 250");
    }

    /// <summary>Rejects delays that cannot be represented by the WPF property.</summary>
    /// <param name="delay">The invalid delay.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("-1")]
    [Arguments("1.5")]
    [Arguments("2147483648")]
    public async Task InvalidDelayReportsDiagnostic(string delay)
    {
        var root = Parse($$"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text><MultiBinding Delay="{{delay}}"><Binding Path="Name" /></MultiBinding></TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("DelayedMultiBinding.xaml"));
        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("non-negative integer");
    }

    /// <summary>Emits ordered direct Binding children, converter resources and scalar options.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementEmitsOrderedChildrenAndConverter()
    {
        var root = Parse("""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBlock.Text>
                <MultiBinding Converter="{StaticResource NameConverter}" ConverterParameter="last-first" ConverterCulture="en-GB" Mode="OneWay">
                  <Binding Path="FirstName" />
                  <Binding Path="LastName" />
                </MultiBinding>
              </TextBlock.Text>
            </TextBlock>
            """);
        var emitter = new XamlEmitter(new("MultiBindingView.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        var first = generated.IndexOf("new global::System.Windows.Data.Binding(\"FirstName\")", StringComparison.Ordinal);
        var last = generated.IndexOf("new global::System.Windows.Data.Binding(\"LastName\")", StringComparison.Ordinal);
        await Assert.That(generated).Contains("new global::System.Windows.Data.MultiBinding()");
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IMultiValueConverter)(");
        await Assert.That(generated).Contains("rpf0.FindResource(resourceKey)");
        await Assert.That(generated).Contains("ConverterParameter = \"last-first\"");
        await Assert.That(generated).Contains("CultureInfo.GetCultureInfo(\"en-GB\")");
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.OneWay");
        await Assert.That(first).IsGreaterThan(-1);
        await Assert.That(last).IsGreaterThan(first);
        await Assert.That(generated).Contains(".Bindings.Add(");
        await Assert.That(generated).Contains(".SetBinding(\"Text\",");
    }

    /// <summary>Emits explicit child collection syntax and format-only aggregation.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ExplicitBindingsPropertyEmitsFormatOnlyAggregate()
    {
        var root = Parse("""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBlock.Text>
                <MultiBinding StringFormat="{}{0} · {1}">
                  <MultiBinding.Bindings>
                    <Binding Path="FirstName" />
                    <Binding Path="LastName" />
                  </MultiBinding.Bindings>
                </MultiBinding>
              </TextBlock.Text>
            </TextBlock>
            """);
        var emitter = new XamlEmitter(new("FormatMultiBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("StringFormat = \"{0} \\u00B7 {1}\"");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"FirstName\")");
        await Assert.That(generated).Contains("new global::System.Windows.Data.Binding(\"LastName\")");
    }

    /// <summary>Emits editable aggregate direction and the complete parent trigger contract.</summary>
    /// <param name="trigger">The requested source-update trigger.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("PropertyChanged")]
    [Arguments("LostFocus")]
    [Arguments("Explicit")]
    public async Task TwoWayAggregateEmitsParentUpdateTrigger(string trigger)
    {
        var root = Parse($$"""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text>
                <MultiBinding Converter="{StaticResource NameConverter}" Mode="TwoWay" UpdateSourceTrigger="{{trigger}}">
                  <Binding Path="FirstName" />
                  <Binding Path="LastName" />
                </MultiBinding>
              </TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("EditableMultiBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.TwoWay");
        await Assert.That(generated).Contains($"UpdateSourceTrigger = global::System.Windows.Data.UpdateSourceTrigger.{trigger}");
    }

    /// <summary>Emits OneWayToSource for the parent and an individual child.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OneWayToSourceEmitsForParentAndChild()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text>
                <MultiBinding Converter="{StaticResource NameConverter}" Mode="OneWayToSource" UpdateSourceTrigger="PropertyChanged">
                  <Binding Path="FirstName" Mode="OneWayToSource" />
                </MultiBinding>
              </TextBox.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("SourceOnlyMultiBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Mode = global::System.Windows.Data.BindingMode.OneWayToSource");
        await Assert.That(generated).Contains("UpdateSourceTrigger = global::System.Windows.Data.UpdateSourceTrigger.PropertyChanged");
    }

    /// <summary>Parenthesizes converter lookups that use lexical resource fallback expressions.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task LexicalConverterLookupPreservesCastPrecedence()
    {
        var root = Parse("""
            <UserControl xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                         xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                         xmlns:local="clr-namespace:MultiBindingFixture">
              <UserControl.Resources><local:NameConverter x:Key="NameConverter" /></UserControl.Resources>
              <TextBlock>
                <TextBlock.Text>
                  <MultiBinding Converter="{StaticResource NameConverter}"><Binding Path="Name" /></MultiBinding>
                </TextBlock.Text>
              </TextBlock>
            </UserControl>
            """);
        var emitter = new XamlEmitter(new("LexicalMultiBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IMultiValueConverter)(");
        await Assert.That(generated).Contains(".Resources.TryGetValue(resourceKey");
    }

    /// <summary>Emits keyed MultiBinding resources using the owning dictionary lookup.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ResourceMultiBindingUsesDictionaryLookup()
    {
        var root = Parse("""
            <Window xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                    xmlns:local="clr-namespace:MultiBindingFixture">
              <Window.Resources>
                <local:NameConverter x:Key="NameConverter" />
                <MultiBinding x:Key="FullName" Converter="{StaticResource NameConverter}">
                  <Binding Path="FirstName" />
                  <Binding Path="LastName" />
                </MultiBinding>
              </Window.Resources>
            </Window>
            """);
        var emitter = new XamlEmitter(new("MultiBindingResources.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("Converter = (global::System.Windows.Data.IMultiValueConverter)(rpf0.Resources[\"NameConverter\"])");
        await Assert.That(generated).Contains("[\"FullName\"] =");
    }

    /// <summary>Preserves attached dependency-property identity for composite targets.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PropertyElementPreservesAttachedPropertyOwner()
    {
        var root = Parse("""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Grid.Row>
                <MultiBinding StringFormat="{0}"><Binding Path="Row" /></MultiBinding>
              </Grid.Row>
            </Button>
            """);
        var emitter = new XamlEmitter(new("AttachedMultiBinding.xaml"));

        _ = emitter.Emit(root, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains("SetBinding(global::System.Windows.Controls.Grid.RowProperty");
    }

    /// <summary>Rejects malformed composite trees with source-located diagnostics.</summary>
    /// <param name="body">The MultiBinding child content.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("<Button />", "accepts only Binding children")]
    [Arguments("<Binding Path=\"A\" /><MultiBinding.Bindings><Binding Path=\"B\" /></MultiBinding.Bindings>", "cannot mix direct")]
    [Arguments("non-whitespace<Binding Path=\"A\" />", "cannot contain direct text")]
    public async Task InvalidTreesReportSourceDiagnostics(string body, string detail)
    {
        var root = Parse($$"""
            <TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBlock.Text><MultiBinding StringFormat="{0}">{{body}}</MultiBinding></TextBlock.Text>
            </TextBlock>
            """);
        var emitter = new XamlEmitter(new("InvalidMultiBinding.xaml"));

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("InvalidMultiBinding.xaml(");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Parses source text while retaining line information for diagnostics.</summary>
    /// <param name="source">The XAML source.</param>
    /// <returns>The root element.</returns>
    private static XamlElement Parse(string source) => XamlDocument.Parse(source);
}
