// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks hosted line-break insertion against native WPF.</summary>
[NotInParallel]
public sealed class TextBlockHostLineBreakParityTests
{
    /// <summary>The input symbol offset column.</summary>
    private const int OffsetColumn = 1;

    /// <summary>The input pointer gravity column.</summary>
    private const int GravityColumn = 2;

    /// <summary>The expected physical graph column.</summary>
    private const int GraphColumn = 3;

    /// <summary>The expected range projection column.</summary>
    private const int RangeColumn = 4;

    /// <summary>The live pointer offsets and final symbol length column.</summary>
    private const int PositionsColumn = 5;

    /// <summary>The original inline identity and parent column.</summary>
    private const int ParentsColumn = 6;

    /// <summary>Native WPF expectations for all 120 hosted line-break insertions.</summary>
    /// <remarks>Columns are layout, symbol offset, forward gravity, graph, escaped range, live offsets, and original identities.</remarks>
    private const string NativeCases = """
        empty~0~false~LineBreak~\r\n~0,2,2,2~
        empty~0~true~LineBreak~\r\n~0,2,2,2~
        run~0~false~LineBreak|Run(abc)~abc~0,2,3,7~Run:1:abc:TextBlock
        run~1~false~Run()|LineBreak|Run(abc)~\r\nabc~5,5,5,9~Run:2:abc:TextBlock
        run~2~false~Run(a)|LineBreak|Run(bc)~a\r\nbc~2,6,6,9~Run:0:a:TextBlock
        run~3~false~Run(ab)|LineBreak|Run(c)~ab\r\nc~3,7,7,9~Run:0:ab:TextBlock
        run~4~false~Run(abc)|LineBreak|Run()~abc\r\n~4,4,8,9~Run:0:abc:TextBlock
        run~5~false~Run(abc)|LineBreak~abc~5,7,4,7~Run:0:abc:TextBlock
        run~0~true~LineBreak|Run(abc)~abc~0,2,3,7~Run:1:abc:TextBlock
        run~1~true~Run()|LineBreak|Run(abc)~\r\nabc~5,5,5,9~Run:2:abc:TextBlock
        run~2~true~Run(a)|LineBreak|Run(bc)~a\r\nbc~2,6,6,9~Run:0:a:TextBlock
        run~3~true~Run(ab)|LineBreak|Run(c)~ab\r\nc~3,7,7,9~Run:0:ab:TextBlock
        run~4~true~Run(abc)|LineBreak|Run()~abc\r\n~4,4,8,9~Run:0:abc:TextBlock
        run~5~true~Run(abc)|LineBreak~abc~5,7,4,7~Run:0:abc:TextBlock
        explicit~0~false~LineBreak|Run(abc)~abc~0,2,3,7~Run:1:abc:TextBlock
        explicit~1~false~Run()|LineBreak|Run(abc)~\r\nabc~5,5,5,9~Run:2:abc:TextBlock
        explicit~2~false~Run(a)|LineBreak|Run(bc)~a\r\nbc~2,6,6,9~Run:0:a:TextBlock
        explicit~3~false~Run(ab)|LineBreak|Run(c)~ab\r\nc~3,7,7,9~Run:0:ab:TextBlock
        explicit~4~false~Run(abc)|LineBreak|Run()~abc\r\n~4,4,8,9~Run:0:abc:TextBlock
        explicit~5~false~Run(abc)|LineBreak~abc~5,7,4,7~Run:0:abc:TextBlock
        explicit~0~true~LineBreak|Run(abc)~abc~0,2,3,7~Run:1:abc:TextBlock
        explicit~1~true~Run()|LineBreak|Run(abc)~\r\nabc~5,5,5,9~Run:2:abc:TextBlock
        explicit~2~true~Run(a)|LineBreak|Run(bc)~a\r\nbc~2,6,6,9~Run:0:a:TextBlock
        explicit~3~true~Run(ab)|LineBreak|Run(c)~ab\r\nc~3,7,7,9~Run:0:ab:TextBlock
        explicit~4~true~Run(abc)|LineBreak|Run()~abc\r\n~4,4,8,9~Run:0:abc:TextBlock
        explicit~5~true~Run(abc)|LineBreak~abc~5,7,4,7~Run:0:abc:TextBlock
        empty-run~0~false~LineBreak|Run()~~0,2,3,4~Run:1::TextBlock
        empty-run~1~false~Run()|LineBreak|Run()~\r\n~1,1,5,6~Run:0::TextBlock
        empty-run~2~false~Run()|LineBreak~~2,4,1,4~Run:0::TextBlock
        empty-run~0~true~LineBreak|Run()~~0,2,3,4~Run:1::TextBlock
        empty-run~1~true~Run()|LineBreak|Run()~\r\n~1,1,5,6~Run:0::TextBlock
        empty-run~2~true~Run()|LineBreak~~2,4,1,4~Run:0::TextBlock
        span~0~false~LineBreak|Span(Run(abc))~abc~0,2,4,9~Span:1::TextBlock|Run:2:abc:Span
        span~1~false~Span(LineBreak|Run(abc))~\r\nabc~1,3,4,9~Span:0::TextBlock|Run:2:abc:Span
        span~2~false~Span(Run()|LineBreak|Run(abc))~\r\nabc~6,6,6,11~Span:0::TextBlock|Run:3:abc:Span
        span~3~false~Span(Run(a)|LineBreak|Run(bc))~a\r\nbc~3,7,7,11~Span:0::TextBlock|Run:1:a:Span
        span~4~false~Span(Run(ab)|LineBreak|Run(c))~ab\r\nc~4,8,8,11~Span:0::TextBlock|Run:1:ab:Span
        span~5~false~Span(Run(abc)|LineBreak|Run())~abc\r\n~5,5,9,11~Span:0::TextBlock|Run:1:abc:Span
        span~6~false~Span(Run(abc)|LineBreak)~abc\r\n~6,8,8,9~Span:0::TextBlock|Run:1:abc:Span
        span~7~false~Span(Run(abc))|LineBreak~abc~7,9,7,9~Span:0::TextBlock|Run:1:abc:Span
        span~0~true~LineBreak|Span(Run(abc))~abc~0,2,4,9~Span:1::TextBlock|Run:2:abc:Span
        span~1~true~Span(LineBreak|Run(abc))~\r\nabc~1,3,4,9~Span:0::TextBlock|Run:2:abc:Span
        span~2~true~Span(Run()|LineBreak|Run(abc))~\r\nabc~6,6,6,11~Span:0::TextBlock|Run:3:abc:Span
        span~3~true~Span(Run(a)|LineBreak|Run(bc))~a\r\nbc~3,7,7,11~Span:0::TextBlock|Run:1:a:Span
        span~4~true~Span(Run(ab)|LineBreak|Run(c))~ab\r\nc~4,8,8,11~Span:0::TextBlock|Run:1:ab:Span
        span~5~true~Span(Run(abc)|LineBreak|Run())~abc\r\n~5,5,9,11~Span:0::TextBlock|Run:1:abc:Span
        span~6~true~Span(Run(abc)|LineBreak)~abc\r\n~6,8,8,9~Span:0::TextBlock|Run:1:abc:Span
        span~7~true~Span(Run(abc))|LineBreak~abc~7,9,7,9~Span:0::TextBlock|Run:1:abc:Span
        empty-span~0~false~LineBreak|Span()~~0,2,3,4~Span:1::TextBlock
        empty-span~1~false~Span(LineBreak)~\r\n~1,3,3,4~Span:0::TextBlock
        empty-span~2~false~Span()|LineBreak~~2,4,2,4~Span:0::TextBlock
        empty-span~0~true~LineBreak|Span()~~0,2,3,4~Span:1::TextBlock
        empty-span~1~true~Span(LineBreak)~\r\n~1,3,3,4~Span:0::TextBlock
        empty-span~2~true~Span()|LineBreak~~2,4,2,4~Span:0::TextBlock
        break~0~false~LineBreak|LineBreak~~0,2,2,4~LineBreak:1::TextBlock
        break~1~false~Run()|LineBreak|Run()|LineBreak~\r\n~7,7,5,8~LineBreak:3::TextBlock
        break~2~false~LineBreak|LineBreak~~2,4,2,4~LineBreak:0::TextBlock
        break~0~true~LineBreak|LineBreak~~0,2,2,4~LineBreak:1::TextBlock
        break~1~true~Run()|LineBreak|Run()|LineBreak~\r\n~7,7,5,8~LineBreak:3::TextBlock
        break~2~true~LineBreak|LineBreak~~2,4,2,4~LineBreak:0::TextBlock
        breaks~0~false~LineBreak|LineBreak|LineBreak~\r\n~0,2,2,6~LineBreak:1::TextBlock|LineBreak:2::TextBlock
        breaks~1~false~LineBreak|Run()|LineBreak|Run()|LineBreak~\r\n~1,1,7,10~LineBreak:0::TextBlock|LineBreak:4::TextBlock
        breaks~2~false~LineBreak|LineBreak|LineBreak~\r\n~2,4,4,6~LineBreak:0::TextBlock|LineBreak:2::TextBlock
        breaks~3~false~LineBreak|Run()|LineBreak|Run()|LineBreak~\r\n~9,9,7,10~LineBreak:0::TextBlock|LineBreak:4::TextBlock
        breaks~4~false~LineBreak|LineBreak|LineBreak~\r\n~4,6,4,6~LineBreak:0::TextBlock|LineBreak:1::TextBlock
        breaks~0~true~LineBreak|LineBreak|LineBreak~\r\n~0,2,2,6~LineBreak:1::TextBlock|LineBreak:2::TextBlock
        breaks~1~true~LineBreak|Run()|LineBreak|Run()|LineBreak~\r\n~1,1,7,10~LineBreak:0::TextBlock|LineBreak:4::TextBlock
        breaks~2~true~LineBreak|LineBreak|LineBreak~\r\n~2,4,4,6~LineBreak:0::TextBlock|LineBreak:2::TextBlock
        breaks~3~true~LineBreak|Run()|LineBreak|Run()|LineBreak~\r\n~9,9,7,10~LineBreak:0::TextBlock|LineBreak:4::TextBlock
        breaks~4~true~LineBreak|LineBreak|LineBreak~\r\n~4,6,4,6~LineBreak:0::TextBlock|LineBreak:1::TextBlock
        mixed~0~false~LineBreak|Run(abc)|LineBreak|Run(d)~abc\r\nd~0,2,3,12~Run:1:abc:TextBlock|LineBreak:2::TextBlock|Run:3:d:TextBlock
        mixed~1~false~Run()|LineBreak|Run(abc)|LineBreak|Run(d)~\r\nabc\r\nd~5,5,5,14~Run:2:abc:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~2~false~Run(a)|LineBreak|Run(bc)|LineBreak|Run(d)~a\r\nbc\r\nd~2,6,6,14~Run:0:a:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~3~false~Run(ab)|LineBreak|Run(c)|LineBreak|Run(d)~ab\r\nc\r\nd~3,7,7,14~Run:0:ab:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~4~false~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~4,4,8,14~Run:0:abc:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~5~false~Run(abc)|LineBreak|LineBreak|Run(d)~abc\r\n\r\nd~5,7,7,12~Run:0:abc:TextBlock|LineBreak:2::TextBlock|Run:3:d:TextBlock
        mixed~6~false~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~10,10,8,14~Run:0:abc:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~7~false~Run(abc)|LineBreak|LineBreak|Run(d)~abc\r\n\r\nd~7,9,10,12~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:3:d:TextBlock
        mixed~8~false~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~12,12,12,14~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:4:d:TextBlock
        mixed~9~false~Run(abc)|LineBreak|Run(d)|LineBreak|Run()~abc\r\nd\r\n~9,9,13,14~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:2:d:TextBlock
        mixed~10~false~Run(abc)|LineBreak|Run(d)|LineBreak~abc\r\nd~10,12,9,12~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:2:d:TextBlock
        mixed~0~true~LineBreak|Run(abc)|LineBreak|Run(d)~abc\r\nd~0,2,3,12~Run:1:abc:TextBlock|LineBreak:2::TextBlock|Run:3:d:TextBlock
        mixed~1~true~Run()|LineBreak|Run(abc)|LineBreak|Run(d)~\r\nabc\r\nd~5,5,5,14~Run:2:abc:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~2~true~Run(a)|LineBreak|Run(bc)|LineBreak|Run(d)~a\r\nbc\r\nd~2,6,6,14~Run:0:a:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~3~true~Run(ab)|LineBreak|Run(c)|LineBreak|Run(d)~ab\r\nc\r\nd~3,7,7,14~Run:0:ab:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~4~true~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~4,4,8,14~Run:0:abc:TextBlock|LineBreak:3::TextBlock|Run:4:d:TextBlock
        mixed~5~true~Run(abc)|LineBreak|LineBreak|Run(d)~abc\r\n\r\nd~5,7,7,12~Run:0:abc:TextBlock|LineBreak:2::TextBlock|Run:3:d:TextBlock
        mixed~6~true~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~6,6,12,14~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:4:d:TextBlock
        mixed~7~true~Run(abc)|LineBreak|LineBreak|Run(d)~abc\r\n\r\nd~7,9,10,12~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:3:d:TextBlock
        mixed~8~true~Run(abc)|LineBreak|Run()|LineBreak|Run(d)~abc\r\n\r\nd~12,12,12,14~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:4:d:TextBlock
        mixed~9~true~Run(abc)|LineBreak|Run(d)|LineBreak|Run()~abc\r\nd\r\n~9,9,13,14~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:2:d:TextBlock
        mixed~10~true~Run(abc)|LineBreak|Run(d)|LineBreak~abc\r\nd~10,12,9,12~Run:0:abc:TextBlock|LineBreak:1::TextBlock|Run:2:d:TextBlock
        nested-breaks~0~false~LineBreak|Span(LineBreak|LineBreak)~\r\n\r\n~0,2,3,8~Span:1::TextBlock|LineBreak:2::Span|LineBreak:3::Span
        nested-breaks~1~false~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~1,3,3,8~Span:0::TextBlock|LineBreak:2::Span|LineBreak:3::Span
        nested-breaks~2~false~Span(Run()|LineBreak|Run()|LineBreak|LineBreak)~\r\n\r\n\r\n~8,8,6,12~Span:0::TextBlock|LineBreak:4::Span|LineBreak:5::Span
        nested-breaks~3~false~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~3,5,5,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:3::Span
        nested-breaks~4~false~Span(LineBreak|Run()|LineBreak|Run()|LineBreak)~\r\n\r\n\r\n~10,10,8,12~Span:0::TextBlock|LineBreak:1::Span|LineBreak:5::Span
        nested-breaks~5~false~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~5,7,7,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:2::Span
        nested-breaks~6~false~Span(LineBreak|LineBreak)|LineBreak~\r\n\r\n~6,8,6,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:2::Span
        nested-breaks~0~true~LineBreak|Span(LineBreak|LineBreak)~\r\n\r\n~0,2,3,8~Span:1::TextBlock|LineBreak:2::Span|LineBreak:3::Span
        nested-breaks~1~true~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~1,3,3,8~Span:0::TextBlock|LineBreak:2::Span|LineBreak:3::Span
        nested-breaks~2~true~Span(LineBreak|Run()|LineBreak|Run()|LineBreak)~\r\n\r\n\r\n~2,2,8,12~Span:0::TextBlock|LineBreak:1::Span|LineBreak:5::Span
        nested-breaks~3~true~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~3,5,5,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:3::Span
        nested-breaks~4~true~Span(LineBreak|LineBreak|Run()|LineBreak|Run())~\r\n\r\n\r\n~4,4,10,12~Span:0::TextBlock|LineBreak:1::Span|LineBreak:2::Span
        nested-breaks~5~true~Span(LineBreak|LineBreak|LineBreak)~\r\n\r\n\r\n~5,7,7,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:2::Span
        nested-breaks~6~true~Span(LineBreak|LineBreak)|LineBreak~\r\n\r\n~6,8,6,8~Span:0::TextBlock|LineBreak:1::Span|LineBreak:2::Span
        two~0~false~LineBreak|Run(a)|Run(b)~ab~0,2,3,8~Run:1:a:TextBlock|Run:2:b:TextBlock
        two~1~false~Run()|LineBreak|Run(a)|Run(b)~\r\nab~5,5,5,10~Run:2:a:TextBlock|Run:3:b:TextBlock
        two~2~false~Run(a)|LineBreak|Run()|Run(b)~a\r\nb~2,2,8,10~Run:0:a:TextBlock|Run:3:b:TextBlock
        two~3~false~Run(a)|LineBreak|Run(b)~a\r\nb~3,5,6,8~Run:0:a:TextBlock|Run:2:b:TextBlock
        two~4~false~Run(a)|LineBreak|Run()|Run(b)~a\r\nb~8,8,8,10~Run:0:a:TextBlock|Run:3:b:TextBlock
        two~5~false~Run(a)|Run(b)|LineBreak|Run()~ab\r\n~5,5,9,10~Run:0:a:TextBlock|Run:1:b:TextBlock
        two~6~false~Run(a)|Run(b)|LineBreak~ab~6,8,5,8~Run:0:a:TextBlock|Run:1:b:TextBlock
        two~0~true~LineBreak|Run(a)|Run(b)~ab~0,2,3,8~Run:1:a:TextBlock|Run:2:b:TextBlock
        two~1~true~Run()|LineBreak|Run(a)|Run(b)~\r\nab~5,5,5,10~Run:2:a:TextBlock|Run:3:b:TextBlock
        two~2~true~Run(a)|Run()|LineBreak|Run(b)~a\r\nb~2,2,8,10~Run:0:a:TextBlock|Run:3:b:TextBlock
        two~3~true~Run(a)|LineBreak|Run(b)~a\r\nb~3,5,6,8~Run:0:a:TextBlock|Run:2:b:TextBlock
        two~4~true~Run(a)|Run()|LineBreak|Run(b)~a\r\nb~8,8,8,10~Run:0:a:TextBlock|Run:3:b:TextBlock
        two~5~true~Run(a)|Run(b)|LineBreak|Run()~ab\r\n~5,5,9,10~Run:0:a:TextBlock|Run:1:b:TextBlock
        two~6~true~Run(a)|Run(b)|LineBreak~ab~6,8,5,8~Run:0:a:TextBlock|Run:1:b:TextBlock
        """;

