// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies forward end insertion while a split Run is still initializing inside its source.</summary>
[NotInParallel]
public sealed class TextPointerNestedSplitEndParityTests
{
    /// <summary>The original local tag copied to the empty sibling.</summary>
    private const string SourceTag = "source";

    /// <summary>The effective assignment followed by an initialization failure.</summary>
    private const string TailTextFailure = "tail-text";

    /// <summary>The physical insertion followed by an initialization failure.</summary>
    private const string TailPhysicalFailure = "tail-physical";

    /// <summary>The original split character boundary.</summary>
    private const int SplitOffset = 2;

    /// <summary>The final inline count after both line breaks.</summary>
    private const int FinalCount = 5;

    /// <summary>The original local font size copied to the empty sibling.</summary>
    private const double OriginalFontSize = 23;

    /// <summary>The nested shell's independently changed local font size.</summary>
    private const double NestedFontSize = 41;

    /// <summary>Registered-only splitting retains the custom runtime subtype and copied formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredCustomRunPreservesNestedSplitBehavior()
    {
        const string SwitchName = "RPF.ReflectionFallbackEnabled";
        var hadSwitch = AppContext.TryGetSwitch(SwitchName, out var previous);
        var observation = CreateObservation(false);
        RPF.TextElementSplitTypeRegistry.Register(typeof(ObservedRun));
        AppContext.SetSwitch(SwitchName, false);
        try
        {
            Execute(observation);
            await Assert.That(observation.Outer).IsTypeOf<ObservedRun>();
            await Assert.That(observation.Tail).IsTypeOf<ObservedRun>();
            await Assert.That(observation.Tail!.FontSize).IsEqualTo(OriginalFontSize);
            await Assert.That(observation.Tail.Tag).IsEqualTo(SourceTag);
            await Assert.That(observation.Inlines.Count).IsEqualTo(FinalCount);
        }
        finally
        {
            AppContext.SetSwitch(SwitchName, hadSwitch ? previous : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>The empty sibling initializes directly under the original owner before either line break is published.</summary>
    /// <param name="insideSpan">Whether a formatting span owns the source run.</param>
    /// <param name="changeNestedFormatting">Whether initialization changes the nested shell's local formatting.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MatrixDataSource]
    public async Task ForwardEndCreatesEmptyCopiedSibling(
        [Matrix(false, true)] bool insideSpan,
        [Matrix(false, true)] bool changeNestedFormatting)
    {
        var observation = CreateObservation(insideSpan);
        observation.ChangeNestedFormatting = changeNestedFormatting;
        var anchors = CapturePositions(observation.Original);
        Execute(observation);

        var outer = observation.Outer!;
        var tail = observation.Tail!;
        await Assert.That(observation.Inlines.Count).IsEqualTo(FinalCount);
        await Assert.That(observation.Original.Text).IsEqualTo("ab");
        await Assert.That(outer.Text).IsEqualTo("cd");
        await Assert.That(outer.Parent).IsSameReferenceAs(observation.Owner);
        await Assert.That(tail.Text).IsEqualTo(string.Empty);
        await Assert.That(tail.Parent).IsSameReferenceAs(observation.Owner);
        await Assert.That(tail.IsInitialized).IsTrue();
        await Assert.That(tail.FontSize).IsEqualTo(OriginalFontSize);
        await Assert.That(tail.Tag).IsEqualTo(SourceTag);
        await Assert.That(outer.FontSize).IsEqualTo(changeNestedFormatting ? NestedFontSize : OriginalFontSize);
        await Assert.That(outer.Tag).IsEqualTo(changeNestedFormatting ? "nested" : SourceTag);
        await Assert.That(observation.TailParent).IsSameReferenceAs(observation.Owner);
        await Assert.That(observation.TailOuterParent).IsSameReferenceAs(observation.Original);
        await Assert.That(observation.TailCount).IsEqualTo(SplitOffset);
        await Assert.That(observation.TailText).IsEqualTo(string.Empty);
        await Assert.That(observation.TailOriginalText).IsEqualTo("abcd");
        await Assert.That(observation.TailOuterText).IsEqualTo(string.Empty);
        await Assert.That(observation.TailDocumentText).IsEqualTo("abcd");
        await Assert.That(observation.AfterNestedOriginalText).IsEqualTo("abcd");
        await Assert.That(observation.AfterNestedOuterText).IsEqualTo(string.Empty);
        await Assert.That(tail.ContentStart.GetOffsetToPosition(observation.TailStart!)).IsEqualTo(0);
        await Assert.That(tail.ContentEnd.GetOffsetToPosition(observation.TailEnd!)).IsEqualTo(0);
        await Assert.That(new TextRange(observation.Paragraph.ContentStart, observation.Paragraph.ContentEnd).Text).IsEqualTo("ab\r\ncd\r\n");
        await VerifyPositions(observation.Original, outer, anchors);
    }

    /// <summary>A callback failure retains the exact already committed owner and nested-shell phases.</summary>
    /// <param name="phase">The empty sibling or outer shell callback that throws.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("tail")]
    [Arguments("outer")]
    [Arguments(TailTextFailure)]
    [Arguments(TailPhysicalFailure)]
    public async Task InitializationFailureRetainsCommittedEndInsertion(string phase)
    {
        const int countAfterNestedBreak = 3;
        var observation = CreateObservation(false);
        observation.FailurePhase = phase;
        observation.ReplaceTailText = phase is TailTextFailure or TailPhysicalFailure;
        observation.TailPhysicalInsertion = phase == TailPhysicalFailure;
        var failure = await Assert.That(() => Execute(observation)).Throws<InvalidOperationException>();
        await Assert.That(failure).IsSameReferenceAs(observation.Failure);
        await Assert.That(observation.Original.Text).IsEqualTo("abcd");
        await Assert.That(observation.Outer!.Text).IsEqualTo(string.Empty);
        await Assert.That(observation.Outer.Parent).IsSameReferenceAs(observation.Original);
        await Assert.That(observation.Outer.IsInitialized).IsTrue();
        await Assert.That(observation.Tail!.Parent).IsSameReferenceAs(observation.Owner);
        await Assert.That(observation.Tail.IsInitialized).IsTrue();
        await Assert.That(observation.Tail.Text).IsEqualTo(phase == TailTextFailure ? "tail" : string.Empty);
        await Assert.That(observation.Inlines.Count).IsEqualTo(phase == "outer" ? countAfterNestedBreak : SplitOffset);
        await Assert.That(new TextRange(observation.Paragraph.ContentStart, observation.Paragraph.ContentEnd).Text)
            .IsEqualTo(phase switch { "outer" => "abcd\r\n", TailPhysicalFailure => "abcdtail", _ => "abcd" });
    }

    /// <summary>Empty-sibling initialization separates an effective assignment from a physical insertion.</summary>
    /// <param name="physical">Whether the callback inserts characters through a TextPointer.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EmptySiblingInitializationSeparatesEffectiveAndPhysicalText(bool physical)
    {
        var observation = CreateObservation(false);
        observation.ReplaceTailText = true;
        observation.TailPhysicalInsertion = physical;
        Execute(observation);
        await Assert.That(observation.TailText).IsEqualTo(string.Empty);
        await Assert.That(observation.Tail!.Text).IsEqualTo(physical ? string.Empty : "tail");
        await Assert.That(new TextRange(observation.Paragraph.ContentStart, observation.Paragraph.ContentEnd).Text)
            .IsEqualTo(physical ? "ab\r\ncd\r\ntail" : "ab\r\ncd\r\n");
    }

    /// <summary>Creates initialized owners before observing any generated shells.</summary>
    /// <param name="insideSpan">Whether a span owns the original run.</param>
    /// <returns>The scoped observation.</returns>
    private static Observation CreateObservation(bool insideSpan)
    {
        var original = new ObservedRun("abcd") { FontSize = OriginalFontSize, Tag = SourceTag };
        var paragraph = new Paragraph();
        TextElement owner = paragraph;
        if (insideSpan)
        {
            var span = new Span();
            paragraph.Inlines.Add(span);
            owner = span;
        }

        var inlines = owner is Span formatting ? formatting.Inlines : paragraph.Inlines;
        inlines.Add(original);
        _ = new FlowDocument(paragraph);
        return new() { Original = original, Paragraph = paragraph, Owner = owner, Inlines = inlines };
    }

    /// <summary>Runs one outer split while retaining initialization callbacks in its execution context.</summary>
    /// <param name="observation">The requested callback behavior.</param>
    private static void Execute(Observation observation)
    {
        ObservedRun.Current.Value = observation;
        try
        {
            _ = observation.Original.ContentStart.GetPositionAtOffset(SplitOffset)!.InsertLineBreak();
        }
        finally
        {
            ObservedRun.Current.Value = null;
        }
    }

    /// <summary>Captures both pointer gravities at each original character boundary.</summary>
    /// <param name="run">The source text.</param>
    /// <returns>The original positions.</returns>
    private static List<TextPointer> CapturePositions(Run run)
    {
        List<TextPointer> positions = [];
        for (var offset = 0; offset <= run.Text.Length; offset++)
        {
            positions.Add(run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Backward)!);
            positions.Add(run.ContentStart.GetPositionAtOffset(offset, LogicalDirection.Forward)!);
        }

        return positions;
    }

    /// <summary>Checks that end insertion does not divert the original text anchors to its empty sibling.</summary>
    /// <param name="original">The surviving prefix.</param>
    /// <param name="outer">The original trailing shell.</param>
    /// <param name="positions">The preexisting backward and forward boundary pairs.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyPositions(Run original, Run outer, List<TextPointer> positions)
    {
        var prefixCharacter = original.ContentStart.GetPositionAtOffset(1)!;
        var suffixCharacter = outer.ContentStart.GetPositionAtOffset(1)!;
        TextPointer[] expected =
        [
            original.ElementStart, original.ContentStart, prefixCharacter, prefixCharacter,
            original.ContentEnd, outer.ContentStart, suffixCharacter, suffixCharacter,
            outer.ContentEnd, outer.ElementEnd,
        ];
        for (var index = 0; index < expected.Length; index++)
        {
            await Assert.That(expected[index].GetOffsetToPosition(positions[index])).IsEqualTo(0);
        }
    }

    /// <summary>Exposes the exact parent and effective values seen by generated Run initialization.</summary>
    public sealed class ObservedRun : Run
    {
        /// <summary>Initializes a new instance of the <see cref="ObservedRun"/> class.</summary>
        public ObservedRun()
        {
        }

        /// <summary>Initializes a new instance of the <see cref="ObservedRun"/> class.</summary>
        /// <param name="text">The original text.</param>
        internal ObservedRun(string text)
            : base(text)
        {
        }

        /// <summary>Gets the current scoped callback observer.</summary>
        internal static AsyncLocal<Observation?> Current { get; } = new();

        /// <inheritdoc/>
        protected override void OnInitialized(EventArgs e)
        {
            if (Current.Value is { } observation)
            {
                if (observation.Outer is null && Parent is Run)
                {
                    InitializeOuter(observation);
                }
                else if (ReferenceEquals(Parent, observation.Owner))
                {
                    InitializeTail(observation);
                }
            }

            base.OnInitialized(e);
        }

        /// <summary>Inserts at the outer shell's forward end while retaining its empty effective text.</summary>
        /// <param name="observation">The requested callback behavior.</param>
        private void InitializeOuter(Observation observation)
        {
            observation.Outer = this;
            if (observation.ChangeNestedFormatting)
            {
                FontSize = NestedFontSize;
                Tag = "nested";
            }

            _ = ContentEnd.InsertLineBreak();
            observation.AfterNestedOriginalText = observation.Original.Text;
            observation.AfterNestedOuterText = Text;
            if (observation.FailurePhase != "outer")
            {
                return;
            }

            throw observation.Failure;
        }

        /// <summary>Records the copied empty sibling before its optional user assignment or failure.</summary>
        /// <param name="observation">The requested callback behavior.</param>
        private void InitializeTail(Observation observation)
        {
            observation.Tail = this;
            observation.TailParent = Parent;
            observation.TailOuterParent = observation.Outer?.Parent;
            observation.TailCount = observation.Inlines.Count;
            observation.TailText = Text;
            observation.TailOriginalText = observation.Original.Text;
            observation.TailOuterText = observation.Outer?.Text;
            observation.TailDocumentText = new TextRange(observation.Paragraph.ContentStart, observation.Paragraph.ContentEnd).Text;
            observation.TailStart = ContentStart;
            observation.TailEnd = ContentEnd;
            if (observation.FailurePhase == "tail")
            {
                throw observation.Failure;
            }

            if (observation.ReplaceTailText)
            {
                if (observation.TailPhysicalInsertion)
                {
                    ContentStart.InsertTextInRun("tail");
                }
                else
                {
                    Text = "tail";
                }
            }

            if (observation.FailurePhase is not (TailTextFailure or TailPhysicalFailure))
            {
                return;
            }

            throw observation.Failure;
        }
    }

    /// <summary>Retains callback observations independently for each asynchronous test execution.</summary>
    internal sealed class Observation
    {
        /// <summary>Gets the original prefix owner.</summary>
        public required ObservedRun Original { get; init; }

        /// <summary>Gets the containing paragraph.</summary>
        public required Paragraph Paragraph { get; init; }

        /// <summary>Gets the actual owner of the original inline.</summary>
        public required TextElement Owner { get; init; }

        /// <summary>Gets the owner's live inline collection.</summary>
        public required InlineCollection Inlines { get; init; }

        /// <summary>Gets or sets a value indicating whether nested initialization changes formatting.</summary>
        public bool ChangeNestedFormatting { get; set; }

        /// <summary>Gets or sets a value indicating whether the empty sibling assigns its own text.</summary>
        public bool ReplaceTailText { get; set; }

        /// <summary>Gets or sets a value indicating whether the sibling inserts physical text instead of assigning Text.</summary>
        public bool TailPhysicalInsertion { get; set; }

        /// <summary>Gets or sets the selected failure phase.</summary>
        public string FailurePhase { get; set; } = string.Empty;

        /// <summary>Gets the exact callback exception.</summary>
        public InvalidOperationException Failure { get; } = new("nested end initialization");

        /// <summary>Gets or sets the original trailing shell.</summary>
        public ObservedRun? Outer { get; set; }

        /// <summary>Gets or sets the empty sibling created beyond the pending source.</summary>
        public ObservedRun? Tail { get; set; }

        /// <summary>Gets or sets the new sibling's initialized parent.</summary>
        public object? TailParent { get; set; }

        /// <summary>Gets or sets the outer shell's parent during sibling initialization.</summary>
        public object? TailOuterParent { get; set; }

        /// <summary>Gets or sets the inline count before the nested line break.</summary>
        public int TailCount { get; set; }

        /// <summary>Gets or sets the sibling's effective text during initialization.</summary>
        public string? TailText { get; set; }

        /// <summary>Gets or sets the original's effective text during sibling initialization.</summary>
        public string? TailOriginalText { get; set; }

        /// <summary>Gets or sets the outer shell's effective text during sibling initialization.</summary>
        public string? TailOuterText { get; set; }

        /// <summary>Gets or sets the physical document text before the nested line break.</summary>
        public string? TailDocumentText { get; set; }

        /// <summary>Gets or sets the sibling's initial opening content pointer.</summary>
        public TextPointer? TailStart { get; set; }

        /// <summary>Gets or sets the sibling's initial closing content pointer.</summary>
        public TextPointer? TailEnd { get; set; }

        /// <summary>Gets or sets the original's effective text after the nested operation.</summary>
        public string? AfterNestedOriginalText { get; set; }

        /// <summary>Gets or sets the outer shell's effective text after the nested operation.</summary>
        public string? AfterNestedOuterText { get; set; }
    }
}
