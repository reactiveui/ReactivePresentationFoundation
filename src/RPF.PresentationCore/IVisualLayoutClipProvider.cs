// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Supplies a cached layout clip to rendering and input hosts.</summary>
public interface IVisualLayoutClipProvider
{
    /// <summary>Gets the clip in element coordinates, or null when layout does not clip.</summary>
    System.Windows.Rect? LayoutClip { get; }
}
