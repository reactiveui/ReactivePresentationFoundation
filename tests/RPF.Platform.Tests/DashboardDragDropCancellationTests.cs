// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using OperationsDashboard.App;

namespace RPF.Platform.Tests;

/// <summary>Checks the actual showcase gesture through native dispatcher cancellation paths.</summary>
[NotInParallel]
public sealed class DashboardDragDropCancellationTests
{
    /// <summary>The initial pointer position within the source.</summary>
    private static readonly Point PressPosition = new(2, 2);

    /// <summary>A position beyond the source bounds.</summary>
    private static readonly Point MovedPosition = new(100, 100);

    /// <summary>A position beyond the workspace bounds.</summary>
    private static readonly Point OutsidePosition = new(1000, 1000);

    /// <summary>Native cancellation and deactivation release capture and prevent a stale source gesture.</summary>
    /// <param name="deactivate">Whether to simulate native deactivation instead of pointer cancellation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DispatcherCancellationDisarmsShowcase(bool deactivate)
    {
        var transfers = 0;
        var window = new DragDropWindow((_, _) =>
        {
            transfers++;
            return DragDropEffects.None;
        });
        var panel = (StackPanel)((ScrollViewer)window.Content).Content;
        var source = (Border)panel.Children[3];
        var input = new WindowInputDispatcher(source);
        source.DispatchPointerPressed(PressPosition);
        await Assert.That(Mouse.Captured).IsSameReferenceAs(source);
        if (deactivate)
        {
            input.Deactivate();
        }
        else
        {
            input.PointerCanceled();
        }

        await Assert.That(Mouse.Captured).IsNull();
        panel.DispatchPointerPressed(OutsidePosition);
        source.DispatchPointerMoved(MovedPosition);
        await Assert.That(transfers).IsEqualTo(0);
        panel.DispatchPointerReleased(OutsidePosition);
        source.DispatchPointerPressed(PressPosition);
        source.DispatchPointerMoved(MovedPosition);
        await Assert.That(transfers).IsEqualTo(1);
        source.DispatchPointerReleased(MovedPosition);
        window.Close();
    }
}
