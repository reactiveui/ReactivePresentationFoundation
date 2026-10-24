// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks physical split transfer independently of accepted user-coerced effective values.</summary>
public sealed class TextBlockPhysicalRunSplitCoercionTests
{
    /// <summary>The source local font preserved by editing shells.</summary>
    private const double LocalFont = 24;

    /// <summary>The inherited paragraph font.</summary>
    private const double ParagraphFont = 40;

    /// <summary>The selected end boundary.</summary>
    private const int SelectionEnd = 3;

    /// <summary>Preserves actual old caches while coercing all four split publications.</summary>
    /// <param name="transform">Whether user coercion changes the effective strings.</param>
    /// <param name="before">Whether the source was effectively read before transfer.</param>
    /// <param name="during">Whether the source is read in the first trailing shell callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task SplitCoercionPreservesActualPhysicalCharactersAndPriorCaches(
        [Matrix(false, true)] bool transform,
        [Matrix(false, true)] bool before,
        [Matrix(false, true)] bool during)
    {
        var source = new ObservedRun { Text = "abcd", FontSize = LocalFont };
        var paragraph = new Paragraph(source) { FontSize = ParagraphFont };
        var document = new FlowDocument(paragraph);
        if (before)
        {
            await Assert.That(source.Text).IsEqualTo("abcd");
        }

        List<string> trace = [];
        var first = true;
        ObservedRun.Coercion.Value = (_, value) => transform ? $"C{value}" : value;
        ObservedRun.Callback.Value = (run, args) =>
        {
            var original = ReferenceEquals(run, source);
            trace.Add($"{original}:{args.OldValue}>{args.NewValue}");
            if (!during || !first || original)
            {
                return;
            }

            first = false;
            trace.Add($"getter={source.Text}");
        };
        try
        {
            _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!);
        }
        finally
        {
            ObservedRun.Coercion.Value = null;
            ObservedRun.Callback.Value = null;
        }

        var prefix = transform ? "C" : string.Empty;
        var old = before || during ? "abcd" : "a";
        var getter = during ? "|getter=abcd" : string.Empty;
        var middleOld = transform ? "Cbcd" : "bc";
        var expected = $"False:>{prefix}bcd{getter}|True:{old}>{prefix}a|False:>{prefix}d|False:{middleOld}>{prefix}bc";
        await Assert.That(string.Join("|", trace)).IsEqualTo(expected);
        await Assert.That(source.Text).IsEqualTo($"{prefix}a");
        await Assert.That(source.ReadLocalValue(Run.TextProperty)).IsEqualTo("a");
        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("abcd\r\n");
        await AssertTrailingValues(paragraph, transform, prefix);
    }

    /// <summary>Checks effective, local and physical projections on default-source trailing shells.</summary>
    /// <param name="paragraph">The completed split owner.</param>
    /// <param name="transform">Whether user coercion changed the effective strings.</param>
    /// <param name="prefix">The user-coerced prefix.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertTrailingValues(Paragraph paragraph, bool transform, string prefix)
    {
        const int trailingIndex = 2;
        var middle = (Run)((Span)paragraph.Inlines[1]).Inlines[0];
        var last = (Run)paragraph.Inlines[trailingIndex];
        await Assert.That(middle.Text).IsEqualTo($"{prefix}bc");
        await Assert.That(last.Text).IsEqualTo($"{prefix}d");
        await Assert.That(middle.ReadLocalValue(Run.TextProperty)).IsEqualTo(transform ? DependencyProperty.UnsetValue : "bc");
        await Assert.That(last.ReadLocalValue(Run.TextProperty)).IsEqualTo(transform ? DependencyProperty.UnsetValue : "d");
        await Assert.That(new TextRange(middle.ContentStart, middle.ContentEnd).Text).IsEqualTo("bc");
        await Assert.That(new TextRange(last.ContentStart, last.ContentEnd).Text).IsEqualTo("d");
    }

    /// <summary>Coerces all runtime-preserved editing shells within one test context.</summary>
    public sealed class ObservedRun : Run
    {
        /// <summary>Retains actual coercion for the current test context.</summary>
        internal static readonly AsyncLocal<Func<ObservedRun, object?, object?>?> Coercion = new();

        /// <summary>Retains text observation for the current test context.</summary>
        internal static readonly AsyncLocal<Action<ObservedRun, DependencyPropertyChangedEventArgs>?> Callback = new();

        /// <summary>Registers real user metadata on each editing shell.</summary>
        static ObservedRun() => TextProperty.OverrideMetadata(typeof(ObservedRun), new FrameworkPropertyMetadata(
            string.Empty,
            static (owner, args) => Callback.Value?.Invoke((ObservedRun)owner, args),
            static (owner, value) => Coercion.Value is { } coerce ? coerce((ObservedRun)owner, value) : value));
    }
}
