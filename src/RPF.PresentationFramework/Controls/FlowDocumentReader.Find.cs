// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/FlowDocumentReader.cs.
using System.Windows.Documents;
using System.Windows.Input;
using MS.Internal.Documents;

namespace System.Windows.Controls;

/// <content>The find tool bar of the reader, which searches the viewer of the current viewing mode.</content>
public partial class FlowDocumentReader
{
    /// <summary>The name of the template part that holds the find tool bar.</summary>
    private const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>Stores the controller of the find tool bar.</summary>
    private FindToolBarController? _find;

    /// <summary>Gets the controller of the find tool bar.</summary>
    internal FindToolBarController FindController => _find ??= new(new ReaderFindSurface(this));

    /// <summary>Handles the Find command: shows the find tool bar, or hides it.</summary>
    protected virtual void OnFindCommand() => FindController.OnFindCommand();

    /// <summary>Handles a change of <see cref="IsFindEnabled"/>: the find tool bar closes when find is no longer possible.</summary>
    /// <param name="d">The reader.</param>
    /// <param name="e">The change.</param>
    private static void OnIsFindEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((FlowDocumentReader)d).FindController.CloseIfUnavailable();
        CommandManager.InvalidateRequerySuggested();
    }

    /// <summary>Handles Escape and F3 of the find tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleFindKey(KeyEventArgs e) => FindController.OnKeyDown(e);

    /// <summary>The face of a reader that the find tool bar searches: the viewer of the current viewing mode.</summary>
    /// <param name="owner">The reader.</param>
    private sealed class ReaderFindSurface(FlowDocumentReader owner) : IFindSurface
    {
        /// <inheritdoc/>
        public TextSelection? FindSelection => owner.IsFindEnabled ? Active.FindSelection : null;

        /// <summary>Gets the face of the viewer of the current viewing mode.</summary>
        private IFindSurface Active => owner._active is ReaderScrollViewer ? owner.ScrollViewer.FindSurface : owner.PageViewer.FindSurface;

        /// <inheritdoc/>
        public bool IsInView(TextPointer position) => Active.IsInView(position);

        /// <inheritdoc/>
        public TextPointer? GetViewAnchor(bool searchUp) => Active.GetViewAnchor(searchUp);

        /// <inheritdoc/>
        public void ShowFindResult(TextRange result) => Active.ShowFindResult(result);

        /// <inheritdoc/>
        public void FocusForFind() => Active.FocusForFind();
    }
}
