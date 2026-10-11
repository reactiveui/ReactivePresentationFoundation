// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks implicit inline containers created for embedded UI elements.</summary>
public sealed class TextBlockImplicitInlineTests
{
    /// <summary>The inline count after appending one embedded child.</summary>
    private const int SingleInlineCount = 1;

    /// <summary>Appends a logically owned child while leaving the layout island unmaterialized.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingChildCreatesAndOwnsAnImplicitInlineContainer()
    {
        var target = new TextBlock();
        var child = new Border();

        target.Inlines.Add(child);

        var container = target.Inlines.FirstInline;
        await Assert.That(container).IsTypeOf<InlineUIContainer>();
        await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(target.Inlines.LastInline).IsEqualTo(container);
        await Assert.That(((InlineUIContainer)container!).Child).IsEqualTo(child);
        await Assert.That(LogicalTreeHelper.GetParent(child)).IsEqualTo(container);
        await Assert.That(target.IsAncestorOf(child)).IsFalse();
        await Assert.That(child.VisualParent).IsNull();
    }

    /// <summary>Rejects null before the collection receives an implicit inline container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingNullChildFailsBeforeChangingTheCollection()
    {
        var target = new TextBlock();

        await Assert.That(() => target.Inlines.Add((UIElement)null!)).Throws<ArgumentNullException>();
        await Assert.That(target.Inlines.Count).IsEqualTo(0);
        await Assert.That(target.Inlines.FirstInline).IsNull();
        await Assert.That(target.Inlines.LastInline).IsNull();
    }

    /// <summary>Preserves the foreign owner after insertion of the empty implicit container fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOwnedChildLeavesTheInsertedEmptyContainerAndKeepsItsOwner()
    {
        var target = new TextBlock();
        var child = new Border();
        var foreignOwner = new Border { Child = child };

        await Assert.That(() => target.Inlines.Add(child)).Throws<InvalidOperationException>();

        var insertedContainer = target.Inlines.FirstInline;
        await Assert.That(target.Inlines.Count).IsEqualTo(SingleInlineCount);
        await Assert.That(insertedContainer).IsTypeOf<InlineUIContainer>();
        await Assert.That(target.Inlines.LastInline).IsEqualTo(insertedContainer);
        await Assert.That(((InlineUIContainer)insertedContainer!).Child).IsNull();
        await Assert.That(insertedContainer!.Parent).IsEqualTo(target);
        await Assert.That(child.Parent).IsEqualTo(foreignOwner);
        await Assert.That(target.IsAncestorOf(child)).IsFalse();
    }
}
