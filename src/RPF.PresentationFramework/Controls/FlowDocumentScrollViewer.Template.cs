// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/FlowDocumentScrollViewer.cs.
namespace System.Windows.Controls;

/// <content>The template parts of the viewer: the content host that holds the document, the tool bar host and the host of the find tool bar.</content>
public partial class FlowDocumentScrollViewer
{
    /// <summary>The name of the template part that holds the document.</summary>
    private const string ContentHostName = "PART_ContentHost";

    /// <summary>The name of the template part that holds the tool bar.</summary>
    private const string ToolBarHostName = "PART_ToolBarHost";

    /// <summary>The name of the template part that holds the find tool bar.</summary>
    private const string FindToolBarHostName = "PART_FindToolBarHost";

    /// <summary>Stores the template part that holds the document.</summary>
    private ScrollViewer? _contentHost;

    /// <summary>Stores the template part that holds the tool bar.</summary>
    private Decorator? _toolBarHost;

    /// <summary>Stores whether the text host is a visual child of the viewer, which it is while no template shows it.</summary>
    private bool _hostIsVisualChild;

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachHost();
        _toolBarHost = GetTemplateChild(ToolBarHostName) as Decorator;
        UpdateToolBarVisibility();
        FindController.SetHost(GetTemplateChild(FindToolBarHostName) as Decorator);
        _contentHost = GetTemplateChild(ContentHostName) as ScrollViewer;
        var service = SuspendAnnotationService();
        AttachHost();
        ResumeAnnotationService(service);
    }

    /// <summary>Handles a change of the tool bar visibility.</summary>
    /// <param name="d">The viewer.</param>
    /// <param name="e">The change.</param>
    private static void OnIsToolBarVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((FlowDocumentScrollViewer)d).UpdateToolBarVisibility();

    /// <summary>Shows or hides the tool bar host to follow <see cref="IsToolBarVisible"/>.</summary>
    private void UpdateToolBarVisibility() => _toolBarHost?.Visibility = IsToolBarVisible ? Visibility.Visible : Visibility.Collapsed;

    /// <summary>
    /// Puts the text host into the content host of the template, or makes it a visual child while no template shows it. The text host scrolls itself, so the
    /// scroll viewer of the template holds it without scroll bars of its own.
    /// </summary>
    private void AttachHost()
    {
        if (_contentHost is not null)
        {
            _contentHost.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _contentHost.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _contentHost.Focusable = false;
            _contentHost.Content = _host;
            return;
        }

        if (Template is not null)
        {
            return;
        }

        AddChildVisual(_host);
        _hostIsVisualChild = true;
    }

    /// <summary>Takes the text host out of the content host or the visual children.</summary>
    private void DetachHost()
    {
        if (_contentHost is not null && ReferenceEquals(_contentHost.Content, _host))
        {
            _contentHost.Content = null;
        }

        if (!_hostIsVisualChild)
        {
            return;
        }

        RemoveChildVisual(_host);
        _hostIsVisualChild = false;
    }
}
