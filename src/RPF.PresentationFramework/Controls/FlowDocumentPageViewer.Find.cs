// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/SinglePageViewer.cs.
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>The find tool bar of the viewer.</content>
public partial class FlowDocumentPageViewer
{
    /// <summary>The name of the template part that holds the find tool bar.</summary>
    private const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>Stores the controller of the find tool bar.</summary>
    private FindToolBarController? _find;

    /// <summary>Gets the controller of the find tool bar.</summary>
    internal FindToolBarController FindController => _find ??= new(FindSurface);

    /// <summary>Gets the face that the find tool bar searches.</summary>
    internal IFindSurface FindSurface => field ??= new PageFindSurface(this);

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        FindController.SetHost(GetTemplateChild(FindToolBarHostName) as Decorator);
    }

    /// <inheritdoc/>
    protected override void OnDocumentChanged()
    {
        base.OnDocumentChanged();
        FindController.CloseIfUnavailable();
    }

    /// <summary>Handles the Find command: shows the find tool bar, or hides it.</summary>
    protected virtual void OnFindCommand() => FindController.OnFindCommand();

    /// <summary>Handles Escape and F3 of the find tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleFindKey(KeyEventArgs e) => FindController.OnKeyDown(e);

    /// <summary>Gets the paginator of the document, when it can say where a position is.</summary>
    /// <returns>The paginator, or null.</returns>
    private DynamicDocumentPaginator? GetDynamicPaginator() => Document?.DocumentPaginator as DynamicDocumentPaginator;

    /// <summary>The face of a page viewer that the find tool bar searches.</summary>
    /// <param name="owner">The viewer.</param>
    private sealed class PageFindSurface(FlowDocumentPageViewer owner) : IFindSurface
    {
        /// <inheritdoc/>
        public TextSelection? FindSelection => owner.Selection;

        /// <inheritdoc/>
        public bool IsInView(TextPointer position)
        {
            if (owner.GetDynamicPaginator() is not { } paginator)
            {
                return false;
            }

            var page = paginator.GetPageNumber(position) + 1;
            return page >= owner.MasterPageNumber && page < owner.MasterPageNumber + owner.PageViews.Count;
        }

        /// <inheritdoc/>
        public TextPointer? GetViewAnchor(bool searchUp)
        {
            if (owner.GetDynamicPaginator() is not { } paginator || owner.PageViews.Count == 0)
            {
                return null;
            }

            // The search goes from the first visible page down, and up from the page behind the last visible one.
            var views = owner.PageViews;
            if (!searchUp)
            {
                return paginator.GetPagePosition(views[0].DocumentPage) as TextPointer;
            }

            var next = owner.MasterPageNumber - 1 + views.Count;
            return next < paginator.PageCount ? paginator.GetPagePosition(paginator.GetPage(next)) as TextPointer : null;
        }

        /// <inheritdoc/>
        public void ShowFindResult(TextRange result)
        {
            if (owner.GetDynamicPaginator() is not { } paginator)
            {
                return;
            }

            owner.GoToPage(paginator.GetPageNumber(result.Start) + 1);
        }

        /// <inheritdoc/>
        public void FocusForFind() => _ = owner.Focus();
    }
}
