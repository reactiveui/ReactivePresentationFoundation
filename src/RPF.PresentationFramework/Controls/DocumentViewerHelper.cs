// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/documents/DocumentViewerHelper.cs.
using System.Globalization;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Markup;

namespace MS.Internal.Documents;

/// <summary>The search logic that the flow document viewers share: the options of the find tool bar and the rules for where a search starts.</summary>
internal static class DocumentViewerHelper
{
    /// <summary>The caption of the message that reports a search without a match.</summary>
    private const string SearchCompleteTitle = "Find";

    /// <summary>The message that reports a search down without a match.</summary>
    private const string SearchDownCompleteLabel = "Searched to the end of this document. Cannot find '{0}'.";

    /// <summary>The message that reports a search up without a match.</summary>
    private const string SearchUpCompleteLabel = "Searched to the beginning of this document. Cannot find '{0}'.";

    /// <summary>Gets or sets the action that reports a search without a match, with the message and the caption; null shows a message box.</summary>
    internal static Action<string, string>? UnsuccessfulMessageSink { get; set; }

    /// <summary>Runs the search that the options of the find tool bar describe and selects the match.</summary>
    /// <param name="findToolBar">The find tool bar.</param>
    /// <param name="surface">The viewer that is searched.</param>
    /// <returns>The range of the match, or null when nothing was found.</returns>
    internal static TextRange? Find(FindToolBar findToolBar, IFindSurface surface)
    {
        ArgumentNullException.ThrowIfNull(findToolBar);
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.FindSelection is not { } selection)
        {
            return null;
        }

        var flags = GetFlags(findToolBar);
        var culture = GetDocumentCultureInfo(selection.Start.Parent);
        var searchText = findToolBar.SearchText;
        var (contentStart, contentEnd) = GetSearchRange(findToolBar, surface, selection, flags, culture);
        if (contentStart.CompareTo(contentEnd) == 0)
        {
            return null;
        }

        // The range can cross when the search goes up; the engine wants it in document order.
        var forward = contentStart.CompareTo(contentEnd) < 0;
        var result = TextFindEngine.Find(forward ? contentStart : contentEnd, forward ? contentEnd : contentStart, searchText, flags, culture);
        if (result is { IsEmpty: false })
        {
            selection.Select(result.Start, result.End);
        }

        return result;
    }

    /// <summary>Gets the search flags that the options of the find tool bar select.</summary>
    /// <param name="findToolBar">The find tool bar.</param>
    /// <returns>The flags.</returns>
    internal static FindFlags GetFlags(FindToolBar findToolBar)
    {
        var flags = FindFlags.None;
        flags |= findToolBar.SearchUp ? FindFlags.FindInReverse : FindFlags.None;
        flags |= findToolBar.MatchCase ? FindFlags.MatchCase : FindFlags.None;
        flags |= findToolBar.MatchWholeWord ? FindFlags.FindWholeWordsOnly : FindFlags.None;
        flags |= findToolBar.MatchDiacritic ? FindFlags.MatchDiacritics : FindFlags.None;
        flags |= findToolBar.MatchKashida ? FindFlags.MatchKashida : FindFlags.None;
        flags |= findToolBar.MatchAlefHamza ? FindFlags.MatchAlefHamza : FindFlags.None;
        return flags;
    }

    /// <summary>Gets the culture that decides how the text of a document is compared.</summary>
    /// <param name="element">An element of the document.</param>
    /// <returns>The specific culture of the language of the element, or the current culture.</returns>
    internal static CultureInfo GetDocumentCultureInfo(DependencyObject? element)
    {
        if (element?.GetValue(FrameworkElement.LanguageProperty) is XmlLanguage language)
        {
            try
            {
                return language.GetSpecificCulture();
            }
            catch (InvalidOperationException)
            {
                // Someone set a bogus language on the document.
            }
        }

        return CultureInfo.CurrentCulture;
    }

    /// <summary>Shows the message that the search found nothing.</summary>
    /// <param name="findToolBar">The find tool bar.</param>
    internal static void ShowFindUnsuccessfulMessage(FindToolBar findToolBar)
    {
        ArgumentNullException.ThrowIfNull(findToolBar);
        var format = findToolBar.SearchUp ? SearchUpCompleteLabel : SearchDownCompleteLabel;
        var message = string.Format(CultureInfo.CurrentCulture, format, findToolBar.SearchText);
        if (UnsuccessfulMessageSink is { } sink)
        {
            sink(message, SearchCompleteTitle);
            return;
        }

        try
        {
            _ = MessageBox.Show(message, SearchCompleteTitle, MessageBoxButton.OK, MessageBoxImage.Asterisk);
        }
        catch (InvalidOperationException)
        {
            // A message box needs a display; without one a search without a match is silent.
        }
    }

    /// <summary>
    /// Gets where the search starts and ends. An empty selection that is in view searches from the insertion point; one that is out of view searches from the
    /// edge of the view; a selection that matches the search text searches from its end; any other selection searches from its start.
    /// </summary>
    /// <param name="findToolBar">The find tool bar.</param>
    /// <param name="surface">The viewer that is searched.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="flags">The search flags.</param>
    /// <param name="culture">The culture of the document.</param>
    /// <returns>The start and the end of the range to search, which cross when the search goes up.</returns>
    private static (TextPointer Start, TextPointer End) GetSearchRange(FindToolBar findToolBar, IFindSurface surface, TextSelection selection, FindFlags flags, CultureInfo culture)
    {
        var up = findToolBar.SearchUp;
        var documentStart = selection.Start.DocumentStart;
        var documentEnd = selection.Start.DocumentEnd;
        if (selection.IsEmpty)
        {
            return GetEmptySelectionRange(surface, selection.Start, up);
        }

        var current = TextFindEngine.Find(selection.Start, selection.End, findToolBar.SearchText, flags, culture);
        var selected = current?.Start.CompareTo(selection.Start) == 0 && current.End.CompareTo(selection.End) == 0;
        if (selected)
        {
            return up ? (selection.Start, documentStart) : (selection.End, documentEnd);
        }

        return up ? (selection.End, documentStart) : (selection.Start, documentEnd);
    }

    /// <summary>Gets where the search starts and ends when the selection is empty: from the insertion point when it is in view, else from the edge of the view.</summary>
    /// <param name="surface">The viewer that is searched.</param>
    /// <param name="point">The insertion point.</param>
    /// <param name="up">Whether the search goes up.</param>
    /// <returns>The start and the end of the range to search.</returns>
    private static (TextPointer Start, TextPointer End) GetEmptySelectionRange(IFindSurface surface, TextPointer point, bool up)
    {
        var documentStart = point.DocumentStart;
        var documentEnd = point.DocumentEnd;
        var from = surface.IsInView(point) ? point : surface.GetViewAnchor(up);
        if (from is null)
        {
            return (documentStart, documentEnd);
        }

        return up ? (documentStart, from) : (from, documentEnd);
    }
}
