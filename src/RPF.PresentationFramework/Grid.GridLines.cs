// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Grid.cs.
namespace System.Windows.Controls;

/// <content>The grid line renderer that <see cref="ShowGridLines"/> adds to the grid as its last visual child.</content>
public partial class Grid
{
    /// <summary>The renderer of the grid lines while <see cref="ShowGridLines"/> is on and the grid has definitions.</summary>
    private GridLinesRenderer? _gridLinesRenderer;

    /// <summary>Gets the number of visual children: the elements and, while grid lines are shown, the renderer.</summary>
    protected override int VisualChildrenCount => base.VisualChildrenCount + (_gridLinesRenderer is null ? 0 : 1);

    /// <summary>Gets the visual child at the index; the renderer follows the elements.</summary>
    /// <param name="index">The index of the child.</param>
    /// <returns>The element or the grid lines renderer.</returns>
    protected override Visual GetVisualChild(int index)
    {
        return index == base.VisualChildrenCount
            ? _gridLinesRenderer ?? throw new ArgumentOutOfRangeException(nameof(index), index, "Index is out of range.")
            : base.GetVisualChild(index);
    }

    /// <summary>Adds or removes the grid lines renderer so that it follows <see cref="ShowGridLines"/>.</summary>
    /// <returns>The renderer, or null while the grid lines are not shown.</returns>
    private GridLinesRenderer? EnsureGridLinesRenderer()
    {
        if (ShowGridLines && _gridLinesRenderer is null)
        {
            _gridLinesRenderer = new();
            AddVisualChild(_gridLinesRenderer);
        }

        if (!ShowGridLines && _gridLinesRenderer is not null)
        {
            var renderer = _gridLinesRenderer;
            _gridLinesRenderer = null;
            RemoveVisualChild(renderer);
        }

        return _gridLinesRenderer;
    }

    /// <summary>Draws the dashed grid lines at the offsets of the definitions.</summary>
    internal sealed class GridLinesRenderer : DrawingVisual
    {
        /// <summary>The length of one dash and of one gap.</summary>
        private const double DashLength = 4.0;

        /// <summary>The thickness of the lines.</summary>
        private const double PenWidth = 1.0;

        /// <summary>The pen that draws the first dash of every period.</summary>
        private static readonly Pen OddDashPen = CreateDashPen(Brushes.Blue, 0);

        /// <summary>The pen that draws the second dash of every period.</summary>
        private static readonly Pen EvenDashPen = CreateDashPen(Brushes.Yellow, DashLength);

        /// <summary>Redraws the lines for the current offsets of the owning grid.</summary>
        /// <param name="boundsSize">The size of the render bounds.</param>
        internal void UpdateRenderBounds(Size boundsSize)
        {
            using var drawingContext = RenderOpen();
            if (VisualTreeHelper.GetParent(this) is not Grid { ShowGridLines: true } grid)
            {
                return;
            }

            for (var i = 1; i < grid.DefinitionsU.Length; ++i)
            {
                var offset = grid.DefinitionsU[i].FinalOffset;
                DrawGridLine(drawingContext, new(offset, 0.0), new(offset, boundsSize.Height));
            }

            for (var i = 1; i < grid.DefinitionsV.Length; ++i)
            {
                var offset = grid.DefinitionsV[i].FinalOffset;
                DrawGridLine(drawingContext, new(0.0, offset), new(boundsSize.Width, offset));
            }
        }

        /// <summary>Creates a frozen dashed pen.</summary>
        /// <param name="brush">The brush of the line.</param>
        /// <param name="dashOffset">The offset into the dash pattern.</param>
        /// <returns>The pen.</returns>
        private static Pen CreateDashPen(Brush brush, double dashOffset)
        {
            var pen = new Pen(brush, PenWidth)
            {
                DashStyle = new([DashLength, DashLength], dashOffset),
                DashCap = PenLineCap.Flat,
            };
            pen.Freeze();
            return pen;
        }

        /// <summary>Draws one line in both pens, so that it shows on any background.</summary>
        /// <param name="drawingContext">The target.</param>
        /// <param name="start">The first point.</param>
        /// <param name="end">The second point.</param>
        private static void DrawGridLine(DrawingContext drawingContext, Point start, Point end)
        {
            drawingContext.DrawLine(OddDashPen, start, end);
            drawingContext.DrawLine(EvenDashPen, start, end);
        }
    }
}
