// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Checks that character topology owns text independently of effective property reads.</summary>
public sealed class TextBlockPhysicalRunTests
{
    /// <summary>The interior edit boundary.</summary>
    private const int InteriorOffset = 2;

    /// <summary>The retained trailing anchor.</summary>
    private const int AnchorOffset = 3;

    /// <summary>The original character count.</summary>
    private const int OriginalLength = 4;

    /// <summary>Reads ranges and pointer contexts without accessing the Run.Text getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PhysicalReadsDoNotAccessEffectiveText()
    {
        var run = new GuardedRun { Text = "abcd" };
        var paragraph = new Paragraph(run);
        var document = new FlowDocument(paragraph);
        run.RejectTextReads = true;

        await Assert.That(new TextRange(document.ContentStart, document.ContentEnd).Text).IsEqualTo("abcd\r\n");
        await Assert.That(run.ContentStart.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("abcd");
        await Assert.That(run.ContentStart.GetTextRunLength(LogicalDirection.Forward)).IsEqualTo(OriginalLength);
        await Assert.That(run.ContentStart.GetPositionAtOffset(InteriorOffset)!.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("cd");
        await Assert.That(run.TextReads).IsEqualTo(0);
    }

    /// <summary>Mutates actual physical characters without materializing the effective Text cache.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerEditsDoNotReadEffectiveText()
    {
        var run = new GuardedRun { Text = "abcd" };
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        var anchor = run.ContentStart.GetPositionAtOffset(AnchorOffset, LogicalDirection.Backward)!;
        run.RejectTextReads = true;

        run.ContentStart.GetPositionAtOffset(1)!.InsertTextInRun("!");
        await Assert.That(anchor.GetTextInRun(LogicalDirection.Forward)).IsEqualTo("d");
        await Assert.That(run.ContentStart.GetPositionAtOffset(InteriorOffset)!.DeleteTextInRun(InteriorOffset)).IsEqualTo(InteriorOffset);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("a!d");
        await Assert.That(run.TextReads).IsEqualTo(0);
    }

    /// <summary>Resumes the actual physical continuation after a nested typed assignment in its removal callback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantTextCallbackResumesPhysicalContinuation()
    {
        var run = new CallbackRun { Text = "before" };
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        const string winner = "winner";
        const string outer = "outer";
        List<string> observed = [];
        run.Callback = () =>
        {
            observed.Add(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text);
            run.Callback = null;
            run.Text = winner;
        };

        run.Text = outer;

        await Assert.That(string.Join("|", observed)).IsEqualTo(string.Empty);
        await Assert.That(run.Text).IsEqualTo(outer);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo(outer);
    }

    /// <summary>Retains completed removal when an ordinary replacement's first physical callback throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingTextCallbackRetainsCompletedPhysicalRemoval()
    {
        var run = new CallbackRun { Text = "before" };
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        const string after = "after";
        var failure = new InvalidOperationException("text callback");
        run.Callback = () => throw failure;

        var actual = await Assert.That(() => run.Text = after).Throws<InvalidOperationException>();

        await Assert.That(actual).IsSameReferenceAs(failure);
        await Assert.That(run.Text).IsEqualTo(string.Empty);
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo(string.Empty);
        run.Callback = null;
        run.ContentEnd.InsertTextInRun("!");
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo("!");
    }

    /// <summary>Coerces the outer value and each actual physical removal and insertion.</summary>
    /// <param name="throwing">Whether coercion rejects the assignment.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CoercionReadsPhysicalCharactersAtEachActualMutation(bool throwing)
    {
        const string before = "before";
        var run = new CoercedRun { Text = before };
        var paragraph = new Paragraph(run);
        _ = new FlowDocument(paragraph);
        List<string> observed = [];
        var failure = new InvalidOperationException("coercion");
        run.Coercion = value =>
        {
            observed.Add(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text);
            return throwing ? throw failure : ((string)value!).ToUpperInvariant();
        };
        if (throwing)
        {
            var actual = await Assert.That(() => run.Text = "after").Throws<InvalidOperationException>();
            await Assert.That(actual).IsSameReferenceAs(failure);
        }
        else
        {
            run.Text = "after";
        }

        await Assert.That(string.Join("|", observed)).IsEqualTo(throwing ? before : "before||AFTER");
        await Assert.That(run.Text).IsEqualTo(throwing ? before : "AFTER");
        await Assert.That(new TextRange(paragraph.ContentStart, paragraph.ContentEnd).Text).IsEqualTo(throwing ? before : "AFTER");
    }

    /// <summary>Detects all effective Text reads after fixture construction.</summary>
    public sealed class GuardedRun : Run
    {
        /// <summary>Gets or sets whether effective Text access is forbidden.</summary>
        internal bool RejectTextReads { get; set; }

        /// <summary>Gets the number of forbidden effective Text reads.</summary>
        internal int TextReads { get; private set; }

        /// <inheritdoc/>
#nullable disable annotations
        protected override object GetValueCore(DependencyProperty dp)
#nullable restore annotations
        {
            if (RejectTextReads && dp == TextProperty)
            {
                TextReads++;
                throw new InvalidOperationException("Physical text must not read the effective Text property.");
            }

            return base.GetValueCore(dp);
        }
    }

    /// <summary>Publishes an instance-local text callback.</summary>
    private sealed class CallbackRun : Run
    {
        /// <summary>Registers the text callback.</summary>
        static CallbackRun() => TextProperty.OverrideMetadata(typeof(CallbackRun), new FrameworkPropertyMetadata(string.Empty, static (owner, _) => ((CallbackRun)owner).Callback?.Invoke()));

        /// <summary>Gets or sets the current callback.</summary>
        internal Action? Callback { get; set; }
    }

    /// <summary>Exposes instance-local coercion without replacing the Run content callback.</summary>
    private sealed class CoercedRun : Run
    {
        /// <summary>Registers the coercion callback.</summary>
        static CoercedRun() => TextProperty.OverrideMetadata(typeof(CoercedRun), new FrameworkPropertyMetadata(
            string.Empty,
            null,
            static (owner, value) => ((CoercedRun)owner).Coercion is { } coerce ? coerce(value) : value));

        /// <summary>Gets or sets the current coercion.</summary>
        internal Func<object?, object?>? Coercion { get; set; }
    }
}
