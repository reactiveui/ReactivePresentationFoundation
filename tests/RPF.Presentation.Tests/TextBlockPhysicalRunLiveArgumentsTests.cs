// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks independently live text event values after subsequent physical mutations.</summary>
public sealed class TextBlockPhysicalRunLiveArgumentsTests
{
    /// <summary>The selection end within the original run.</summary>
    private const int SelectionEnd = 3;

    /// <summary>The local font preserved while editing shells detach.</summary>
    private const double LocalFont = 24;

    /// <summary>The inherited paragraph font.</summary>
    private const double ParagraphFont = 40;

    /// <summary>Retains independently live old/new references and preserves them in copied argument structs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetainedSplitArgumentsReadCurrentPhysicalCharactersEveryTime()
    {
        var source = new ObservedRun { Text = "abcd", FontSize = LocalFont };
        _ = new FlowDocument(new Paragraph(source) { FontSize = ParagraphFont });
        List<(ObservedRun Owner, DependencyPropertyChangedEventArgs Args)> changes = [];
        ObservedRun.Record.Value = (run, args) => changes.Add((run, args));
        try
        {
            _ = new Bold(source.ContentStart.GetPositionAtOffset(1)!, source.ContentStart.GetPositionAtOffset(SelectionEnd)!);
        }
        finally
        {
            ObservedRun.Record.Value = null;
        }

        await Assert.That(Project(changes, source)).IsEqualTo("False:>bc|True:a>a|False:>d|False:bc>bc");
        List<DependencyPropertyChangedEventArgs> copies = [];
        foreach (var item in changes)
        {
            copies.Add(item.Args);
        }

        source.Text = "XYZ";
        await Assert.That(Project(changes, source)).IsEqualTo("False:>bc|True:XYZ>XYZ|False:>d|False:bc>bc");
        List<string> copiedValues = [];
        foreach (var args in copies)
        {
            copiedValues.Add($"{args.OldValue}>{args.NewValue}");
        }

        await Assert.That(string.Join("|", copiedValues)).IsEqualTo(">bc|XYZ>XYZ|>d|bc>bc");
    }

    /// <summary>Evaluates retained event arguments at the point of observation.</summary>
    /// <param name="changes">The original owner and argument copies.</param>
    /// <param name="source">The original source shell.</param>
    /// <returns>The observed value sequence.</returns>
    private static string Project(List<(ObservedRun Owner, DependencyPropertyChangedEventArgs Args)> changes, ObservedRun source)
    {
        List<string> values = [];
        foreach (var change in changes)
        {
            values.Add($"{ReferenceEquals(change.Owner, source)}:{change.Args.OldValue}>{change.Args.NewValue}");
        }

        return string.Join("|", values);
    }

    /// <summary>Captures text notifications on runtime-preserved editing shells.</summary>
    public sealed class ObservedRun : Run
    {
        /// <summary>Retains the callback in the current test context.</summary>
        internal static readonly AsyncLocal<Action<ObservedRun, DependencyPropertyChangedEventArgs>?> Record = new();

        /// <summary>Registers the derived text metadata callback.</summary>
        static ObservedRun() => TextProperty.OverrideMetadata(typeof(ObservedRun), new FrameworkPropertyMetadata(
            string.Empty,
            static (owner, args) => Record.Value?.Invoke((ObservedRun)owner, args)));
    }
}
