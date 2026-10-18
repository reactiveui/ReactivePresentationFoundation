// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Xml;

namespace RPF.Sdk.Tests;

/// <summary>Checks assignment identity for the compiler's existing attached Binding targets.</summary>
public sealed class BindingAttachedAssignmentCompilerTests
{
    /// <summary>The diagnostic detail for attribute and property-element collisions.</summary>
    private const string AttributeBindingDuplicateDetail = "cannot be assigned by both";

    /// <summary>The first Binding property element's source line.</summary>
    private const int FirstBindingLineNumber = 2;

    /// <summary>Rejects every supported attached attribute when a Binding writes the same dependency property.</summary>
    /// <param name="property">The supported owner-qualified property.</param>
    /// <param name="value">A valid attribute value.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("Canvas.Left", "1")]
    [Arguments("Canvas.Top", "1")]
    [Arguments("Canvas.Right", "1")]
    [Arguments("Canvas.Bottom", "1")]
    [Arguments("DockPanel.Dock", "Left")]
    [Arguments("Panel.ZIndex", "1")]
    [Arguments("Grid.Row", "1")]
    [Arguments("Grid.Column", "1")]
    [Arguments("Grid.RowSpan", "2")]
    [Arguments("Grid.ColumnSpan", "2")]
    [Arguments("TextSearch.Text", "Search")]
    [Arguments("TextSearch.TextPath", "Name")]
    [Arguments("ScrollViewer.HorizontalScrollBarVisibility", "Auto")]
    [Arguments("ScrollViewer.VerticalScrollBarVisibility", "Auto")]
    [Arguments("ScrollViewer.CanContentScroll", "True")]
    [Arguments("ToolTipService.ToolTip", "Help")]
    [Arguments("ToolTipService.IsEnabled", "False")]
    [Arguments("ToolTipService.ShowOnDisabled", "True")]
    [Arguments("ToolTipService.InitialShowDelay", "1")]
    [Arguments("ToolTipService.ShowDuration", "1")]
    [Arguments("ToolTipService.BetweenShowDelay", "1")]
    [Arguments("ToolTipService.Placement", "Mouse")]
    [Arguments("ToolTipService.PlacementTarget", "{Binding Anchor}")]
    [Arguments("ToolTipService.HorizontalOffset", "1")]
    [Arguments("ToolTipService.VerticalOffset", "1")]
    public async Task AttachedAttributeAndBindingRejectDuplicateWithSourceLocation(string property, string value)
    {
        var root = Parse($"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" {property}="{value}">
              <{property}><Binding Path="Value" /></{property}>
            </Button>
            """);

        await AssertDuplicate(root, "AttachedDuplicate.xaml", AttributeBindingDuplicateDetail);
    }

    /// <summary>Recognizes the verified aliases of existing attached dependency properties.</summary>
    /// <param name="element">The framework element receiving the assignments.</param>
    /// <param name="attribute">The attribute spelling.</param>
    /// <param name="value">A valid attribute value.</param>
    /// <param name="property">The property-element spelling.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("Button", "ToolTip", "Help", "ToolTipService.ToolTip")]
    [Arguments("Button", "ToolTipService.ToolTip", "Help", "Button.ToolTip")]
    [Arguments("ScrollViewer", "HorizontalScrollBarVisibility", "Auto", "ScrollViewer.HorizontalScrollBarVisibility")]
    [Arguments("ScrollViewer", "ScrollViewer.HorizontalScrollBarVisibility", "Auto", "ScrollViewer.HorizontalScrollBarVisibility")]
    [Arguments("ScrollViewer", "VerticalScrollBarVisibility", "Auto", "ScrollViewer.VerticalScrollBarVisibility")]
    [Arguments("ScrollViewer", "ScrollViewer.VerticalScrollBarVisibility", "Auto", "ScrollViewer.VerticalScrollBarVisibility")]
    [Arguments("ScrollViewer", "CanContentScroll", "True", "ScrollViewer.CanContentScroll")]
    [Arguments("ScrollViewer", "ScrollViewer.CanContentScroll", "True", "ScrollViewer.CanContentScroll")]
    public async Task SupportedAliasesRejectDuplicateWithSourceLocation(string element, string attribute, string value, string property)
    {
        var root = Parse($"""
            <{element} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" {attribute}="{value}">
              <{property}><Binding Path="Value" /></{property}>
            </{element}>
            """);

        await AssertDuplicate(root, "AliasDuplicate.xaml", AttributeBindingDuplicateDetail);
    }

    /// <summary>Preserves distinct dependency-property owners even when their property suffixes match.</summary>
    /// <param name="element">The framework element receiving the assignments.</param>
    /// <param name="attribute">The attribute spelling.</param>
    /// <param name="value">A valid attribute value.</param>
    /// <param name="property">The property-element spelling.</param>
    /// <param name="attributeStatement">The expected original attribute assignment.</param>
    /// <param name="bindingTarget">The expected Binding target.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("TextBox", "Text", "Native", "TextSearch.Text", ".Text = \"Native\";", "global::System.Windows.Controls.TextSearch.TextProperty")]
    [Arguments("TextBox", "TextSearch.Text", "Search", "TextBox.Text", "TextSearch.SetText(", "\"Text\"")]
    [Arguments("Button", "IsEnabled", "False", "ToolTipService.IsEnabled", ".IsEnabled = false;", "global::System.Windows.Controls.ToolTipService.IsEnabledProperty")]
    [Arguments("Button", "ToolTipService.IsEnabled", "False", "Button.IsEnabled", "ToolTipService.SetIsEnabled(", "\"IsEnabled\"")]
    [Arguments(
        "TextBox",
        "HorizontalScrollBarVisibility",
        "Auto",
        "ScrollViewer.HorizontalScrollBarVisibility",
        ".HorizontalScrollBarVisibility =",
        "global::System.Windows.Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty")]
    [Arguments(
        "TextBox",
        "ScrollViewer.HorizontalScrollBarVisibility",
        "Auto",
        "TextBox.HorizontalScrollBarVisibility",
        "ScrollViewer.SetHorizontalScrollBarVisibility(",
        "\"HorizontalScrollBarVisibility\"")]
    [Arguments(
        "TextBox",
        "VerticalScrollBarVisibility",
        "Auto",
        "ScrollViewer.VerticalScrollBarVisibility",
        ".VerticalScrollBarVisibility =",
        "global::System.Windows.Controls.ScrollViewer.VerticalScrollBarVisibilityProperty")]
    [Arguments("TextBox", "ScrollViewer.VerticalScrollBarVisibility", "Auto", "TextBox.VerticalScrollBarVisibility", "ScrollViewer.SetVerticalScrollBarVisibility(", "\"VerticalScrollBarVisibility\"")]
    public async Task DistinctOwnersWithSameSuffixRemainIndependent(string element, string attribute, string value, string property, string attributeStatement, string bindingTarget)
    {
        var root = Parse($"""
            <{element} xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" {attribute}="{value}">
              <{property}><Binding Path="Value" /></{property}>
            </{element}>
            """);
        var emitter = new XamlEmitter(new("DistinctOwners.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(attributeStatement);
        await Assert.That(generated).Contains($".SetBinding({bindingTarget},");
    }

    /// <summary>Checks sibling property-element identity without collapsing distinct attached and instance owners.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DistinctOwnerPropertyElementsRemainIndependent()
    {
        var root = Parse("""
            <TextBox xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TextBox.Text><Binding Path="Native" /></TextBox.Text>
              <TextSearch.Text><Binding Path="Search" /></TextSearch.Text>
            </TextBox>
            """);
        var emitter = new XamlEmitter(new("DistinctPropertyOwners.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains(".SetBinding(\"Text\",");
        await Assert.That(generated).Contains(".SetBinding(global::System.Windows.Controls.TextSearch.TextProperty,");
    }

    /// <summary>Rejects both exact and aliased duplicate property elements.</summary>
    /// <param name="first">The first property-element name.</param>
    /// <param name="second">The second property-element name.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments("Grid.Row", "Grid.Row")]
    [Arguments("Button.ToolTip", "ToolTipService.ToolTip")]
    [Arguments("ToolTipService.ToolTip", "Button.ToolTip")]
    public async Task DuplicatePropertyElementsReportSourceLocation(string first, string second)
    {
        var root = Parse($"""
            <Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <{first}><Binding Path="First" /></{first}>
              <{second}><Binding Path="Second" /></{second}>
            </Button>
            """);

        await AssertDuplicate(root, "DuplicateElements.xaml", "can be assigned only once");
    }

    /// <summary>Ignores ordinary object children while checking property-element assignment identity.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OrdinaryChildrenDoNotBecomePropertyAssignments()
    {
        var root = Parse("""
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Button />
              <Grid.Row><Binding Path="Row" /></Grid.Row>
            </Grid>
            """);
        var emitter = new XamlEmitter(new("OrdinaryChild.xaml"));

        _ = emitter.Emit(root, null, false);

        await Assert.That(emitter.Statements.ToString()).Contains(".SetBinding(global::System.Windows.Controls.Grid.RowProperty,");
    }

    /// <summary>Retains ordinary duplicate detection when a CLR namespace names the actual framework type.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task FrameworkClrAliasPreservesToolTipIdentity()
    {
        var root = Parse("""
            <controls:Button xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:controls="clr-namespace:System.Windows.Controls" ToolTip="Help">
              <ToolTipService.ToolTip><Binding Path="Help" /></ToolTipService.ToolTip>
            </controls:Button>
            """);

        await AssertDuplicate(root, "FrameworkClrAlias.xaml", AttributeBindingDuplicateDetail);
    }

    /// <summary>Does not assume that an application property named ToolTip shares the framework attached identity.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task CustomToolTipOwnerRemainsIndependent()
    {
        var root = Parse("""
            <local:BindingToolTipOwner xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:local="clr-namespace:RPF.Sdk.Tests" ToolTipService.ToolTip="Help">
              <local:BindingToolTipOwner.ToolTip><Binding Path="IndependentHelp" /></local:BindingToolTipOwner.ToolTip>
            </local:BindingToolTipOwner>
            """);
        var emitter = new XamlEmitter(new("CustomToolTipOwner.xaml"));

        _ = emitter.Emit(root, null, false);

        var generated = emitter.Statements.ToString();
        await Assert.That(generated).Contains("ToolTipService.SetToolTip(");
        await Assert.That(generated).Contains(".SetBinding(\"ToolTip\",");
        await Assert.That(ReferenceEquals(BindingToolTipOwner.ToolTipProperty, ToolTipService.ToolTipProperty)).IsFalse();
    }

    /// <summary>Confirms the actual framework alias and owner-distinct fields used by these compiler regressions.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task VerifiedFieldIdentitiesMatchNormalizationDomain()
    {
        await Assert.That(ReferenceEquals(FrameworkElement.ToolTipProperty, ToolTipService.ToolTipProperty)).IsTrue();
        await Assert.That(ReferenceEquals(TextBox.TextProperty, TextSearch.TextProperty)).IsFalse();
        await Assert.That(ReferenceEquals(UIElement.IsEnabledProperty, ToolTipService.IsEnabledProperty)).IsFalse();
        await Assert.That(ReferenceEquals(TextBoxBase.HorizontalScrollBarVisibilityProperty, ScrollViewer.HorizontalScrollBarVisibilityProperty)).IsFalse();
        await Assert.That(ReferenceEquals(TextBoxBase.VerticalScrollBarVisibilityProperty, ScrollViewer.VerticalScrollBarVisibilityProperty)).IsFalse();
    }

    /// <summary>Rejects detached property elements before emitting an assignment.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task DetachedBindingPropertyRequiresAnOwner()
    {
        var syntax = new XamlSyntax("DetachedBinding.xaml");
        var emitter = new XamlEmitter(syntax);
        var bindings = new BindingElementEmitter(syntax, emitter);
        var property = Parse("""
            <Button.ToolTip xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <Binding Path="Help" />
            </Button.ToolTip>
            """);
        var failure = await Assert.That(() => bindings.EmitProperty(property, "rpf0", false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(exception.Message).Contains("A binding property element requires an owning element.");
        await Assert.That(emitter.Statements.Length).IsEqualTo(0);
    }

    /// <summary>Checks that a duplicate diagnostic points to the first Binding property element on line two.</summary>
    /// <param name="root">The source-located root element.</param>
    /// <param name="file">The diagnostic source file.</param>
    /// <param name="detail">The expected diagnostic detail.</param>
    /// <returns>The asynchronous assertion task.</returns>
    private static async Task AssertDuplicate(XElement root, string file, string detail)
    {
        var emitter = new XamlEmitter(new(file));
        using var elements = root.Elements().GetEnumerator();
        if (!elements.MoveNext())
        {
            throw new InvalidOperationException("Sequence contains no elements");
        }

        var location = (IXmlLineInfo)elements.Current;

        var failure = await Assert.That(() => emitter.Emit(root, null, false)).Throws<InvalidDataException>();
        var exception = await Assert.That(failure).IsNotNull();
        await Assert.That(location.LineNumber).IsEqualTo(FirstBindingLineNumber);
        await Assert.That(exception.Message).Contains($"{file}({location.LineNumber},{location.LinePosition}): error RPF1001:");
        await Assert.That(exception.Message).Contains(detail);
    }

    /// <summary>Retains XML line information for source diagnostic assertions.</summary>
    /// <param name="source">The source XAML.</param>
    /// <returns>The root element.</returns>
    private static XElement Parse(string source) => XElement.Parse(source, LoadOptions.SetLineInfo);
}
