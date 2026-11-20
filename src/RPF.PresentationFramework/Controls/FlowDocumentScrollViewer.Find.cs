// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/FlowDocumentScrollViewer.cs.
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>The find tool bar of the viewer.</content>
public partial class FlowDocumentScrollViewer
{
    /// <summary>Stores the controller of the find tool bar.</summary>
    private FindToolBarController? _find;

    /// <summary>Gets the controller of the find tool bar.</summary>
    internal FindToolBarController FindController => _find ??= new(FindSurface, ShowToolBarWithFind);

    /// <summary>Gets the face that the find tool bar searches.</summary>
    internal IFindSurface FindSurface => field ??= new ScrollFindSurface(this);

    /// <summary>Handles the Find command: shows the find tool bar, or hides it.</summary>
    protected virtual void OnFindCommand() => FindController.OnFindCommand();

    /// <summary>Shows the tool bar while the find tool bar is shown, because the find tool bar is part of the tool bar, and restores its visibility after.</summary>
    /// <param name="enable">Whether the find tool bar is shown.</param>
    private void ShowToolBarWithFind(bool enable)
    {
        if (IsToolBarVisible)
        {
            return;
        }

        _toolBarHost?.Visibility = enable ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Handles Escape and F3 of the find tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleFindKey(KeyEventArgs e) => FindController.OnKeyDown(e);

    /// <summary>The face of a scroll viewer that the find tool bar searches.</summary>
    /// <param name="owner">The viewer.</param>
    private sealed class ScrollFindSurface(FlowDocumentScrollViewer owner) : IFindSurface
    {
        /// <inheritdoc/>
        public TextSelection? FindSelection => owner.Selection;

        /// <inheritdoc/>
        public bool IsInView(TextPointer position) => true;

        /// <inheritdoc/>
        public TextPointer? GetViewAnchor(bool searchUp) => null;

        /// <inheritdoc/>
        public void ShowFindResult(TextRange result) => owner._host.EnsureCaretVisible();

        /// <inheritdoc/>
        public void FocusForFind() => _ = owner._host.Focus();
    }
}
