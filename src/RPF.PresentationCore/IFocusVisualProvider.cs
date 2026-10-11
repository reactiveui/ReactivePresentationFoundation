// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Composes an optional detached visual for a renderer's final focus-cue pass.</summary>
public interface IFocusVisualProvider
{
    /// <summary>Creates a noninteractive cue for the current render pass.</summary>
    /// <returns>The cue visual, or null when the current modality or style suppresses it.</returns>
    System.Windows.Media.Visual? CreateFocusVisual();
}
