// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>The marker of one list item: the symbol or number and where it is drawn.</summary>
/// <param name="Style">The marker style of the list.</param>
/// <param name="Text">The text of a numbered marker, or an empty string for a symbol.</param>
/// <param name="Bounds">The rectangle the marker occupies in document coordinates.</param>
internal readonly record struct FlowListMarker(TextMarkerStyle Style, string Text, Rect Bounds);
