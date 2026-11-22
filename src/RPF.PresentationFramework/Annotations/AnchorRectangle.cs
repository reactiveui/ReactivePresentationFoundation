// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Annotations;

/// <summary>A rectangle that the text of an anchor covers on a page.</summary>
/// <param name="Page">The index of the page; 0 for a flow document.</param>
/// <param name="Bounds">The rectangle.</param>
internal readonly record struct AnchorRectangle(int Page, Rect Bounds);
