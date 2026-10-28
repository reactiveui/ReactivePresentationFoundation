// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks document child constructors against their WPF null and ownership contracts.</summary>
[NotInParallel]
public sealed class TextBlockDocumentConstructorTests
{
    /// <summary>The child run text retained through construction.</summary>
    private const string ChildText = "child";

    /// <summary>Null inline children create empty owners while retaining each constructor's formatting.</summary>
    /// <param name="ownerType">The exact span type to construct.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    public async Task NullInlineChildCreatesEmptyFormattedOwner(Type ownerType)
    {
        var owner = CreateInlineOwner(ownerType, null);
        await Assert.That(owner.GetType()).IsEqualTo(ownerType);
        await Assert.That(owner.Parent).IsNull();
        await Assert.That(owner.Inlines.Count).IsEqualTo(0);
        await Assert.That(owner.Inlines).IsNotSameReferenceAs(owner.Inlines);
        await Assert.That(owner.FontWeight).IsEqualTo(ownerType == typeof(Bold) ? FontWeights.Bold : FontWeights.Normal);
        await Assert.That(owner.FontStyle).IsEqualTo(ownerType == typeof(Italic) ? FontStyles.Italic : FontStyles.Normal);
        if (ownerType == typeof(Underline))
        {
            await Assert.That(owner.TextDecorations).IsNotNull();
            await Assert.That(owner.TextDecorations!.Count).IsEqualTo(1);
            await Assert.That(owner.TextDecorations[0].Location).IsEqualTo(TextDecorationLocation.Underline);
        }
        else
        {
            await Assert.That(owner.TextDecorations).IsNotNull();
            await Assert.That(owner.TextDecorations!.Count).IsEqualTo(0);
        }
    }

    /// <summary>A nonnull child retains its identity, adopts its new parent and stays ordered with later additions.</summary>
    /// <param name="ownerType">The exact span type to construct.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(typeof(Span))]
    [Arguments(typeof(Bold))]
    [Arguments(typeof(Italic))]
    [Arguments(typeof(Underline))]
    public async Task InlineChildRetainsIdentityOwnershipAndCollectionOrder(Type ownerType)
    {
        const int FinalCount = 3;
        var child = new Run(ChildText);
        var owner = CreateInlineOwner(ownerType, child);
        await Assert.That(owner.Inlines.Count).IsEqualTo(1);
        await Assert.That(owner.Inlines[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(child.Text).IsEqualTo(ChildText);

        var prefix = new Run("prefix");
        var suffix = new Run("suffix");
        owner.Inlines.Add(suffix);
        owner.Inlines.Insert(0, prefix);
        await Assert.That(owner.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(owner.Inlines[0]).IsSameReferenceAs(prefix);
        await Assert.That(owner.Inlines[1]).IsSameReferenceAs(child);
        await Assert.That(owner.Inlines[2]).IsSameReferenceAs(suffix);
        await Assert.That(prefix.Parent).IsSameReferenceAs(owner);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(suffix.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Section rejects a null block using its public constructor parameter name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SectionRejectsNullBlockWithConstructorParameterName()
    {
        var failure = await Assert.That(static () => new Section(null)).Throws<ArgumentNullException>();
        await Assert.That(failure!.ParamName).IsEqualTo("block");
    }

    /// <summary>Section retains the provided block and the block's descendants before later additions.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task SectionChildRetainsIdentityOwnershipAndCollectionOrder()
    {
        const int FinalCount = 2;
        var run = new Run(ChildText);
        var child = new Paragraph(run);
        var owner = new Section(child);
        await Assert.That(owner.Blocks.Count).IsEqualTo(1);
        await Assert.That(owner.Blocks[0]).IsSameReferenceAs(child);
        await Assert.That(child.Parent).IsSameReferenceAs(owner);
        await Assert.That(child.Inlines[0]).IsSameReferenceAs(run);
        await Assert.That(run.Parent).IsSameReferenceAs(child);

        var suffix = new Paragraph(new Run("suffix"));
        owner.Blocks.Add(suffix);
        await Assert.That(owner.Blocks.Count).IsEqualTo(FinalCount);
        await Assert.That(owner.Blocks[0]).IsSameReferenceAs(child);
        await Assert.That(owner.Blocks[1]).IsSameReferenceAs(suffix);
        await Assert.That(suffix.Parent).IsSameReferenceAs(owner);
    }

    /// <summary>Calls each public inline constructor directly, including nullable source consumers.</summary>
    /// <param name="ownerType">The exact owner type.</param>
    /// <param name="child">The nullable child accepted by all four span constructors.</param>
    /// <returns>The constructed span.</returns>
    private static Span CreateInlineOwner(Type ownerType, Inline? child) => ownerType switch
    {
        var type when type == typeof(Span) => new Span(child),
        var type when type == typeof(Bold) => new Bold(child),
        var type when type == typeof(Italic) => new Italic(child),
        var type when type == typeof(Underline) => new Underline(child),
        _ => throw new ArgumentOutOfRangeException(nameof(ownerType)),
    };
}
