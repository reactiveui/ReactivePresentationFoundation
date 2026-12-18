// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A document laid out in one column, as the planner needs it to cut it into pages.</summary>
/// <param name="Units">The lines, table rows and block containers in order.</param>
/// <param name="Obstacles">The floaters and figures.</param>
/// <param name="Height">The height of the document.</param>
/// <param name="Figures">The figures with the place the layout gave them.</param>
internal sealed record FlowPaginationModel(List<FlowPaginationUnit> Units, List<FlowObstacle> Obstacles, double Height, List<FlowFigureInfo> Figures)
{
    /// <summary>Stores whether a later model took the lists and units of this model over.</summary>
    private bool _takenOver;

    /// <summary>Gets a value indicating whether the text holds embedded user interface elements, which only the editor that laid the document out can hold.</summary>
    internal bool HasEmbeddedElements { get; init; }

    /// <summary>Gets the index of the first unit of each top level block, followed by the number of units, or null when the boxes of the document are not one for each top level block.</summary>
    internal int[]? BlockUnitStarts { get; init; }

    /// <summary>Gets the index of the first obstacle of each top level block, followed by the number of obstacles, or null when <see cref="BlockUnitStarts"/> is null.</summary>
    internal int[]? BlockObstacleStarts { get; init; }

    /// <summary>Gets the index of the first figure of each top level block, followed by the number of figures, or null when <see cref="BlockUnitStarts"/> is null.</summary>
    internal int[]? BlockFigureStarts { get; init; }

    /// <summary>Gets a value indicating whether a top level block without units hands a forced break on to the block after it, so that the units of a block depend on the block before it.</summary>
    internal bool CarriesBreaks { get; init; }

    /// <summary>Gets the layout that the model describes, which a later layout of the same editor can name as the one it took blocks from.</summary>
    internal object? Layout { get; init; }

    /// <summary>Gets a value indicating whether a later model took the lists and units of this model over, so that this model must not be used again.</summary>
    internal bool IsTakenOver => _takenOver;

    /// <summary>Marks the model as taken over by a later model, which changed its lists and units.</summary>
    internal void TakeOver() => _takenOver = true;

    /// <summary>Gives every unit the values of the description of the layout back, after a plan changed some of them, so that the model can be cut again.</summary>
    internal void Restore()
    {
        var units = Units;
        for (var index = 0; index < units.Count; index++)
        {
            units[index].Restore();
        }
    }
}
