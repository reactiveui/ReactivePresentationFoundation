// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using Fixture = RPF.Presentation.Tests.TextBlockPhysicalRunDetachTests.Fixture;
using FontRun = RPF.Presentation.Tests.TextBlockFontEarlyFailureEditTests.FontRun;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordered physical continuations across inherited and text callback failures and reentry.</summary>
public sealed class TextBlockPhysicalRunPublicationTests
{
    /// <summary>The inherited callback failure mode.</summary>
    private const int ThrowFont = 1;

    /// <summary>The first text callback failure mode.</summary>
    private const int ThrowText = 3;

    /// <summary>Preserves native phase order and physical continuation authority.</summary>
    /// <param name="mode">The callback interruption or reentry.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    public async Task ParentReplacementPublishesEachPhysicalPhase(int mode)
    {
        var fixture = await TextBlockPhysicalRunDetachTests.CreateRetainedChild();
        var observer = new Observer(fixture, mode);
        FontRun.Record.Value = observer.Record;
        try
        {
            if (mode is ThrowFont or ThrowText)
            {
                var actual = await Assert.That(() => fixture.Source.Text = "XYZ").Throws<InvalidOperationException>();
                await Assert.That(actual).IsSameReferenceAs(observer.Failure);
            }
            else
            {
                fixture.Source.Text = "XYZ";
            }
        }
        finally
        {
            FontRun.Record.Value = null;
        }

        string[] expected =
        [
            "font:40>12:XYZ:aRN|text:XYZ>::RN|text:>XYZ:XYZ:XYZRN|text:XYZ>XYZ:XYZ:XYZRN",
            "font:40>12:XYZ:aRN",
            "font:40>12:XYZ:aRN|text:XYZ>WIN:WIN:aRN|text:WIN>::RN|text:>XYZ:XYZ:XYZRN|text:XYZ>XYZ:XYZ:XYZRN",
            "font:40>12:XYZ:aRN|text:XYZ>::RN",
            "font:40>12:XYZ:aRN|text:XYZ>::RN|text:>WIN:WIN:RN|text:WIN>XYZ:XYZ:XYZRN|text:XYZ>XYZ:XYZ:XYZRN",
        ];
        await Assert.That(string.Join("|", observer.Events)).IsEqualTo(expected[mode]);
        string[] anchors = ["3/3|2/2|5/2|5/2", "3/3", "3/3|3/3|2/2|5/2|5/2", "3/3|2/2", "3/3|2/2|2/2|5/2|5/2"];
        await Assert.That(string.Join("|", observer.AnchorEvents)).IsEqualTo(anchors[mode]);
        await Assert.That(fixture.Source.Text).IsEqualTo(mode == ThrowText ? string.Empty : "XYZ");
        var physical = mode switch { ThrowFont => "aRN", ThrowText => "RN", _ => "XYZRN" };
        await Assert.That(observer.PhysicalText()).IsEqualTo(physical);
    }

    /// <summary>Observes real metadata callbacks while retaining per-operation reentry state.</summary>
    /// <param name="fixture">The physical split state.</param>
    /// <param name="mode">The callback behavior.</param>
    private sealed class Observer(Fixture fixture, int mode)
    {
        /// <summary>The inherited callback reentry mode.</summary>
        private const int ReenterFont = 2;

        /// <summary>The first text callback reentry mode.</summary>
        private const int ReenterText = 4;

        /// <summary>Retains a forward-gravity position in the extracted child.</summary>
        private readonly TextPointer _forward = fixture.Child.ContentStart.GetPositionAtOffset(1, LogicalDirection.Forward)!;

        /// <summary>Retains a backward-gravity position in the extracted child.</summary>
        private readonly TextPointer _backward = fixture.Child.ContentStart.GetPositionAtOffset(1, LogicalDirection.Backward)!;

        /// <summary>Identifies the first text callback eligible for an interruption.</summary>
        private bool _firstText = true;

        /// <summary>Gets the exact failure identity.</summary>
        internal InvalidOperationException Failure { get; } = new("physical phase");

        /// <summary>Gets the ordered physical observations.</summary>
        internal List<string> Events { get; } = [];

        /// <summary>Gets the explicit forward/backward extraction anchor observations.</summary>
        internal List<string> AnchorEvents { get; } = [];

        /// <summary>Reads the physical document independently of source Text.</summary>
        /// <returns>The normalized physical text.</returns>
        internal string PhysicalText() => new TextRange(fixture.Document.ContentStart, fixture.Document.ContentEnd).Text
            .Replace("\r", "R", StringComparison.Ordinal).Replace("\n", "N", StringComparison.Ordinal);

        /// <summary>Routes actual inherited and text publications.</summary>
        /// <param name="run">The changing run.</param>
        /// <param name="args">The actual property arguments.</param>
        internal void Record(FontRun run, DependencyPropertyChangedEventArgs args)
        {
            if (ReferenceEquals(run, fixture.Child) && args.Property == TextElement.FontSizeProperty)
            {
                RecordFont(args);
            }
            else if (ReferenceEquals(run, fixture.Source) && args.Property == Run.TextProperty)
            {
                RecordText(args);
            }
        }

        /// <summary>Captures the child extraction boundary.</summary>
        /// <param name="args">The inherited font change.</param>
        private void RecordFont(DependencyPropertyChangedEventArgs args)
        {
            Events.Add(Format("font", args));
            if (mode == ThrowFont)
            {
                throw Failure;
            }

            if (mode != ReenterFont)
            {
                return;
            }

            fixture.Source.Text = "WIN";
        }

        /// <summary>Captures removal, insertion and final outer text publication.</summary>
        /// <param name="args">The text change.</param>
        private void RecordText(DependencyPropertyChangedEventArgs args)
        {
            Events.Add(Format("text", args));
            if (!_firstText)
            {
                return;
            }

            _firstText = false;
            if (mode == ThrowText)
            {
                throw Failure;
            }

            if (mode != ReenterText)
            {
                return;
            }

            fixture.Source.Text = "WIN";
        }

        /// <summary>Projects live arguments before reading the effective cache.</summary>
        /// <param name="kind">The callback kind.</param>
        /// <param name="args">The actual property change.</param>
        /// <returns>The native-calibrated observation.</returns>
        private string Format(string kind, DependencyPropertyChangedEventArgs args)
        {
            AnchorEvents.Add($"{fixture.Document.ContentStart.GetOffsetToPosition(_forward)}/{fixture.Document.ContentStart.GetOffsetToPosition(_backward)}");
            return $"{kind}:{args.OldValue}>{args.NewValue}:{fixture.Source.Text}:{PhysicalText()}";
        }
    }
}
