// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies the print dialog settings and the ink presenter and event argument types.</summary>
public sealed class PrintDialogAndInkTests
{
    /// <summary>A page number used by tests.</summary>
    private const int LastPage = 5;

    /// <summary>A lower page number used by tests.</summary>
    private const int FirstPage = 2;

    /// <summary>The default maximum page.</summary>
    private const uint DefaultMax = 9999;

    /// <summary>Verifies defaults and page range normalisation.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task PrintDialogPageRange()
    {
        PrintDialog dialog = new();
        await Assert.That(dialog.PageRangeSelection).IsEqualTo(PageRangeSelection.AllPages);
        await Assert.That(dialog.MinPage).IsEqualTo(1U);
        await Assert.That(dialog.MaxPage).IsEqualTo(DefaultMax);

        dialog.PageRange = new(LastPage, FirstPage);
        await Assert.That(dialog.PageRange.PageFrom).IsEqualTo(FirstPage);
        await Assert.That(dialog.PageRange.PageTo).IsEqualTo(LastPage);
        await Assert.That(() => dialog.PageRange = new(0, 1)).Throws<ArgumentException>();
        await Assert.That(dialog.ShowDialog()).IsNotEqualTo(true);
        await Assert.That(dialog.PrintTicket).IsNotNull();
    }

    /// <summary>Verifies the presenter owns a strokes collection that cannot be null.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task InkPresenterStrokes()
    {
        InkPresenter presenter = new();
        await Assert.That(presenter.Strokes).IsNotNull();
        await Assert.That(() => presenter.Strokes = null!).Throws<ArgumentNullException>();
        await Assert.That(() => presenter.DetachVisuals(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the collected and gesture arguments validate their inputs.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task EventArgsValidateInputs()
    {
        await Assert.That(static () => new InkCanvasStrokeCollectedEventArgs(null!)).Throws<ArgumentNullException>();
        await Assert.That(static () => new InkCanvasGestureEventArgs([], [])).Throws<ArgumentException>();
    }
}
