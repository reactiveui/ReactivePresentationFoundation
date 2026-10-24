// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Supplies connected native-oracle range fixtures.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>The interior end of a four-character run.</summary>
    private const int InteriorEnd = 3;

    /// <summary>The middle boundary of a four-character run.</summary>
    private const int MiddleOffset = 2;

    /// <summary>Creates two paragraphs with independently retained inline identities.</summary>
    /// <returns>The connected document fixture.</returns>
    private static Fixture CreateFixture()
    {
        Run run = new("abcd");
        Bold inner = new(run);
        Paragraph paragraph = new(inner);
        Run tail = new("efgh");
        paragraph.Inlines.Add(tail);
        Paragraph second = new(new Run("ijkl"));
        FlowDocument document = new(paragraph);
        document.Blocks.Add(second);
        return new(document, paragraph, second, run, tail, inner);
    }

    /// <summary>Creates a valid native-oracle range.</summary>
    /// <param name="fixture">The connected content.</param>
    /// <param name="scenario">The native range selector.</param>
    /// <returns>The two selected positions.</returns>
    private static (TextPointer Start, TextPointer End) SelectRange(Fixture fixture, string scenario)
    {
        if (scenario == "empty-doc")
        {
            fixture.Document.Blocks.Clear();
            return (fixture.Document.ContentStart, fixture.Document.ContentEnd);
        }

        if (scenario == "link")
        {
            fixture.Paragraph.Inlines.Clear();
            fixture.Inner.Inlines.Clear();
            fixture.Paragraph.Inlines.Add(new Hyperlink(fixture.Run));
        }

        var run = fixture.Run;
        return scenario switch
        {
            "middle" => (run.ContentStart.GetPositionAtOffset(1)!, run.ContentStart.GetPositionAtOffset(InteriorEnd)!),
            "empty" => (run.ContentStart.GetPositionAtOffset(MiddleOffset)!, run.ContentStart.GetPositionAtOffset(MiddleOffset)!),
            "edges" => (fixture.Inner.ElementStart, fixture.Inner.ElementEnd),
            "nested" => (run.ContentStart.GetPositionAtOffset(1)!, fixture.Tail.ContentStart.GetPositionAtOffset(MiddleOffset)!),
            _ => (run.ContentStart, run.ContentEnd),
        };
    }

    /// <summary>Creates invalid ranges that distinguish argument validation order.</summary>
    /// <param name="fixture">The connected content.</param>
    /// <param name="scenario">The invalid range selector.</param>
    /// <returns>The invalid position pair.</returns>
    private static (TextPointer? Start, TextPointer? End) SelectInvalidRange(Fixture fixture, string scenario) => scenario switch
    {
        "nulls" => (null, null),
        "null-end" => (fixture.Run.ContentStart, null),
        "different" => (fixture.Run.ContentStart, new FlowDocument(new Paragraph(new Run("x"))).ContentEnd),
        "reverse" => (fixture.Run.ContentEnd, fixture.Run.ContentStart),
        "cross" => (fixture.Run.ContentStart, fixture.Second.ContentEnd),
        _ => (fixture.Document.ContentStart, fixture.Document.ContentEnd),
    };

    /// <summary>Formats the actual connected structure without flattening it.</summary>
    /// <param name="element">The tree root.</param>
    /// <returns>The compact structure.</returns>
    private static string Tree(TextElement element) => element switch
    {
        FlowDocument document => $"D[{JoinChildren(document.Blocks)}]",
        Paragraph paragraph => $"P[{JoinChildren(paragraph.Inlines)}]",
        Run run => $"R({run.Text})",
        Span span => $"{span.GetType().Name}[{JoinChildren(span.Inlines)}]",
        _ => element.GetType().Name,
    };

    /// <summary>Formats a collection of connected children.</summary>
    /// <param name="children">The children.</param>
    /// <returns>The separated child structures.</returns>
    private static string JoinChildren(IEnumerable<TextElement> children)
    {
        List<string> parts = [];
        foreach (var child in children)
        {
            parts.Add(Tree(child));
        }

        return string.Join(",", parts);
    }

    /// <summary>Checks every child's published logical owner.</summary>
    /// <param name="element">The owning element.</param>
    /// <returns>The asynchronous ownership assertions.</returns>
    private static async Task VerifyOwnership(TextElement element)
    {
        IEnumerable<TextElement> children = element switch
        {
            FlowDocument document => document.Blocks,
            Paragraph paragraph => paragraph.Inlines,
            Span span => span.Inlines,
            _ => [],
        };
        foreach (var child in children)
        {
            await Assert.That(child.Parent).IsSameReferenceAs(element);
            await VerifyOwnership(child);
        }
    }

    /// <summary>The connected identities retained while a range is normalized and wrapped.</summary>
    /// <param name="Document">The document.</param>
    /// <param name="Paragraph">The original paragraph.</param>
    /// <param name="Second">The other paragraph.</param>
    /// <param name="Run">The original text.</param>
    /// <param name="Tail">The following text.</param>
    /// <param name="Inner">The original formatting element.</param>
    private sealed record Fixture(FlowDocument Document, Paragraph Paragraph, Paragraph Second, Run Run, Run Tail, Bold Inner);
}