    /// <summary>Gets every native host layout, symbol boundary, and gravity.</summary>
    /// <returns>The complete native line-break cases.</returns>
    public static IEnumerable<(string Layout, int Offset, bool Forward, string Graph, string Range, string Offsets, string Parents)> Cases()
    {
        foreach (var row in NativeCases.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var columns = row.Split('~');
            yield return (
                columns[0],
                int.Parse(columns[OffsetColumn], CultureInfo.InvariantCulture),
                bool.Parse(columns[GravityColumn]),
                columns[GraphColumn],
                columns[RangeColumn].Replace("\\r\\n", "\r\n", StringComparison.Ordinal),
                columns[PositionsColumn],
                columns[ParentsColumn]);
        }
    }

    /// <summary>Verifies the native physical graph, projection, identity, and live pointers.</summary>
    /// <param name="layout">The physical inline layout.</param>
    /// <param name="offset">The source symbol offset.</param>
    /// <param name="forward">Whether the source pointer has forward gravity.</param>
    /// <param name="graph">The expected inline graph.</param>
    /// <param name="range">The expected range text.</param>
    /// <param name="offsets">The backward, forward, returned, and final-length offsets.</param>
    /// <param name="parents">The original inline identities, text, and parents after insertion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Cases))]
    public async Task InsertLineBreakMatchesNative(string layout, int offset, bool forward, string graph, string range, string offsets, string parents)
    {
        var result = await OnSta(() => CaptureInsertion(layout, offset, forward));
        await Assert.That(result.Graph).IsEqualTo(graph);
        await Assert.That(result.Range).IsEqualTo(range);
        await Assert.That(result.Offsets).IsEqualTo(offsets);
        await Assert.That(result.OriginalParents).IsEqualTo(parents);
        await Assert.That(result.Property).IsEqualTo(layout == "run" ? "abc" : string.Empty);
        await Assert.That(result.ReturnDirection).IsEqualTo(LogicalDirection.Backward);
    }

