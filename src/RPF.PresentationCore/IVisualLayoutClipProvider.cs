// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Supplies a cached layout clip to rendering and input hosts.</summary>
public interface IVisualLayoutClipProvider
{
    /// <summary>Gets the clip in element coordinates, or null when layout does not clip.</summary>
    System.Windows.Rect? LayoutClip { get; }

    /// <summary>Gets a custom provider clip to apply alongside the visual's retained geometry.</summary>
    /// <param name="visual">The visual whose provider is queried.</param>
    /// <returns>The supplemental provider rectangle, if any.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="visual"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The calling thread does not own the visual.</exception>
    /// <remarks>This RPF extension omits the built-in framework provider rectangle because the layout clip is retained by the visual.</remarks>
    static System.Windows.Rect? GetSupplementalLayoutClip(System.Windows.Media.Visual visual)
    {
        ArgumentNullException.ThrowIfNull(visual);
        visual.VerifyAccess();
        if (visual is not IVisualLayoutClipProvider provider)
        {
            return null;
        }

        return visual is System.Windows.UIElement element ? element.ReadSupplementalLayoutClip(provider) : provider.LayoutClip;
    }
}
