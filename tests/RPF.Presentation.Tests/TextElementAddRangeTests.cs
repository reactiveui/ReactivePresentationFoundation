// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks the native nongeneric text-element range contract.</summary>
public sealed class TextElementAddRangeTests
{
    /// <summary>The expected size of the accepted range.</summary>
    private const int TwoItems = 2;

    /// <summary>A value that is not a document element.</summary>
    private const int ForeignValue = 42;

    /// <summary>Accepts a nongeneric range and exposes the native overload.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AddsNongenericRange()
    {
        var method = typeof(TextElementCollection<Inline>).GetMethod(nameof(TextElementCollection<>.AddRange), [typeof(IEnumerable)]);
        await Assert.That(method).IsNotNull();
        Run first = new("first");
        Run second = new("second");
        IEnumerable range = new object[] { first, second };
        Paragraph paragraph = new();
        paragraph.Inlines.AddRange(range);
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(TwoItems);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(first);
        await Assert.That(paragraph.Inlines.LastInline).IsSameReferenceAs(second);
    }

    /// <summary>Retains the accepted prefix when a range contains a null or foreign element.</summary>
    /// <param name="foreign">Whether the invalid element is a non-null foreign value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RejectsInvalidEntryAfterCommittingPrefix(bool foreign)
    {
        Run first = new("first");
        Run last = new("last");
        IEnumerable range = new object?[] { first, foreign ? ForeignValue : null, last };
        Paragraph paragraph = new();
        var failure = await Assert.That(() => paragraph.Inlines.AddRange(range)).Throws<ArgumentException>();
        await Assert.That(failure!.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(failure.ParamName).IsEqualTo("value");
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(1);
        await Assert.That(paragraph.Inlines.FirstInline).IsSameReferenceAs(first);
        await Assert.That(last.Parent).IsNull();
    }

    /// <summary>Rejects a null range or an enumerable without an enumerator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidatesRangeAndEnumerator()
    {
        Paragraph paragraph = new();
        var missing = await Assert.That(() => paragraph.Inlines.AddRange((IEnumerable)null!)).Throws<ArgumentNullException>();
        var noEnumerator = await Assert.That(() => paragraph.Inlines.AddRange(new MissingEnumerator())).Throws<ArgumentException>();
        await Assert.That(missing!.ParamName).IsEqualTo("range");
        await Assert.That(noEnumerator!.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(noEnumerator.ParamName).IsEqualTo("range");
        await Assert.That(paragraph.Inlines.Count).IsEqualTo(0);
    }

    /// <summary>Represents an invalid enumerable that returns no enumerator.</summary>
    private sealed class MissingEnumerator : IEnumerable
    {
        /// <inheritdoc/>
        public IEnumerator GetEnumerator() => null!;
    }
}
