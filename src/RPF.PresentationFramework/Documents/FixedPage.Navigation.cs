// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedPage.cs.
using System.Windows.Markup;
using System.Windows.Navigation;
using MS.Internal.Utility;

namespace System.Windows.Documents;

/// <content>Link resolution and element lookup for navigation inside fixed documents.</content>
public sealed partial class FixedPage
{
    /// <summary>Gets or sets the URI of the start part of the document sequence that contains this page.</summary>
    internal string? StartPartUriString { get; set; }

    /// <summary>Resolves a link destination; relative links with a fragment point at the start part of the document.</summary>
    /// <param name="element">The element that carries the link.</param>
    /// <param name="inputUri">The absolute or relative destination.</param>
    /// <returns>The absolute destination, or null when there is none.</returns>
    internal static Uri? GetLinkUri(IInputElement element, Uri? inputUri)
    {
        var dpo = (DependencyObject)element;
        if (inputUri is null)
        {
            return null;
        }

        // The fragment is removed first so that it is not escaped when a file URI is made absolute.
        var fragment = BindUriHelper.GetFragmentWithMarker(inputUri);
        if (fragment.Length != 0)
        {
            var inputString = inputUri.ToString();
            inputUri = new(inputString[..inputString.IndexOf('#', StringComparison.Ordinal)], UriKind.RelativeOrAbsolute);

            // Only a relative link can point into the package that holds the page.
            if (!inputUri.IsAbsoluteUri && GetStartPartUriString(dpo) is { } startPart)
            {
                inputUri = new(startPart, UriKind.RelativeOrAbsolute);
            }
        }

        var absoluteUri = BindUriHelper.GetUriToNavigate(dpo, BaseUriHelper.GetBaseUri(dpo), inputUri);
        return fragment.Length != 0 ? new($"{absoluteUri}{fragment}", UriKind.RelativeOrAbsolute) : absoluteUri;
    }

    /// <inheritdoc/>
    void IFixedNavigate.Navigate(string elementID) => FixedHyperLink.NavigateToElement(this, elementID);

    /// <inheritdoc/>
    UIElement? IFixedNavigate.FindElementByID(string elementID, out FixedPage rootFixedPage)
    {
        rootFixedPage = this;
        var elementCollection = Children;
        for (int i = 0, n = elementCollection.Count; i < n; i++)
        {
            if (LogicalTreeHelper.FindLogicalNode(elementCollection[i], elementID) is { } node)
            {
                return node as UIElement;
            }
        }

        return null;
    }

    /// <summary>Finds the start part URI of the fixed document sequence that contains the element, caching it on the page.</summary>
    /// <param name="current">The element to start from.</param>
    /// <returns>The start part URI string, or null when the page is not in a document sequence.</returns>
    private static string? GetStartPartUriString(DependencyObject current)
    {
        var fixedPage = FindOwningPage(current);
        if (fixedPage is null)
        {
            return null;
        }

        fixedPage.StartPartUriString ??= FindSequenceStartPart(current) ?? string.Empty;

        return fixedPage.StartPartUriString.Length == 0 ? null : fixedPage.StartPartUriString;
    }

    /// <summary>Finds the page that is the element or its nearest inheritance ancestor.</summary>
    /// <param name="current">The element to start from.</param>
    /// <returns>The page, or null.</returns>
    private static FixedPage? FindOwningPage(DependencyObject? current)
    {
        for (var obj = current; obj is not null; obj = GetInheritanceParent(obj))
        {
            if (obj is FixedPage page)
            {
                return page;
            }
        }

        return null;
    }

    /// <summary>Returns the visual parent of a visual, or the logical parent of other objects.</summary>
    /// <param name="obj">The object.</param>
    /// <returns>The parent, or null.</returns>
    private static DependencyObject? GetInheritanceParent(DependencyObject obj) =>
        obj is Visual && VisualTreeHelper.GetParent(obj) is { } visualParent ? visualParent : LogicalTreeHelper.GetParent(obj);

    /// <summary>Walks the logical tree to the document sequence and reads its URI without the fragment.</summary>
    /// <param name="current">The element to start from.</param>
    /// <returns>The start part URI string, or null when there is no sequence or it has no URI.</returns>
    private static string? FindSequenceStartPart(DependencyObject current)
    {
        for (var parent = LogicalTreeHelper.GetParent(current); parent is not null; parent = LogicalTreeHelper.GetParent(parent))
        {
            if (parent is FixedDocumentSequence sequence)
            {
                return ((IUriContext)sequence).BaseUri is { } startPartUri ? StripFragment(startPartUri.ToString()) : null;
            }
        }

        return null;
    }

    /// <summary>Removes a trailing fragment from a URI string.</summary>
    /// <param name="uri">The URI string.</param>
    /// <returns>The string up to the first number sign.</returns>
    private static string StripFragment(string uri)
    {
        var index = uri.IndexOf('#', StringComparison.Ordinal);
        return index < 0 ? uri : uri[..index];
    }
}
