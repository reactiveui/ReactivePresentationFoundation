// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/SinglePageViewer.cs.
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
    internal IFindSurface FindSurface => field ??= new FlowViewerFindSurface(this, SelectionController);

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        FindController.SetHost(GetTemplateChild(FindToolBarHostName) as Decorator);
    }

    /// <inheritdoc/>
    protected override void OnDocumentChanged()
    {
        ResetContentPosition();
        base.OnDocumentChanged();
        SelectionController.UpdateAppearance();
        FindController.CloseIfUnavailable();
    }

    /// <summary>Handles the Find command: shows the find tool bar, or hides it.</summary>
    protected virtual void OnFindCommand() => FindController.OnFindCommand();

    /// <summary>Handles Escape and F3 of the find tool bar.</summary>
    /// <param name="e">The key event.</param>
    /// <returns>True when the key was handled.</returns>
    private bool HandleFindKey(KeyEventArgs e) => FindController.OnKeyDown(e);
}
