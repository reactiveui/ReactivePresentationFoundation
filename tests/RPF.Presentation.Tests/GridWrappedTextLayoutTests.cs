// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks layout convergence when a grid remeasures wrapped text.</summary>
[NotInParallel]
public sealed class GridWrappedTextLayoutTests
{
    /// <summary>The available width of the measured grid.</summary>
    private const double Width = 120;

    /// <summary>The available height of the measured grid.</summary>
    private const double Height = 200;

    /// <summary>Publishing a computed baseline during star-track measurement does not keep layout dirty.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WrappedTextInStarColumnSettlesLayout()
    {
        var previous = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
        var grid = new Grid();
        try
        {
            grid.ColumnDefinitions.Add(new());
            var text = new TextBlock
            {
                Text = "A long description wraps across multiple lines when the grid resolves its star column.",
                TextWrapping = TextWrapping.Wrap,
            };
            _ = grid.Children.Add(text);
            var size = new Size(Width, Height);
            grid.Measure(size);
            await Assert.That(grid.IsMeasureValid).IsTrue();
            await Assert.That(text.IsMeasureValid).IsTrue();
            grid.Arrange(new(default(Point), size));
            grid.UpdateLayout();
            await Assert.That(grid.IsMeasureValid).IsTrue();
            await Assert.That(grid.IsArrangeValid).IsTrue();
            text.BaselineOffset = Height;
            await Assert.That(text.IsMeasureValid).IsFalse();
        }
        finally
        {
            grid.Children.Clear();
            grid.UpdateLayout();
            TextServices.Measurer = previous;
        }
    }
}
