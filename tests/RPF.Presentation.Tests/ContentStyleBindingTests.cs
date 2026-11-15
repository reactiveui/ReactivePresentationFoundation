// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Data;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the bindings of the setters of the style of a content element write back and resolve their source from the content element.</summary>
public sealed class ContentStyleBindingTests
{
    /// <summary>The name of the source element.</summary>
    private const string SourceName = "src";

    /// <summary>A text typed into a run.</summary>
    private const string Typed = "typed";

    /// <summary>A tag.</summary>
    private const string Tag = "tag";

    /// <summary>A text.</summary>
    private const string First = "first";

    /// <summary>Verifies a two-way binding writes a value the content element gives itself back to the source, and the source drives the element.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayBindingWritesTheSource()
    {
        var source = new SelectableItem { Name = First };
        var paragraph = new Paragraph { DataContext = source, Style = CreateTagStyle(new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay }) };
        var shown = paragraph.Tag;

        paragraph.SetCurrentValue(FrameworkContentElement.TagProperty, Typed);
        var written = source.Name;
        source.Name = "from source";
        var followed = paragraph.Tag;

        await Assert.That((shown, written, followed)).IsEqualTo((First, Typed, "from source"));
    }

    /// <summary>Verifies a one-way binding, a binding that is updated explicitly, and a local value do not write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OneWayExplicitAndLocalValuesDoNotWrite()
    {
        var oneWaySource = new SelectableItem { Name = First };
        var oneWay = new Paragraph { DataContext = oneWaySource, Style = CreateTagStyle(new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.OneWay }) };
        var explicitSource = new SelectableItem { Name = First };
        var explicitBinding = new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        var updatedExplicitly = new Paragraph { DataContext = explicitSource, Style = CreateTagStyle(explicitBinding) };
        var localSource = new SelectableItem { Name = First };
        var local = new Paragraph { DataContext = localSource, Style = CreateTagStyle(new Binding(nameof(SelectableItem.Name)) { Mode = BindingMode.TwoWay }) };

        oneWay.SetCurrentValue(FrameworkContentElement.TagProperty, Typed);
        updatedExplicitly.SetCurrentValue(FrameworkContentElement.TagProperty, Typed);
        local.Tag = Typed;

        await Assert.That((oneWaySource.Name, explicitSource.Name, localSource.Name)).IsEqualTo((First, First, First));
    }

    /// <summary>Verifies a MultiBinding writes each part of the value to its source through its converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MultiBindingWritesEachSource()
    {
        var source = new NamePair { First = "Alan", Last = "Turing" };
        var multi = new MultiBinding { Mode = BindingMode.TwoWay, Converter = new Joiner() };
        multi.Bindings.Add(new Binding(nameof(NamePair.First)));
        multi.Bindings.Add(new Binding(nameof(NamePair.Last)));
        var paragraph = new Paragraph { DataContext = source, Style = CreateTagStyle(multi) };
        var shown = paragraph.Tag;

        paragraph.SetCurrentValue(FrameworkContentElement.TagProperty, "Ada Lovelace");

        await Assert.That(shown).IsEqualTo("Alan Turing");
        await Assert.That((source.First, source.Last)).IsEqualTo(("Ada", "Lovelace"));
    }

    /// <summary>Verifies a RelativeSource Self binding has the content element itself as its source and follows it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceSelfIsTheContentElement()
    {
        var run = new Run { Style = CreateStyle(new Binding(nameof(FrameworkContentElement.Tag)) { RelativeSource = RelativeSource.Self }) };
        var before = run.Text;

        run.Tag = Tag;
        var shown = run.Text;
        run.Tag = "changed";

        await Assert.That((before, shown, run.Text)).IsEqualTo((string.Empty, Tag, "changed"));
    }

    /// <summary>Verifies a RelativeSource FindAncestor binding finds the ancestor of the content element in its logical tree, also after it moves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceFindAncestorFindsTheLogicalAncestor()
    {
        var binding = new Binding(nameof(FrameworkContentElement.Tag)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Paragraph), 1) };
        var run = new Run { Style = CreateStyle(binding) };
        var first = new Paragraph { Tag = First };
        var second = new Paragraph { Tag = "second" };
        var detached = run.Text;

        first.Inlines.Add(run);
        var inFirst = run.Text;
        first.Tag = "first changed";
        var changed = run.Text;
        _ = first.Inlines.Remove(run);
        second.Inlines.Add(run);
        var inSecond = run.Text;

        await Assert.That((detached, inFirst, changed, inSecond)).IsEqualTo((string.Empty, First, "first changed", "second"));
    }

    /// <summary>Verifies a RelativeSource FindAncestor binding finds an element above the document, through the content elements between.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelativeSourceFindAncestorReachesTheElementAboveTheDocument()
    {
        var binding = new Binding(nameof(FrameworkElement.Tag)) { RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(RichTextBox), 1) };
        var run = new Run { Style = CreateStyle(binding) };
        var document = new FlowDocument(new Paragraph(new Span(run)));
        var editor = new RichTextBox { Tag = "editor" };
        var before = run.Text;

        editor.Document = document;

        await Assert.That((before, run.Text)).IsEqualTo((string.Empty, "editor"));
    }

    /// <summary>Verifies an ElementName binding finds the named element in the name scope above the content element, once the content element has its place in the tree.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementNameFindsTheNamedElement()
    {
        var run = new Run { Style = CreateStyle(new Binding(nameof(FrameworkElement.Tag)) { ElementName = SourceName }) };
        var paragraph = new Paragraph();
        var editor = new RichTextBox { Document = new(paragraph) };
        var root = new StackPanel();
        var scope = new NameScope();
        NameScope.SetNameScope(root, scope);
        var named = new Border { Tag = "named" };
        scope.RegisterName(SourceName, named);
        var before = run.Text;

        _ = root.Children.Add(editor);
        var unresolved = run.Text;
        paragraph.Inlines.Add(run);
        var found = run.Text;
        named.Tag = "named changed";

        await Assert.That((before, unresolved, found, run.Text)).IsEqualTo((string.Empty, string.Empty, "named", "named changed"));
    }

    /// <summary>Creates a style for a run that sets its text through a binding.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(BindingBase binding)
    {
        var style = new Style(typeof(Run));
        style.Setters.Add(new Setter(Run.TextProperty, binding));
        return style;
    }

    /// <summary>Creates a style for a paragraph that sets its tag through a binding.</summary>
    /// <param name="binding">The binding.</param>
    /// <returns>The style.</returns>
    private static Style CreateTagStyle(BindingBase binding)
    {
        var style = new Style(typeof(Paragraph));
        style.Setters.Add(new Setter(FrameworkContentElement.TagProperty, binding));
        return style;
    }

    /// <summary>Joins two names with a space and splits a full name at the space.</summary>
    private sealed class Joiner : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) => $"{values[0]} {values[1]}";

        /// <inheritdoc/>
        public object?[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) => [.. ((string?)value ?? string.Empty).Split(' ')];
    }
}
