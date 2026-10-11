// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Annotations.Storage;

/// <summary>Provides the base class of the stores that persist annotations.</summary>
public abstract class AnnotationStore : IDisposable
{
    /// <summary>The object used to synchronize access to the store.</summary>
    private readonly object _lock = new();

    /// <summary>Whether the store has been disposed.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="AnnotationStore"/> class.</summary>
    protected AnnotationStore()
    {
    }

    /// <summary>Finalizes an instance of the <see cref="AnnotationStore"/> class.</summary>
    ~AnnotationStore() => Dispose(false);

    /// <summary>Raised when an anchor of any annotation in the store changes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationResourceChangedEventHandler? AnchorChanged;

    /// <summary>Raised when an author of any annotation in the store changes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationAuthorChangedEventHandler? AuthorChanged;

    /// <summary>Raised when a cargo of any annotation in the store changes.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event AnnotationResourceChangedEventHandler? CargoChanged;

    /// <summary>Raised when annotations are added to or deleted from the store.</summary>
    [SuppressMessage("Design", "SST2304", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    [SuppressMessage("Design", "RCS1159", Justification = "WPF 10.0.13 declares this delegate type, so the public contract keeps it.")]
    public event StoreContentChangedEventHandler? StoreContentChanged;

    /// <summary>Gets or sets a value indicating whether the store flushes after each operation.</summary>
    public abstract bool AutoFlush { get; set; }

    /// <summary>Gets a value indicating whether the store has been disposed.</summary>
    protected bool IsDisposed => _disposed;

    /// <summary>Gets the object used to synchronize access to the store.</summary>
    protected object SyncRoot => _lock;

    /// <summary>Adds an annotation to the store.</summary>
    /// <param name="newAnnotation">The annotation to add.</param>
    public abstract void AddAnnotation(Annotation newAnnotation);

    /// <summary>Deletes an annotation from the store.</summary>
    /// <param name="annotationId">The identifier of the annotation to delete.</param>
    /// <returns>The deleted annotation, or null when none has the identifier.</returns>
    public abstract Annotation? DeleteAnnotation(Guid annotationId);

    /// <summary>Releases the resources of the store.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Writes any buffered data to the underlying storage.</summary>
    public abstract void Flush();

    /// <summary>Gets the annotation with an identifier.</summary>
    /// <param name="annotationId">The identifier to find.</param>
    /// <returns>The annotation, or null when none has the identifier.</returns>
    public abstract Annotation? GetAnnotation(Guid annotationId);

    /// <summary>Gets the annotations that have an anchor starting with a locator.</summary>
    /// <param name="anchorLocator">The locator the anchors must start with.</param>
    /// <returns>The matching annotations; never null.</returns>
    public abstract IList<Annotation> GetAnnotations(ContentLocator anchorLocator);

    /// <summary>Gets all annotations in the store.</summary>
    /// <returns>The annotations; never null.</returns>
    public abstract IList<Annotation> GetAnnotations();

    /// <summary>Releases the resources of the store.</summary>
    /// <param name="disposing">True to release managed resources too.</param>
    protected virtual void Dispose(bool disposing)
    {
        lock (_lock)
        {
            _disposed = true;
        }
    }

    /// <summary>Raises the anchor changed event, flushing first when <see cref="AutoFlush"/> is on.</summary>
    /// <param name="args">The event data.</param>
    protected virtual void OnAnchorChanged(AnnotationResourceChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Resource is null)
        {
            return;
        }

        AnnotationResourceChangedEventHandler? handler;
        lock (_lock)
        {
            handler = AnchorChanged;
        }

        FlushIfAuto();
        handler?.Invoke(this, args);
    }

    /// <summary>Raises the author changed event, flushing first when <see cref="AutoFlush"/> is on.</summary>
    /// <param name="args">The event data.</param>
    protected virtual void OnAuthorChanged(AnnotationAuthorChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Author is null)
        {
            return;
        }

        AnnotationAuthorChangedEventHandler? handler;
        lock (_lock)
        {
            handler = AuthorChanged;
        }

        FlushIfAuto();
        handler?.Invoke(this, args);
    }

    /// <summary>Raises the cargo changed event, flushing first when <see cref="AutoFlush"/> is on.</summary>
    /// <param name="args">The event data.</param>
    protected virtual void OnCargoChanged(AnnotationResourceChangedEventArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        if (args.Resource is null)
        {
            return;
        }

        AnnotationResourceChangedEventHandler? handler;
        lock (_lock)
        {
            handler = CargoChanged;
        }

        FlushIfAuto();
        handler?.Invoke(this, args);
    }

    /// <summary>Raises the store content changed event, flushing first when <see cref="AutoFlush"/> is on.</summary>
    /// <param name="e">The event data.</param>
    protected virtual void OnStoreContentChanged(StoreContentChangedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        StoreContentChangedEventHandler? handler;
        lock (_lock)
        {
            handler = StoreContentChanged;
        }

        FlushIfAuto();
        handler?.Invoke(this, e);
    }

    /// <summary>Flushes the store when automatic flushing is on.</summary>
    private void FlushIfAuto()
    {
        if (!AutoFlush)
        {
            return;
        }

        Flush();
    }
}
