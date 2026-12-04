// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/AppModel/RequestStatusBarUpdateEventArgs.cs.
namespace MS.Internal.AppModel;

/// <summary>Asks the host of a document to show text in its status bar, as a hyperlink does for its destination while the pointer is over it.</summary>
internal sealed class RequestSetStatusBarEventArgs : RoutedEventArgs
{
    /// <summary>Initializes a new instance of the <see cref="RequestSetStatusBarEventArgs"/> class for a text.</summary>
    /// <param name="text">The text to show.</param>
    internal RequestSetStatusBarEventArgs(string text)
        : base(System.Windows.Documents.Hyperlink.RequestSetStatusBarEvent) => Text = text;

    /// <summary>Initializes a new instance of the <see cref="RequestSetStatusBarEventArgs"/> class for a destination.</summary>
    /// <param name="targetUri">The destination to show, or null to clear the status bar.</param>
    internal RequestSetStatusBarEventArgs(Uri? targetUri)
        : base(System.Windows.Documents.Hyperlink.RequestSetStatusBarEvent) => Text = UriToText(targetUri);

    /// <summary>Gets a request that clears the status bar.</summary>
    internal static RequestSetStatusBarEventArgs Clear => new(string.Empty);

    /// <summary>Gets the text to show.</summary>
    internal string Text { get; }

    /// <summary>Converts a destination to the text that the status bar shows.</summary>
    /// <param name="targetUri">The destination, or null.</param>
    /// <returns>The unescaped address of an absolute destination, the original text of a relative one, and the empty text for null.</returns>
    private static string UriToText(Uri? targetUri)
    {
        if (targetUri is null)
        {
            return string.Empty;
        }

        return targetUri.IsAbsoluteUri ? targetUri.GetComponents(UriComponents.AbsoluteUri, UriFormat.SafeUnescaped) : targetUri.OriginalString;
    }
}
