// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies range normalization around custom nonmergeable inline content.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>Rejects interior boundaries while retaining native whole-content normalization.</summary>
    /// <param name="kind">The nonmergeable runtime type.</param>
    /// <param name="nested">Whether formatting encloses the text.</param>
    /// <param name="neighbors">Whether adjacent text already supplies outer insertion positions.</param>
    /// <param name="scenario">The endpoint selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeConstructorsHonorNonmergeableContentEdges(
        [Matrix("LockedSpan", "InheritedLockedSpan", "Hyperlink", "LockedBold")] string kind,
        [Matrix(false, true)] bool nested,
        [Matrix(false, true)] bool neighbors,
        [Matrix("middle", "content", "left", "right", "outer", "same", "directions", "sibling")] string scenario)
    {
        Run run = new("abcd");
        var owner = CreateNonmergeableOwner(kind);
        owner.Inlines.Add(nested ? new Italic(run) : run);
        if (scenario == "sibling")
        {
            owner.Inlines.Add(new Run("tail"));
        }

        Paragraph paragraph = new(owner);
        if (neighbors)
        {
            paragraph.Inlines.InsertBefore(owner, new Run("left"));
            paragraph.Inlines.Add(new Run("right"));
        }

        FlowDocument document = new(paragraph);
        var before = Tree(document);
        var (start, end) = SelectNonmergeableRange(run, owner, scenario);

        if (scenario is "content" or "outer" or "directions")
        {
            var wrapper = new Bold(start, end);
            var content = nested ? "Italic[R(abcd)]" : "R(abcd)";
            var expected = neighbors ? $"D[P[R(left),Bold[{kind}[{content}]],R(right)]]" : $"D[P[Bold[R(),{kind}[{content}]],R()]]";
            await Assert.That(Tree(document)).IsEqualTo(expected);
            await Assert.That(owner.Parent).IsSameReferenceAs(wrapper);
        }
        else
        {
            var failure = await Assert.That(() => new Bold(start, end)).Throws<InvalidOperationException>();
            await Assert.That(failure!.Message).IsEqualTo($"Cannot split '{kind}' element at this position.");
            var expected = neighbors ? before : ExpectedNonmergeableFailure(before, scenario);
            await Assert.That(Tree(document)).IsEqualTo(expected);
        }

        await VerifyOwnership(document);
    }

    /// <summary>Allows a derived class to restore mergeable editing behavior.</summary>
    /// <param name="hyperlink">Whether the overridden base type is Hyperlink.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RangeConstructorsHonorMergeableAttributeOverride(bool hyperlink)
    {
        Run run = new("abcd");
        Span owner = hyperlink ? new MergeableLink() : new MergeableSpan();
        owner.Inlines.Add(run);
        FlowDocument document = new(new Paragraph(owner));
        _ = new Bold(run.ContentStart.GetPositionAtOffset(1)!, run.ContentEnd.GetPositionAtOffset(-1)!);
        var kind = hyperlink ? "MergeableLink" : "MergeableSpan";
        await Assert.That(Tree(document)).IsEqualTo($"D[P[{kind}[R(a),Bold[R(bc)],R(d)]]]");
        await VerifyOwnership(document);
    }

    /// <summary>Rejects semantic Run identities even when their complete content is selected.</summary>
    /// <param name="scenario">The endpoint selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task RangeConstructorsRetainNonmergeableRunGuard(
        [Matrix("middle", "content", "outer", "directions")] string scenario)
    {
        LockedRun run = new() { Text = "abcd" };
        Span owner = new(run);
        FlowDocument document = new(new Paragraph(owner));
        var (start, end) = scenario == "outer" ? (run.ElementStart, run.ElementEnd) : SelectNonmergeableRange(run, owner, scenario);
        var failure = await Assert.That(() => new Bold(start, end)).Throws<InvalidOperationException>();
        await Assert.That(failure!.Message).IsEqualTo("Cannot split 'LockedRun' element at this position.");
        await Assert.That(Tree(document)).IsEqualTo("D[P[Span[R(abcd)]]]");
        await VerifyOwnership(document);
    }

    /// <summary>Retains the derived class when formatting requires splitting its shell.</summary>
    /// <param name="hyperlink">Whether the shell derives from Hyperlink.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RangeConstructorsRetainCustomSplitShellType(bool hyperlink)
    {
        Run run = new("abcd");
        Span owner = hyperlink ? new MergeableLink() : new MergeableSpan();
        owner.Inlines.Add(run);
        Paragraph paragraph = new(new Run("left"));
        paragraph.Inlines.Add(owner);
        paragraph.Inlines.Add(new Run("right"));
        FlowDocument document = new(paragraph);
        _ = new Bold(run.ContentStart, run.ContentStart.GetPositionAtOffset(MiddleOffset)!);
        var kind = hyperlink ? "MergeableLink" : "MergeableSpan";
        await Assert.That(Tree(document)).IsEqualTo($"D[P[R(left),Bold[{kind}[R(ab)]],{kind}[R(cd)],R(right)]]");
        await VerifyOwnership(document);
    }

    /// <summary>Invokes the runtime Run constructor for each split text shell.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeConstructorsRetainCustomRunType()
    {
        MergeableRun run = new() { Text = "abcd" };
        Paragraph paragraph = new(run);
        FlowDocument document = new(paragraph);
        var wrapper = new Bold(run.ContentStart.GetPositionAtOffset(1)!, run.ContentEnd.GetPositionAtOffset(-1)!);
        await Assert.That(wrapper.Inlines[0].GetType()).IsEqualTo(typeof(MergeableRun));
        await Assert.That(paragraph.Inlines[^1].GetType()).IsEqualTo(typeof(MergeableRun));
        await Assert.That(Tree(document)).IsEqualTo("D[P[R(a),Bold[R(bc)],R(d)]]");
        await VerifyOwnership(document);
    }

    /// <summary>Creates the selected semantic formatting type.</summary>
    /// <param name="kind">The runtime type selector.</param>
    /// <returns>The formatting owner.</returns>
    private static Span CreateNonmergeableOwner(string kind) => kind switch
    {
        "Hyperlink" => new Hyperlink(),
        "InheritedLockedSpan" => new InheritedLockedSpan(),
        "LockedBold" => new LockedBold(),
        _ => new LockedSpan(),
    };

    /// <summary>Selects native nonmergeable range boundaries.</summary>
    /// <param name="run">The retained text.</param>
    /// <param name="owner">The custom formatting owner.</param>
    /// <param name="scenario">The boundary selector.</param>
    /// <returns>The selected positions.</returns>
    private static (TextPointer Start, TextPointer End) SelectNonmergeableRange(Run run, Span owner, string scenario) => scenario switch
    {
        "middle" => (run.ContentStart.GetPositionAtOffset(1)!, run.ContentEnd.GetPositionAtOffset(-1)!),
        "left" => (run.ContentStart, run.ContentEnd.GetPositionAtOffset(-1)!),
        "right" => (run.ContentStart.GetPositionAtOffset(1)!, run.ContentEnd),
        "same" => (run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(1)!),
        "outer" => (owner.ElementStart, owner.ElementEnd),
        "directions" => (run.ContentStart.GetPositionAtOffset(0, LogicalDirection.Forward)!, run.ContentEnd.GetPositionAtOffset(0, LogicalDirection.Backward)!),
        _ => (run.ContentStart, run.ContentEnd),
    };

    /// <summary>Retains implicit runs published before native split validation.</summary>
    /// <param name="before">The original structure.</param>
    /// <param name="scenario">The boundary selector.</param>
    /// <returns>The expected structure after rejection.</returns>
    private static string ExpectedNonmergeableFailure(string before, string scenario) => scenario switch
    {
        "left" or "sibling" => before.Replace("D[P[", "D[P[R(),", StringComparison.Ordinal),
        "right" => $"{before[..^MiddleOffset]},R()]]",
        _ => before,
    };

    /// <summary>Declares a custom inline identity that cannot be split.</summary>
    [TextElementEditingBehavior(IsMergeable = false)]
    private class LockedSpan : Span;

    /// <summary>Inherits its parent's editing behavior.</summary>
    private sealed class InheritedLockedSpan : LockedSpan;

    /// <summary>Overrides inherited nonmergeable behavior.</summary>
    [TextElementEditingBehavior(IsMergeable = true)]
    private sealed class MergeableSpan : LockedSpan;

    /// <summary>Restores mergeable editing for a semantic base class.</summary>
    [TextElementEditingBehavior(IsMergeable = true)]
    private sealed class MergeableLink : Hyperlink;

    /// <summary>Declares a semantic formatting subclass.</summary>
    [TextElementEditingBehavior(IsMergeable = false)]
    private sealed class LockedBold : Bold;

    /// <summary>Declares a semantic Run identity.</summary>
    [TextElementEditingBehavior(IsMergeable = false)]
    private sealed class LockedRun : Run;

    /// <summary>Provides a custom text shell with the default mergeable behavior.</summary>
    private sealed class MergeableRun : Run;
}
