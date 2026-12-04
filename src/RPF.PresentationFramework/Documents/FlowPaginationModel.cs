// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A document laid out in one column, as the planner needs it to cut it into pages.</summary>
/// <param name="Units">The lines, table rows and block containers in order.</param>
/// <param name="Obstacles">The top and bottom of each floater and figure, as pairs.</param>
/// <param name="Height">The height of the document.</param>
/// <param name="Figures">The figures with the place the layout gave them.</param>
internal sealed record FlowPaginationModel(List<FlowPaginationUnit> Units, List<double> Obstacles, double Height, List<FlowFigureInfo> Figures)
{
    /// <summary>Gets a value indicating whether the text holds embedded user interface elements, which only the editor that laid the document out can hold.</summary>
    internal bool HasEmbeddedElements { get; init; }
}
