// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The parts of a laid out document that pagination distributes.</summary>
/// <param name="Units">The movable parts in vertical order.</param>
/// <param name="Obstacles">The vertical ranges that a page break must not fall into, as pairs of top and bottom.</param>
/// <param name="Height">The height of the document.</param>
internal sealed record FlowPaginationModel(List<FlowPaginationUnit> Units, List<double> Obstacles, double Height);
