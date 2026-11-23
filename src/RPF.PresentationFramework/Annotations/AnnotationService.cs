// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/AnnotationService.cs.
using System.Windows.Annotations.Storage;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using MS.Internal.Annotations;
using MS.Internal.Annotations.Anchoring;
using MS.Internal.Annotations.Component;

namespace System.Windows.Annotations;

/// <summary>Enables annotations on a document viewer and keeps the connection to an annotation store.</summary>
public sealed partial class AnnotationService : DispatcherObject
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

    /// <summary>The data id that the flow document viewers give themselves, which locators use to find the viewer.</summary>
    internal const string FlowDocumentDataId = "FlowDocument";

    /// <summary>Identifies the attached property that holds the service enabled on an element, which the elements below it inherit.</summary>
    internal static readonly DependencyProperty ServiceProperty = DependencyProperty.RegisterAttached(
        "Service",
        typeof(AnnotationService),
        typeof(AnnotationService),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    /// <summary>Identifies the attached property that names the processor of the subtree of an element.</summary>
    internal static readonly DependencyProperty SubTreeProcessorIdProperty = LocatorManager.SubTreeProcessorIdProperty.AddOwner(typeof(AnnotationService));

    /// <summary>Identifies the attached property that holds the chooser of the annotation components of an element and the elements below it.</summary>
    internal static readonly DependencyProperty ChooserProperty = DependencyProperty.RegisterAttached(
        "Chooser",
        typeof(AnnotationComponentChooser),
        typeof(AnnotationService),
        new FrameworkPropertyMetadata(new AnnotationComponentChooser(), FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior));

    /// <summary>Identifies the attached property that holds the data id of an element.</summary>
    internal static readonly DependencyProperty DataIdProperty = DataIdProcessor.DataIdProperty.AddOwner(typeof(AnnotationService));

    /// <summary>Identifies the inherited attached property that gives the layer that draws the highlights below an element, in place of the layer of the text container.</summary>
    internal static readonly DependencyProperty HighlightLayerProperty = DependencyProperty.RegisterAttached(
        "HighlightLayer",
        typeof(AnnotationHighlightLayer),
        typeof(AnnotationService),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>The z-level of sticky notes, which are drawn above everything else.</summary>
    private const int StickyNoteZLevel = 0;

    /// <summary>The z-level of highlights, which are drawn below the sticky notes.</summary>
    private const int HighlightZLevel = 1;

    /// <summary>Identifies the attached property that holds the attached annotations of an element.</summary>
    private static readonly DependencyProperty AttachedAnnotationsProperty = DependencyProperty.RegisterAttached(
        "AttachedAnnotations",
        typeof(List<IAttachedAnnotation>),
        typeof(AnnotationService));

    /// <summary>The attached annotations of the service.</summary>
    private readonly AnnotationMap _annotationMap = new();

    /// <summary>The element the service annotates.</summary>
    private readonly DependencyObject _root;

    /// <summary>The manager that creates the annotation components for the attached annotations, once the service was enabled.</summary>
    private AnnotationComponentManager? _annotationComponentManager;

    /// <summary>The store the service is connected to while enabled.</summary>
    private AnnotationStore? _store;

    /// <summary>Whether the service is enabled.</summary>
    private bool _isEnabled;

    /// <summary>Initializes static members of the <see cref="AnnotationService"/> class.</summary>
    static AnnotationService()
    {
        AnnotationHelper.RegisterCommands(typeof(DocumentViewerBase));
        AnnotationHelper.RegisterCommands(typeof(FlowDocumentScrollViewer));
        AnnotationHelper.RegisterCommands(typeof(FlowDocumentReader));
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a document viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(DocumentViewerBase viewer)
        : this((DependencyObject)viewer)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a flow document scroll viewer.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(FlowDocumentScrollViewer viewer)
        : this((DependencyObject)viewer)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for a flow document reader.</summary>
    /// <param name="viewer">The viewer.</param>
    public AnnotationService(FlowDocumentReader viewer)
        : this((DependencyObject)viewer)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="AnnotationService"/> class for an element.</summary>
    /// <param name="root">The element, which must be a framework element or a framework content element.</param>
    internal AnnotationService(DependencyObject root)
    {
        ArgumentNullException.ThrowIfNull(root);
        if (root is not (FrameworkElement or FrameworkContentElement))
        {
            throw new ArgumentException("The parameter must be a logical node.", nameof(root));
        }

        _root = root;
        LocatorManager = LocatorManager.Create();
        RegisterZLevels();
    }

    /// <summary>Occurs when the set of attached annotations changes, which a component layer listens to.</summary>
    internal event EventHandler<AttachedAnnotationChangedEventArgs>? AttachedAnnotationChanged;

    /// <summary>Gets a value indicating whether the service is enabled.</summary>
    public bool IsEnabled => _isEnabled;

    /// <summary>Gets the store the service uses, or null when it is not enabled.</summary>
    public AnnotationStore? Store => _store;

    /// <summary>Gets the manager that generates and resolves locators for the service.</summary>
    internal LocatorManager LocatorManager { get; }

    /// <summary>Gets the element the service annotates.</summary>
    internal DependencyObject Root => _root;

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

        VerifyServiceConfiguration(_root);
        _isEnabled = true;
        _annotationComponentManager ??= new(this);
        _root.SetValue(ServiceProperty, this);
        _store = annotationStore;
        BeginAsyncLoad();
        annotationStore.StoreContentChanged += OnStoreContentChanged;
        annotationStore.AnchorChanged += OnAnchorChanged;
    }

    /// <summary>Disables annotations on the viewer.</summary>
    public void Disable()
    {
        VerifyAccess();
        if (!_isEnabled)
        {
            throw new InvalidOperationException("The annotation service is not enabled.");
        }

        CancelAsyncLoad();
        try
        {
            _store!.StoreContentChanged -= OnStoreContentChanged;
            _store.AnchorChanged -= OnAnchorChanged;
        }
        finally
        {
            StopTrackingContent();
            UnloadAnnotations();
            _isEnabled = false;
            _root.ClearValue(ServiceProperty);
        }
    }

    /// <summary>Gets the chooser of the annotation components of an element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The chooser that is set on the element or inherited from an ancestor, or the default chooser.</returns>
    internal static AnnotationComponentChooser GetChooser(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return (AnnotationComponentChooser)d.GetValue(ChooserProperty)!;
    }

    /// <summary>Gets the service enabled for an element or one of its ancestors.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The service, or null when none is enabled.</returns>
    internal static AnnotationService? GetServiceCore(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return d.GetValue(ServiceProperty) as AnnotationService;
    }

    /// <summary>Sets the processor of the subtree of an element.</summary>
    /// <param name="d">The element.</param>
    /// <param name="id">The id of the processor.</param>
    internal static void SetSubTreeProcessorId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(id);
        d.SetValue(SubTreeProcessorIdProperty, id);
    }

    /// <summary>Gets the processor of the subtree of an element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The id of the processor.</returns>
    internal static string? GetSubTreeProcessorId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return d.GetValue(SubTreeProcessorIdProperty) as string;
    }

    /// <summary>Sets the data id of an element.</summary>
    /// <param name="d">The element.</param>
    /// <param name="id">The data id.</param>
    internal static void SetDataId(DependencyObject d, string id)
    {
        ArgumentNullException.ThrowIfNull(d);
        ArgumentNullException.ThrowIfNull(id);
        d.SetValue(DataIdProperty, id);
    }

    /// <summary>Gets the data id of an element.</summary>
    /// <param name="d">The element.</param>
    /// <returns>The data id, or null.</returns>
    internal static string? GetDataId(DependencyObject d)
    {
        ArgumentNullException.ThrowIfNull(d);
        return d.GetValue(DataIdProperty) as string;
    }

    /// <summary>Gets the attached annotations of the service.</summary>
    /// <returns>The attached annotations.</returns>
    internal IList<IAttachedAnnotation> GetAttachedAnnotations()
    {
        VerifyAccess();
        VerifyEnabled();
        return _annotationMap.GetAllAttachedAnnotations();
    }

    /// <summary>Sets the z-levels of the known component types: sticky notes above everything, highlights below them.</summary>
    private static void RegisterZLevels()
    {
        AdornerPresentationContext.SetTypeZLevel(typeof(StickyNoteControl), StickyNoteZLevel);
        AdornerPresentationContext.SetTypeZLevel(typeof(MarkedHighlightComponent), HighlightZLevel);
        AdornerPresentationContext.SetTypeZLevel(typeof(HighlightComponent), HighlightZLevel);
        AdornerPresentationContext.SetZLevelRange(StickyNoteZLevel, (int.MaxValue >> 1) + 1, int.MaxValue);
        AdornerPresentationContext.SetZLevelRange(HighlightZLevel, 0, 0);
    }

    /// <summary>Checks that no service is enabled on an element or below it.</summary>
    /// <param name="root">The element.</param>
    private static void VerifyServiceConfiguration(DependencyObject root)
    {
        if (GetServiceCore(root) is not null)
        {
            throw new InvalidOperationException("An annotation service is already enabled on this viewer or one of its ancestors.");
        }

        AnnotationTreeWalker.Walk<object?>(root, false, VerifyNoServiceOnNode, null, null);
    }

    /// <summary>Throws when an element has a service of its own.</summary>
    /// <param name="node">The element.</param>
    /// <param name="data">The data of the walk, which is none.</param>
    /// <param name="visitedViaVisualTree">Whether the element was reached through the visual tree.</param>
    /// <returns>True, to visit the children.</returns>
    private static bool VerifyNoServiceOnNode(DependencyObject node, object? data, bool visitedViaVisualTree)
    {
        return node.ReadLocalValue(ServiceProperty) is not AnnotationService ? true : throw new InvalidOperationException("An annotation service is already enabled below this viewer.");
    }

    /// <summary>Checks that the service is enabled.</summary>
    private void VerifyEnabled()
    {
        if (_isEnabled)
        {
            return;
        }

        throw new InvalidOperationException("The annotation service is not enabled.");
    }
}