    /// <summary>Records physical insertion, range projection, and original inline identities.</summary>
    /// <param name="layout">The inline layout.</param>
    /// <param name="offset">The source symbol offset.</param>
    /// <param name="forward">Whether the source pointer has forward gravity.</param>
    /// <returns>The insertion observations.</returns>
    private static Observation CaptureInsertion(string layout, int offset, bool forward)
    {
        var block = CreateHost(layout);
        var originals = new List<Inline>(Flatten(block.Inlines));
        var source = block.ContentStart.GetPositionAtOffset(offset, forward ? LogicalDirection.Forward : LogicalDirection.Backward)!;
        var backward = source.GetPositionAtOffset(0, LogicalDirection.Backward)!;
        var forwardPosition = source.GetPositionAtOffset(0, LogicalDirection.Forward)!;
        var returned = source.InsertLineBreak();
        var finalInlines = new List<Inline>(Flatten(block.Inlines));
        List<string> parents = [];
        foreach (var original in originals)
        {
            var finalIndex = finalInlines.FindIndex(inline => ReferenceEquals(inline, original));
            var text = original is Run run ? run.Text : string.Empty;
            parents.Add($"{original.GetType().Name}:{finalIndex}:{text}:{original.Parent?.GetType().Name ?? "null"}");
        }

        var root = block.ContentStart;
        var positions = $"{root.GetOffsetToPosition(backward)},{root.GetOffsetToPosition(forwardPosition)},{root.GetOffsetToPosition(returned)},{root.GetOffsetToPosition(block.ContentEnd)}";
        return new(
            Describe(block.Inlines),
            new TextRange(block.ContentStart, block.ContentEnd).Text,
            positions,
            string.Join("|", parents),
            block.Text,
            returned.LogicalDirection);
    }

