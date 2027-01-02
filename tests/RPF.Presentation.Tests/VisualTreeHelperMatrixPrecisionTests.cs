// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks matrix representation effects on native visual hit bounds.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class VisualTreeHelperMatrixPrecisionTests
{
    /// <summary>A setter-built matrix can produce different large-offset hit bounds.</summary>
    /// <param name="setterBuilt">Whether the matrix is modified with a zero off-diagonal setter.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SetterBuiltMatrixAffectsRoundedBounds(bool setterBuilt)
    {
        const double LargeOffset = 1e16;
        const double Position = 0.75;
        const double LocalEdge = 2;
        const double QueryY = 0.25;
        var matrix = new Matrix(1, 0, 0, 1, LargeOffset, 0);
        if (setterBuilt)
        {
            matrix.M12 = 0;
        }

        var transform = new MatrixTransform(matrix);
        transform.Freeze();
        var child = new DrawingVisual { Transform = transform };
        using (var context = child.RenderOpen())
        {
            context.DrawRectangle(Brushes.Red, null, new(Position, 0, Position, 1));
        }

        var root = new ContainerVisual();
        _ = root.Children.Add(child);
        var filters = 0;
        VisualTreeHelper.HitTest(
            root,
            _ =>
            {
                filters++;
                return HitTestFilterBehavior.ContinueSkipSelfAndChildren;
            },
            static _ => HitTestResultBehavior.Continue,
            new PointHitTestParameters(new Point(LargeOffset + LocalEdge, QueryY)));

        await Assert.That(transform.IsFrozen).IsTrue();
        await Assert.That(filters).IsEqualTo(setterBuilt ? 1 : 0);
    }
}
