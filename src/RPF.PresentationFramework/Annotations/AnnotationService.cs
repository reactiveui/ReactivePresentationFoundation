// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Annotations.Storage;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace System.Windows.Annotations;

/// <summary>Enables annotations on a document viewer and keeps the connection to an annotation store.</summary>
/// <remarks>The service tracks its viewer and store and enables the annotation commands, but annotations are not rendered on the viewer yet.</remarks>
public sealed class AnnotationService : DispatcherObject
{
    /// <summary>The command that creates a highlight over the selection.</summary>
    public static readonly RoutedUICommand CreateHighlightCommand = new("Create Highlight", "CreateHighlight", typeof(AnnotationService));

    /// <summary>The command that creates a text sticky note over the selection.</summary>
    public static readonly RoutedUICommand CreateTextStickyNoteCommand = new("Create Text Note", "CreateTextStickyNote", typeof(AnnotationService));

    /// <summary>The command that creates an ink sticky note over the selection.</summary>
    public static readonly RoutedUICommand CreateInkStickyNoteCommand = new("Create Ink Note", "CreateInkStickyNote", typeof(AnnotationService));

    /// <summary>The command that clears the highlights over the selection.</summary>
    public static readonly RoutedUICommand ClearHighlightsCommand = new("Clear Highlights", "ClearHighlights", typeof(AnnotationService));

    /// <summary>The command that deletes the sticky notes over the selection.</summary>
    public static readonly RoutedUICommand DeleteStickyNotesCommand = new("Delete Notes", "DeleteStickyNotes", typeof(AnnotationService));

    /// <summary>The command that deletes all annotations over the selection.</summary>
    public static readonly RoutedUICommand DeleteAnnotationsCommand = new("Delete Annotations", "DeleteAnnotations", typeof(AnnotationService));

    /// <summary>The attached property that holds the service enabled on an element.</summary>
    private static readonly DependencyProperty ServiceProperty = DependencyProperty.RegisterAttached(
        "Service",
        typeof(AnnotationService),
        typeof(AnnotationService),
        new(null));

    /// <summary>The viewer the service annotates.</summary>
    private readonly FrameworkElement _root;

    /// <summary>The store the service is connected to while enabled.</summary>
    private AnnotationStore? _store;

    /// <summary>Whether the service is enabled.</summary>
    private bool _isEnabled;

    /// <summary>Initializes static members of the <see cref="AnnotationService"/> class.</summary>
    static AnnotationService()
    {
        foreach (var viewerType in new[] { typeof(DocumentViewerBase), typeof(FlowDocumentReader), typeof(FlowDocumentScrollViewer) })
        {
            AnnotationHelper.RegisterCommands(viewerType);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a document viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(DocumentViewerBase viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        _root = viewer;
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a flow document scroll viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(FlowDocumentScrollViewer viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        _root = viewer;
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a flow document reader.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(FlowDocumentReader viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        _root = viewer;
    }

    /// <summary>Gets a value indicating whether the service is enabled.</summary>
    public bool IsEnabled => _isEnabled;

    /// <summary>Gets the store the service uses, or null when it is not enabled.</summary>
    public AnnotationStore? Store => _store;

    /// <summary>Gets the service enabled for a document viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The service, or null when none is enabled.</returns>
    public static AnnotationService? GetService(DocumentViewerBase viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        return viewer.GetValue(ServiceProperty) as AnnotationService;
    }

    /// <summary>Gets the service enabled for a flow document reader.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The service, or null when none is enabled.</returns>
    public static AnnotationService? GetService(FlowDocumentReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        return reader.GetValue(ServiceProperty) as AnnotationService;
    }

    /// <summary>Gets the service enabled for a flow document scroll viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    /// <returns>The service, or null when none is enabled.</returns>
    public static AnnotationService? GetService(FlowDocumentScrollViewer viewer)
    {
        ArgumentNullException.ThrowIfNull(viewer);
        return viewer.GetValue(ServiceProperty) as AnnotationService;
    }

    /// <summary>Enables annotations on the viewer, using a store.</summary>
    /// <param name="annotationStore">The store that holds the annotations.</param>
    public void Enable(AnnotationStore annotationStore)
    {
        ArgumentNullException.ThrowIfNull(annotationStore);
        VerifyAccess();
        if (_isEnabled)
        {
            throw new InvalidOperationException("The annotation service is already enabled.");
        }

        VerifyServiceConfiguration();
        _isEnabled = true;
        _store = annotationStore;
        _root.SetValue(ServiceProperty, this);
    }

    /// <summary>Disables annotations on the viewer.</summary>
    public void Disable()
    {
        VerifyAccess();
        if (!_isEnabled)
        {
            throw new InvalidOperationException("The annotation service is not enabled.");
        }

        _isEnabled = false;
        _root.ClearValue(ServiceProperty);
    }

    /// <summary>Gets the service enabled for an element, for the annotation commands.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The service, or null when none is enabled.</returns>
    internal static AnnotationService? GetServiceCore(DependencyObject element) => element.GetValue(ServiceProperty) as AnnotationService;

    /// <summary>Determines whether a service is enabled on a descendant of an element.</summary>
    /// <param name="element">The element whose logical descendants are searched.</param>
    /// <returns>True when a descendant has a service.</returns>
    private static bool HasServiceBelow(DependencyObject element)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(element))
        {
            if (child is DependencyObject node && (node.GetValue(ServiceProperty) is not null || HasServiceBelow(node)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that no service is enabled above or below the viewer.</summary>
    private void VerifyServiceConfiguration()
    {
        for (DependencyObject? parent = LogicalTreeHelper.GetParent(_root); parent is not null; parent = LogicalTreeHelper.GetParent(parent))
        {
            if (parent.GetValue(ServiceProperty) is not null)
            {
                throw new InvalidOperationException("Another annotation service is enabled above this viewer.");
            }
        }

        if (!HasServiceBelow(_root))
        {
            return;
        }

        throw new InvalidOperationException("Another annotation service is enabled below this viewer.");
    }
}
