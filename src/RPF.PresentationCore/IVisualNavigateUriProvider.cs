// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation;

/// <summary>Tells a serializer the targets of the links that a visual draws as text, so it can write them with the text.</summary>
public interface IVisualNavigateUriProvider
{
    /// <summary>Gets the target of the link that the text in an area belongs to.</summary>
    /// <param name="bounds">The area that the text takes, in the coordinates of the visual.</param>
    /// <returns>The target of the link, or null when the text is not part of a link.</returns>
    Uri? GetNavigateUri(Rect bounds);
}
