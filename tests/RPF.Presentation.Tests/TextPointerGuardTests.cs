// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies public guard order and buffered text extraction.</summary>
public sealed class TextPointerGuardTests
{
    /// <summary>Verifies buffer guards run only after direction and adjacent text checks.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task BufferedTextChecksDirectionBeforeBufferAndSkipsEmptyContext()
    {
        const LogicalDirection invalidDirection = (LogicalDirection)42;
        FlowDocument document = new(new Paragraph(new Run("abc")));
        var pointer = document.ContentStart;
        await Assert.That(() => pointer.GetTextInRun(invalidDirection, null!, -1, -1)).Throws<InvalidEnumArgumentException>();
        await Assert.That(pointer.GetTextInRun(LogicalDirection.Forward, null!, -1, -1)).IsEqualTo(0);
        await Assert.That(document.ContentEnd.GetTextInRun(LogicalDirection.Forward, null!, int.MaxValue, int.MaxValue)).IsEqualTo(0);
    }

    /// <summary>Verifies null buffers precede range guards and invalid ranges have no parameter name.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AdjacentTextValidatesBufferAndRange()
    {
        Run run = new("abc");
        FlowDocument document = new(new Paragraph(run));
        var pointer = run.ContentStart;
        var missingBuffer = CaptureArgument(() => pointer.GetTextInRun(LogicalDirection.Forward, null!, -1, -1));
        var invalidStart = CaptureArgument(() => pointer.GetTextInRun(LogicalDirection.Forward, [], -1, 0));
        var invalidCount = CaptureArgument(() => pointer.GetTextInRun(LogicalDirection.Forward, [], 0, -1));
        var excessCount = CaptureArgument(() => pointer.GetTextInRun(LogicalDirection.Forward, [], 0, 1));
        await Assert.That(missingBuffer).IsTypeOf<ArgumentNullException>();
        await Assert.That(missingBuffer.ParamName).IsEqualTo("textBuffer");
        await Assert.That(invalidStart.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(invalidStart.ParamName).IsNull();
        await Assert.That(invalidCount.ParamName).IsNull();
        await Assert.That(excessCount.ParamName).IsNull();
        await Assert.That(pointer.IsInSameDocument(document.ContentStart)).IsTrue();
    }

    /// <summary>Verifies reverse copying returns the nearest text in natural order.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReverseBufferCopyUsesNearestCharacters()
    {
        const int destinationOffset = 1;
        const int copyCount = 2;
        Run run = new("abcd");
        FlowDocument document = new(new Paragraph(run));
        char[] buffer = "----".ToCharArray();
        var copied = run.ContentEnd.GetTextInRun(LogicalDirection.Backward, buffer, destinationOffset, copyCount);
        await Assert.That(copied).IsEqualTo(copyCount);
        await Assert.That(new string(buffer)).IsEqualTo("-cd-");
        await Assert.That(run.ContentEnd.GetTextRunLength(LogicalDirection.Backward)).IsEqualTo("abcd".Length);
        await Assert.That(document.ContentStart.GetTextRunLength(LogicalDirection.Forward)).IsEqualTo(0);
    }

    /// <summary>Verifies null argument names and foreign document exception shape.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task PointerGuardsPreservePublicArgumentNames()
    {
        FlowDocument first = new();
        FlowDocument second = new();
        var compareNull = CaptureArgument(() => first.ContentStart.CompareTo(null!));
        var sameNull = CaptureArgument(() => first.ContentStart.IsInSameDocument(null!));
        var foreign = CaptureArgument(() => first.ContentStart.CompareTo(second.ContentStart));
        await Assert.That(compareNull).IsTypeOf<ArgumentNullException>();
        await Assert.That(compareNull.ParamName).IsEqualTo("position");
        await Assert.That(sameNull).IsTypeOf<ArgumentNullException>();
        await Assert.That(sameNull.ParamName).IsEqualTo("textPosition");
        await Assert.That(foreign.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(foreign.ParamName).IsNull();
        await Assert.That(first.ContentStart.IsInSameDocument(second.ContentStart)).IsFalse();
    }

    /// <summary>Captures the exact argument exception for public contract checks.</summary>
    /// <param name="action">The operation expected to fail.</param>
    /// <returns>The captured exception.</returns>
    private static ArgumentException CaptureArgument(Action action)
    {
        try
        {
            action();
        }
        catch (ArgumentException exception)
        {
            return exception;
        }

        throw new InvalidOperationException("The operation did not throw an argument exception.");
    }
}
