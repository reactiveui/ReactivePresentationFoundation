// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks implicit inline additions through the nongeneric collection interface.</summary>
public sealed partial class TextBlockImplicitCollectionTests
{
    /// <summary>The number of children after the second insertion.</summary>
    private const int PairCount = 2;

    /// <summary>The text in the initial run.</summary>
    private const string InitialText = "first";

    /// <summary>The text appended through an implicit run.</summary>
    private const string TailText = "tail";

    /// <summary>The canonical parameter used by nongeneric mutation guards.</summary>
    private const string ValueParameterName = "value";

    /// <summary>Appends actual inlines, text and UI elements through runtime interface dispatch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task NonGenericAddAcceptsInlinesAndCreatesImplicitWrappers()
    {
        var target = new TextBlock();
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        IList list = target.Inlines;
        var run = new Run(InitialText);
        var lineBreak = new LineBreak();
        var span = new Span();
        var child = new Border();
        object[] values = [run, lineBreak, span, TailText, string.Empty, child];
        for (var index = 0; index < values.Length; index++)
        {
            await Assert.That(list.Add(values[index])).IsEqualTo(index);
            await Assert.That(target.Inlines[index].Parent).IsEqualTo(target);
        }

        await Assert.That(list[0]).IsEqualTo(run);
        await Assert.That(list[1]).IsEqualTo(lineBreak);
        await Assert.That(list[Array.IndexOf(values, span)]).IsEqualTo(span);
        var appendedText = (Run)list[Array.IndexOf(values, TailText)]!;
        var emptyText = (Run)list[Array.IndexOf(values, string.Empty)]!;
        await Assert.That(appendedText.Text).IsEqualTo(TailText);
        await Assert.That(emptyText.Text).IsEqualTo(string.Empty);
        var container = (InlineUIContainer)target.Inlines.LastInline!;
        await Assert.That(container.Child).IsEqualTo(child);
        await Assert.That(child.Parent).IsEqualTo(container);
        await Assert.That(target.Text).IsEqualTo($"{InitialText}{Environment.NewLine}{TailText} ");
    }

    /// <summary>Preserves canonical null parameter names for each addition entry point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullAdditionsFailBeforeInsertingAWrappingElement()
    {
        var target = new TextBlock();
        IList list = target.Inlines;
        var untyped = await Assert.That(() => list.Add(null)).Throws<ArgumentNullException>();
        var text = await Assert.That(() => target.Inlines.Add((string)null!)).Throws<ArgumentNullException>();
        var child = await Assert.That(() => target.Inlines.Add((UIElement)null!)).Throws<ArgumentNullException>();

        await Assert.That(untyped!.ParamName).IsEqualTo(ValueParameterName);
        await Assert.That(text!.ParamName).IsEqualTo("text");
        await Assert.That(child!.ParamName).IsEqualTo("uiElement");
        await Assert.That(target.Inlines.Count).IsEqualTo(0);
    }

    /// <summary>Rejects non-inline document elements and arbitrary objects without mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnsupportedAdditionsReportTheValueParameter()
    {
        var target = new TextBlock(new Run("kept"));
        IList list = target.Inlines;
        foreach (var value in new object[] { new object(), new Paragraph(), new FlowDocument(), new[] { "text" }, 0 })
        {
            var failure = await Assert.That(() => list.Add(value)).Throws<ArgumentException>();
            await Assert.That(failure!.ParamName).IsEqualTo(ValueParameterName);
        }

        await Assert.That(list.Count).IsEqualTo(1);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(((Run)list[0]!).Text).IsEqualTo("kept");
    }

    /// <summary>Routes other document collections through the same typed addition hook.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseCollectionInterfaceAddsOnlyItsDocumentElementType()
    {
        var document = new FlowDocument();
        IList list = document.Blocks;
        var paragraph = new Paragraph();
        await Assert.That(list.Add(paragraph)).IsEqualTo(0);
        await Assert.That(paragraph.Parent).IsEqualTo(document);
        var missing = await Assert.That(() => list.Add(null)).Throws<ArgumentNullException>();
        var invalid = await Assert.That(() => list.Add(new Run())).Throws<ArgumentException>();
        await Assert.That(missing!.ParamName).IsEqualTo(ValueParameterName);
        await Assert.That(invalid!.ParamName).IsEqualTo(ValueParameterName);
        await Assert.That(list.Count).IsEqualTo(1);
    }

    /// <summary>Limits implicit wrapping to Add and retains ordinary interface mutation behavior.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InsertAndIndexerRequireInlineValuesAndRetainOwnership()
    {
        var first = new Run(InitialText);
        var target = new TextBlock(first);
        IList list = target.Inlines;
        foreach (var candidate in new object[] { "text", new Border() })
        {
            var insert = await Assert.That(() => list.Insert(0, candidate)).Throws<ArgumentException>();
            var replace = await Assert.That(() => list[0] = candidate).Throws<ArgumentException>();
            await Assert.That(insert!.ParamName).IsEqualTo(ValueParameterName);
            await Assert.That(replace!.ParamName).IsEqualTo(ValueParameterName);
        }

        var inserted = new Run("inserted");
        list.Insert(0, inserted);
        await Assert.That(list.Count).IsEqualTo(PairCount);
        await Assert.That(list.Contains(inserted)).IsTrue();
        await Assert.That(list.IndexOf(first)).IsEqualTo(1);
        var replacement = new Run("replacement");
        list[0] = replacement;
        await Assert.That(inserted.Parent).IsNull();
        await Assert.That(replacement.Parent).IsEqualTo(target);
        list.Remove(first);
        await Assert.That(first.Parent).IsNull();
        await Assert.That(list[0]).IsEqualTo(replacement);
        list.Clear();
        await Assert.That(replacement.Parent).IsNull();
        await Assert.That(list.Count).IsEqualTo(0);
    }
}