    /// <summary>Creates the selected unmeasured host.</summary>
    /// <param name="layout">The source inline layout.</param>
    /// <returns>The host.</returns>
    private static TextBlock CreateHost(string layout)
    {
        var block = new TextBlock();
        if (layout == "run")
        {
            block.Text = "abc";
        }
        else if (layout == "explicit")
        {
            block.Inlines.Add(new Run("abc"));
        }
        else if (layout == "empty-run")
        {
            block.Inlines.Add(new Run());
        }
        else if (layout == "span")
        {
            block.Inlines.Add(new Span(new Run("abc")));
        }
        else if (layout == "empty-span")
        {
            block.Inlines.Add(new Span());
        }
        else
        {
            PopulateStructuralHost(block, layout);
        }

        return block;
    }

    /// <summary>Populates layouts containing adjacent inlines or existing breaks.</summary>
    /// <param name="block">The target host.</param>
    /// <param name="layout">The source inline layout.</param>
    private static void PopulateStructuralHost(TextBlock block, string layout)
    {
        if (layout == "mixed")
        {
            block.Inlines.Add(new Run("abc"));
            block.Inlines.Add(new LineBreak());
            block.Inlines.Add(new Run("d"));
        }
        else if (layout == "two")
        {
            block.Inlines.Add(new Run("a"));
            block.Inlines.Add(new Run("b"));
        }
        else if (layout is "break" or "breaks" or "nested-breaks")
        {
            PopulateBreakHost(block, layout);
        }
    }

