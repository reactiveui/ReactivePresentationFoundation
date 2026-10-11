// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Composes browser frontend state behind the WPF compatibility surface.</summary>
public sealed partial class WebBrowser
{
    /// <summary>Stores this view's independent presentation state.</summary>
    private readonly RPF.Presentation.BrowserFrontend _frontend;

    /// <summary>Gets the composed frontend for engine-neutral extension methods.</summary>
    internal RPF.Presentation.BrowserFrontend Frontend => _frontend;

    /// <summary>Raises navigation cancellation outside engine processing.</summary>
    /// <param name="uri">The proposed URI.</param>
    /// <param name="mode">The history operation.</param>
    /// <returns>Whether the frontend canceled navigation.</returns>
    internal bool RaiseNavigating(Uri? uri, NavigationMode mode)
    {
        var args = new NavigatingCancelEventArgs(uri, mode, this);
        Navigating?.Invoke(this, args);
        return args.Cancel;
    }

    /// <summary>Raises committed navigation outside engine processing.</summary>
    /// <param name="uri">The committed URI.</param>
    internal void RaiseNavigated(Uri? uri) => Navigated?.Invoke(this, new(uri, null, null, null, this, true));

    /// <summary>Raises load completion outside engine processing.</summary>
    /// <param name="uri">The loaded URI.</param>
    internal void RaiseLoadCompleted(Uri? uri) => LoadCompleted?.Invoke(this, new(uri, null, null, null, this, true));

    /// <summary>Records ownership when the view enters a window tree.</summary>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        _frontend?.CaptureOwnerWindow();
    }

    /// <summary>Converts a supplied navigation URI string.</summary>
    /// <param name="source">The source string.</param>
    /// <returns>The parsed URI.</returns>
    private static Uri ParseSource(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return new(source, UriKind.RelativeOrAbsolute);
    }
}
