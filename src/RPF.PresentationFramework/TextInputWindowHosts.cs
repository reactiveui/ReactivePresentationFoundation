// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Finds the native window that a text control tells about its text: the host of its <see cref="Window"/>, or the window of its <see cref="HwndSource"/>.</summary>
internal static class TextInputWindowHosts
{
    /// <summary>Finds the input method host of the window that shows an element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The host, or null when the element is in no window with an input method.</returns>
    internal static ITextInputWindowHost? Find(Visual element) => Find(element, out _);

    /// <summary>Finds the input method host of the window that shows an element, and the visual whose coordinates the host takes.</summary>
    /// <param name="element">The element.</param>
    /// <param name="root">The <see cref="Window"/>, or the root visual of the source; null when there is no host.</param>
    /// <returns>The host, or null when the element is in no window with an input method.</returns>
    internal static ITextInputWindowHost? Find(Visual element, out Visual? root)
    {
        if (Window.GetWindow(element) is { } window)
        {
            var host = window.NativeHost as ITextInputWindowHost;
            root = host is null ? null : window;
            return host;
        }

        if (PresentationSource.FromVisual(element) is HwndSource { NativeWindow: ITextInputWindowHost sourceHost, RootVisual: { } sourceRoot })
        {
            root = sourceRoot;
            return sourceHost;
        }

        root = null;
        return null;
    }

    /// <summary>Converts a rectangle of an element to the coordinates of the window that shows it.</summary>
    /// <param name="element">The element.</param>
    /// <param name="root">The visual that <see cref="Find(Visual, out Visual?)"/> gave.</param>
    /// <param name="bounds">The rectangle in the coordinates of the element.</param>
    /// <returns>The rectangle in the coordinates of the root.</returns>
    internal static Rect ToRoot(Visual element, Visual root, Rect bounds) =>
        ReferenceEquals(element, root) ? bounds : element.TransformToAncestor(root).TransformBounds(bounds);
}