    /// <summary>Creates one or two existing breaks under their original owner.</summary>
    /// <param name="block">The target host.</param>
    /// <param name="layout">The existing break layout.</param>
    private static void PopulateBreakHost(TextBlock block, string layout)
    {
        var span = layout == "nested-breaks" ? new Span() : null;
        var inlines = span?.Inlines ?? block.Inlines;
        inlines.Add(new LineBreak());
        if (layout != "break")
        {
            inlines.Add(new LineBreak());
        }

        if (span is null)
        {
            return;
        }

        block.Inlines.Add(span);
    }

    /// <summary>Describes the physical inline graph.</summary>
    /// <param name="inlines">The inline collection.</param>
    /// <returns>The graph description.</returns>
    private static string Describe(InlineCollection inlines)
    {
        List<string> parts = [];
        foreach (var inline in inlines)
        {
            parts.Add(inline switch
            {
                Run run => $"Run({run.Text})",
                Span span => $"Span({Describe(span.Inlines)})",
                _ => inline.GetType().Name,
            });
        }

        return string.Join("|", parts);
    }

    /// <summary>Enumerates inline identities in document order.</summary>
    /// <param name="inlines">The inline collection.</param>
    /// <returns>The inline elements in document order.</returns>
    private static IEnumerable<Inline> Flatten(InlineCollection inlines)
    {
        foreach (var inline in inlines)
        {
            yield return inline;
            if (inline is Span span)
            {
                foreach (var descendant in Flatten(span.Inlines))
                {
                    yield return descendant;
                }
            }
        }
    }

    /// <summary>Runs document operations on a fresh STA thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation.</param>
    /// <returns>The operation result.</returns>
    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        return completion.Task;
    }

    /// <summary>The physical insertion and live pointer observations.</summary>
    /// <param name="Graph">The final inline graph.</param>
    /// <param name="Range">The range text.</param>
    /// <param name="Offsets">The live pointer offsets and final symbol length.</param>
    /// <param name="OriginalParents">The original inline identities and parents.</param>
    /// <param name="Property">The unmeasured text property.</param>
    /// <param name="ReturnDirection">The returned pointer gravity.</param>
    private sealed record Observation(
        string Graph,
        string Range,
        string Offsets,
        string OriginalParents,
        string Property,
        LogicalDirection ReturnDirection);
}
