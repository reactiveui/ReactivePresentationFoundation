// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks ownership and callback ordering while implicit wrappers are added.</summary>
public sealed partial class TextBlockImplicitCollectionTests
{
    /// <summary>Creates the same wrappers under a document span and propagates document ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DocumentInlineOwnersUseTheSameImplicitAdditionDispatch()
    {
        var span = new Span();
        var paragraph = new Paragraph(span);
        var document = new FlowDocument(paragraph);
        IList list = span.Inlines;
        var child = new Border();

        await Assert.That(list.Add("text")).IsEqualTo(0);
        await Assert.That(list.Add(child)).IsEqualTo(1);

        var run = (Run)list[0]!;
        var container = (InlineUIContainer)list[1]!;
        await Assert.That(run.Text).IsEqualTo("text");
        await Assert.That(run.Parent).IsEqualTo(span);
        await Assert.That(container.Parent).IsEqualTo(span);
        await Assert.That(container.Child).IsEqualTo(child);
        await Assert.That(child.Parent).IsEqualTo(container);
        await Assert.That(paragraph.Parent).IsEqualTo(document);
    }

    /// <summary>Leaves the inserted empty container when an existing owner rejects its proposed child.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOwnedChildFailsAfterTheEmptyContainerIsInserted()
    {
        var target = new TextBlock();
        IList list = target.Inlines;
        var child = new Border();
        var foreign = new Border { Child = child };

        await Assert.That(() => list.Add(child)).Throws<InvalidOperationException>();

        await Assert.That(list.Count).IsEqualTo(1);
        var container = (InlineUIContainer)list[0]!;
        await Assert.That(container.Parent).IsEqualTo(target);
        await Assert.That(container.Child).IsNull();
        await Assert.That(child.Parent).IsEqualTo(foreign);
        await Assert.That(foreign.Child).IsEqualTo(child);
    }

    /// <summary>Calculates the wrapper's index before assigning a child that reenters the collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task ChildAttachmentReentryDoesNotRecalculateTheAlreadyReturnedInsertionIndex()
    {
        var context = new object();
        var target = new TextBlock { DataContext = context };
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        IList list = target.Inlines;
        var child = new Border();
        var prefix = new Run("prefix");
        InlineUIContainer? observedContainer = null;
        child.DataContextChanged += (_, _) =>
        {
            if (child.Parent is not InlineUIContainer container)
            {
                return;
            }

            observedContainer = container;
            list.Insert(0, prefix);
        };

        var index = list.Add(child);

        await Assert.That(index).IsEqualTo(0);
        await Assert.That(list.Count).IsEqualTo(PairCount);
        await Assert.That(list[0]).IsEqualTo(prefix);
        await Assert.That(list[1]).IsEqualTo(observedContainer);
        await Assert.That(observedContainer!.Parent).IsEqualTo(target);
        await Assert.That(observedContainer.Child).IsEqualTo(child);
        await Assert.That(target.Text).IsEqualTo("prefix ");
    }

    /// <summary>Calculates an actual inline's index after its insertion publishes ownership callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task DirectInlineAttachmentReentryReturnsItsCurrentIndex()
    {
        var target = new TextBlock { DataContext = new() };
        using var textService = LayoutTestServices.ActivateInlineProjection(target);
        IList list = target.Inlines;
        var added = new Run("added");
        var prefix = new Run("prefix");
        added.DataContextChanged += (_, _) =>
        {
            if (!ReferenceEquals(added.Parent, target))
            {
                return;
            }

            list.Insert(0, prefix);
        };

        var index = list.Add(added);

        await Assert.That(index).IsEqualTo(1);
        await Assert.That(list.Count).IsEqualTo(PairCount);
        await Assert.That(list[0]).IsEqualTo(prefix);
        await Assert.That(list[1]).IsEqualTo(added);
        await Assert.That(target.Text).IsEqualTo("prefixadded");
    }
}
