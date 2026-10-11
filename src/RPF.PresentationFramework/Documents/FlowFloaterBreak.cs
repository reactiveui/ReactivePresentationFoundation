// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Where the planner cut a floater that did not fit its column: the next layout makes the rest of the floater a piece of its own at the top of the next column.</summary>
/// <param name="Floater">The ordinal of the floater among the floaters of the document, in document order.</param>
/// <param name="Offset">The number of UTF-16 units from the start of the content of the floater to the first line of the piece that follows the cut.</param>
/// <param name="Boundary">The top of the margin box of the piece that follows the cut, in the coordinates of the document laid out in one column.</param>
/// <param name="Block">The index of the top level block that holds the anchor of the floater.</param>
/// <param name="At">The coordinate at which the planner cut the floater, which tells in which column the cut was made.</param>
internal readonly record struct FlowFloaterBreak(int Floater, int Offset, double Boundary, int Block, double At = 0);
