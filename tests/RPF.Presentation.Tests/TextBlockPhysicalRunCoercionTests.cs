// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks actual user coercion acceptance separately from deferred getter materialization.</summary>
public sealed class TextBlockPhysicalRunCoercionTests
{
    /// <summary>The inherited font used to interrupt split initialization.</summary>
    private const double ParagraphFont = 40;

    /// <summary>The selected end boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>The number of old/empty getter combinations for each transformation mode.</summary>
    private const int GetterCombinations = 4;

    /// <summary>The number of empty getter alternatives for each old getter mode.</summary>
    private const int EmptyGetterAlternatives = 2;

    /// <summary>The physical insertion boundary.</summary>
    private const int InsertionOffset = 2;

    /// <summary>Coerces each real physical edit exactly once and retains actual effective/local modifiers.</summary>
    /// <param name="transform">Whether user coercion changes each string.</param>
    /// <param name="readOld">Whether coercion effectively reads the preceding value.</param>
    /// <param name="readEmpty">Whether the empty physical publication is effectively read.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task PhysicalMutationsAcceptActualUserCoercion(
        [Matrix(false, true)] bool transform,
        [Matrix(false, true)] bool readOld,
        [Matrix(false, true)] bool readEmpty)
    {
        var fixture = await CreateRetainedChild();
        fixture.Child.ContentStart.InsertTextInRun("!");
        List<string> calls = [];
        List<DependencyPropertyChangedEventArgs> changes = [];
        var readOnce = false;
        fixture.Source.Coercion = value =>
        {
            var old = readOld ? fixture.Source.Text : "-";
            var result = transform ? $"C{value}" : value;
            calls.Add($"[{value}>{result};old={old}]");
            return result;
        };
        fixture.Source.Callback = args =>
        {
            changes.Add(args);
            if (!readEmpty || readOnce || Physical(fixture.Document) != "RN")
            {
                return;
            }

            readOnce = true;
            calls.Add($"empty-get={fixture.Source.Text}");
        };

        fixture.Source.SetValue(Run.TextProperty, "XYZ");
        fixture.Source.Callback = null;

        var index = (transform ? GetterCombinations : 0) + (readOld ? EmptyGetterAlternatives : 0) + (readEmpty ? 1 : 0);
        await AssertNativeTrace(index, calls, changes);
        await Assert.That(fixture.Source.ReadLocalValue(Run.TextProperty)).IsEqualTo(transform ? "CXYZ" : "XYZ");
        await Assert.That(fixture.Source.Text).IsEqualTo(transform ? "CCXYZ" : "XYZ");
        await Assert.That(Physical(fixture.Document)).IsEqualTo(transform ? "CXYZRN" : "XYZRN");
    }

    /// <summary>Changes physical characters before coercion and resumes actual edits after nested typed assignments.</summary>
    /// <param name="cached">Whether the original effective value was read.</param>
    /// <param name="operation">The nested ordinary assignment route, or zero for no reentry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task PointerCoercionObservesActualPhysicalEditBeforeReentry(
        [Matrix(false, true)] bool cached,
        [Matrix(0, 1, 2)] int operation)
    {
        const string insertedText = "ab!cd";
        var source = new CoercedRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(source));
        if (cached)
        {
            await Assert.That(source.Text).IsEqualTo("abcd");
        }

        var forward = source.ContentStart.GetPositionAtOffset(InsertionOffset, LogicalDirection.Forward)!;
        var backward = source.ContentStart.GetPositionAtOffset(InsertionOffset, LogicalDirection.Backward)!;
        List<string> trace = [];
        var acted = false;
        source.Coercion = value =>
        {
            trace.Add($"coerce[{value};physical={Physical(document)}]");
            if (acted || operation == 0)
            {
                return value;
            }

            acted = true;
            Action[] edits = [() => source.Text = "WIN", () => source.SetCurrentValue(Run.TextProperty, "WIN")];
            edits[operation - 1]();
            return value;
        };
        source.Callback = args => trace.Add($"text[{args.OldValue}>{args.NewValue};physical={Physical(document)}]");

        source.ContentStart.GetPositionAtOffset(InsertionOffset, LogicalDirection.Forward)!.InsertTextInRun("!");

        var old = cached ? "abcd" : insertedText;
        var expected = operation == 0
            ? $"coerce[{insertedText};physical={insertedText}RN],text[{old}>{insertedText};physical={insertedText}RN]"
            : $"coerce[{insertedText};physical={insertedText}RN],coerce[WIN;physical={insertedText}RN],text[{old}>WIN;physical={insertedText}RN],text[{old}>{insertedText};physical={insertedText}RN]";
        await Assert.That(string.Join(",", trace)).IsEqualTo(expected);
        await Assert.That(source.Text).IsEqualTo(insertedText);
        await Assert.That(Physical(document)).IsEqualTo($"{insertedText}RN");
        await Assert.That(source.ContentStart.GetOffsetToPosition(forward)).IsEqualTo(SelectionEnd);
        await Assert.That(source.ContentStart.GetOffsetToPosition(backward)).IsEqualTo(InsertionOffset);
    }

    /// <summary>Checks the native actual-coercion and retained-argument matrix.</summary>
    /// <param name="index">The native matrix row.</param>
    /// <param name="calls">The actual coercion calls.</param>
    /// <param name="changes">The retained text arguments.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertNativeTrace(int index, List<string> calls, List<DependencyPropertyChangedEventArgs> changes)
    {
        string[] expectedCalls =
        [
            "[XYZ>XYZ;old=-],[>;old=-],[XYZ>XYZ;old=-]",
            "[XYZ>XYZ;old=-],[>;old=-],empty-get=,[XYZ>XYZ;old=-]",
            "[XYZ>XYZ;old=a!bcd],[>;old=XYZ],[XYZ>XYZ;old=XYZ]",
            "[XYZ>XYZ;old=a!bcd],[>;old=XYZ],empty-get=,[XYZ>XYZ;old=]",
            "[XYZ>CXYZ;old=-],[>C;old=-],[CXYZ>CCXYZ;old=-]",
            "[XYZ>CXYZ;old=-],[>C;old=-],empty-get=C,[CXYZ>CCXYZ;old=-]",
            "[XYZ>CXYZ;old=a!bcd],[>C;old=CXYZ],[CXYZ>CCXYZ;old=C]",
            "[XYZ>CXYZ;old=a!bcd],[>C;old=CXYZ],empty-get=C,[CXYZ>CCXYZ;old=C]",
        ];
        string[] expectedArguments =
        [
            "[XYZ>XYZ],[XYZ>XYZ],[XYZ>XYZ]",
            "[XYZ>],[>XYZ],[XYZ>XYZ]",
            "[XYZ>XYZ],[XYZ>XYZ],[a!bcd>XYZ]",
            "[XYZ>],[>XYZ],[a!bcd>XYZ]",
            "[CXYZ>C],[C>CCXYZ],[CXYZ>CXYZ]",
            "[CXYZ>C],[C>CCXYZ],[CXYZ>CXYZ]",
            "[CXYZ>C],[C>CCXYZ],[a!bcd>CXYZ]",
            "[CXYZ>C],[C>CCXYZ],[a!bcd>CXYZ]",
        ];
        await Assert.That(string.Join(",", calls)).IsEqualTo(expectedCalls[index]);
        List<string> arguments = [];
        foreach (var args in changes)
        {
            arguments.Add($"[{args.OldValue}>{args.NewValue}]");
        }

        await Assert.That(string.Join(",", arguments)).IsEqualTo(expectedArguments[index]);
    }

    /// <summary>Reads actual physical text without evaluating effective Run.Text.</summary>
    /// <param name="document">The physical host.</param>
    /// <returns>The normalized physical text.</returns>
    private static string Physical(FlowDocument document) => new TextRange(document.ContentStart, document.ContentEnd).Text
        .Replace("\r", "R", StringComparison.Ordinal).Replace("\n", "N", StringComparison.Ordinal);

    /// <summary>Interrupts the clone's initial inherited font publication.</summary>
    /// <returns>The retained physical shells.</returns>
    private static async Task<Fixture> CreateRetainedChild()
    {
        var source = new CoercedRun { Text = "abcd" };
        var document = new FlowDocument(new Paragraph(source) { FontSize = ParagraphFont });
        CoercedRun? child = null;
        CoercedRun.FontCallback.Value = run =>
        {
            if (ReferenceEquals(run, source))
            {
                return;
            }

            child = run;
            throw new InvalidOperationException("initial font");
        };
        try
        {
            _ = await Assert.That(() => new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!))
                .Throws<InvalidOperationException>();
        }
        finally
        {
            CoercedRun.FontCallback.Value = null;
        }

        return new(source, child!, document);
    }

    /// <summary>Provides actual user coercion on runtime-preserved editing shells.</summary>
    public sealed class CoercedRun : Run
    {
        /// <summary>Retains initial font interruption in the current execution context.</summary>
        internal static readonly AsyncLocal<Action<CoercedRun>?> FontCallback = new();

        /// <summary>Registers actual inherited and text metadata.</summary>
        static CoercedRun()
        {
            FontSizeProperty.OverrideMetadata(typeof(CoercedRun), new FrameworkPropertyMetadata(
                FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,
                FrameworkPropertyMetadataOptions.Inherits,
                static (owner, _) => FontCallback.Value?.Invoke((CoercedRun)owner)));
            TextProperty.OverrideMetadata(typeof(CoercedRun), new FrameworkPropertyMetadata(
                string.Empty,
                static (owner, args) => ((CoercedRun)owner).Callback?.Invoke(args),
                static (owner, value) => ((CoercedRun)owner).Coercion is { } coerce ? coerce(value) : value));
        }

        /// <summary>Gets or sets actual coercion behavior.</summary>
        internal Func<object?, object?>? Coercion { get; set; }

        /// <summary>Gets or sets the text notification observer.</summary>
        internal Action<DependencyPropertyChangedEventArgs>? Callback { get; set; }
    }

    /// <summary>Retains the physical shells independently of their effective caches.</summary>
    /// <param name="Source">The original prefix owner.</param>
    /// <param name="Child">The retained trailing owner.</param>
    /// <param name="Document">The physical host.</param>
    private sealed record Fixture(CoercedRun Source, CoercedRun Child, FlowDocument Document);
}
