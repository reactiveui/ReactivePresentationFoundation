// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Storage/StoreAnnotationsMap.cs.
using System.Windows.Annotations;

namespace MS.Internal.Annotations.Storage;

/// <summary>Holds the annotation instances that a store handed out, so that one instance exists for each annotation, and forwards their change events.</summary>
internal sealed class StoreAnnotationsMap
{
    /// <summary>The annotations by identifier, each with its dirty flag.</summary>
    private readonly Dictionary<Guid, CachedAnnotation> _currentAnnotations = [];

    /// <summary>The handler of the author changed events.</summary>
    private readonly AnnotationAuthorChangedEventHandler _authorChanged;

    /// <summary>The handler of the anchor changed events.</summary>
    private readonly AnnotationResourceChangedEventHandler _anchorChanged;

    /// <summary>The handler of the cargo changed events.</summary>
    private readonly AnnotationResourceChangedEventHandler _cargoChanged;

    /// <summary>Initializes a new instance of the <see cref="StoreAnnotationsMap"/> class.</summary>
    /// <param name="authorChanged">Called when the authors of an annotation change.</param>
    /// <param name="anchorChanged">Called when the anchors of an annotation change.</param>
    /// <param name="cargoChanged">Called when the cargos of an annotation change.</param>
    internal StoreAnnotationsMap(
        AnnotationAuthorChangedEventHandler authorChanged,
        AnnotationResourceChangedEventHandler anchorChanged,
        AnnotationResourceChangedEventHandler cargoChanged)
    {
        _authorChanged = authorChanged;
        _anchorChanged = anchorChanged;
        _cargoChanged = cargoChanged;
    }

    /// <summary>Adds an annotation to the map and starts listening to its changes.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="dirty">Whether the annotation differs from its stored XML.</param>
    internal void AddAnnotation(Annotation annotation, bool dirty)
    {
        annotation.AuthorChanged += OnAuthorChanged;
        annotation.AnchorChanged += OnAnchorChanged;
        annotation.CargoChanged += OnCargoChanged;
        _currentAnnotations.Add(annotation.Id, new(annotation, dirty));
    }

    /// <summary>Removes an annotation from the map if it is there, and stops listening to it.</summary>
    /// <param name="id">The identifier of the annotation.</param>
    internal void RemoveAnnotation(Guid id)
    {
        if (!_currentAnnotations.TryGetValue(id, out var cached))
        {
            return;
        }

        Detach(cached.Annotation);
        _ = _currentAnnotations.Remove(id);
    }

    /// <summary>Removes every annotation from the map and stops listening to them.</summary>
    internal void Clear()
    {
        foreach (var cached in _currentAnnotations.Values)
        {
            Detach(cached.Annotation);
        }

        _currentAnnotations.Clear();
    }

    /// <summary>Finds the annotations that have an anchor locator that starts with the parts of a locator.</summary>
    /// <param name="anchorLocator">The locator to look for.</param>
    /// <returns>The matching annotations by identifier.</returns>
    internal Dictionary<Guid, Annotation> FindAnnotations(ContentLocator anchorLocator)
    {
        ArgumentNullException.ThrowIfNull(anchorLocator);
        Dictionary<Guid, Annotation> annotations = [];
        foreach (var cached in _currentAnnotations.Values)
        {
            if (HasMatchingAnchor(cached.Annotation, anchorLocator))
            {
                annotations.Add(cached.Annotation.Id, cached.Annotation);
            }
        }

        return annotations;
    }

    /// <summary>Gets every annotation in the map.</summary>
    /// <returns>The annotations by identifier.</returns>
    internal Dictionary<Guid, Annotation> FindAnnotations()
    {
        Dictionary<Guid, Annotation> annotations = [];
        foreach (var pair in _currentAnnotations)
        {
            annotations.Add(pair.Key, pair.Value.Annotation);
        }

        return annotations;
    }

    /// <summary>Finds an annotation by identifier.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The annotation, or null when the map has none.</returns>
    internal Annotation? FindAnnotation(Guid id) => _currentAnnotations.TryGetValue(id, out var cached) ? cached.Annotation : null;

    /// <summary>Gets the annotations that differ from their stored XML.</summary>
    /// <returns>The dirty annotations.</returns>
    internal List<Annotation> FindDirtyAnnotations()
    {
        List<Annotation> annotations = [];
        foreach (var cached in _currentAnnotations.Values)
        {
            if (cached.Dirty)
            {
                annotations.Add(cached.Annotation);
            }
        }

        return annotations;
    }

    /// <summary>Marks every annotation as equal to its stored XML.</summary>
    internal void ValidateDirtyAnnotations()
    {
        foreach (var cached in _currentAnnotations.Values)
        {
            cached.Dirty = false;
        }
    }

    /// <summary>Determines whether an annotation has an anchor locator that starts with a locator.</summary>
    /// <param name="annotation">The annotation.</param>
    /// <param name="locator">The locator to look for.</param>
    /// <returns>True when a locator of an anchor, or of a locator group of an anchor, starts with the parts of <paramref name="locator"/>.</returns>
    private static bool HasMatchingAnchor(Annotation annotation, ContentLocator locator)
    {
        foreach (var resource in annotation.Anchors)
        {
            foreach (var candidate in resource.ContentLocators)
            {
                if (candidate is ContentLocator single ? single.StartsWith(locator) : candidate is ContentLocatorGroup group && StartsWithAny(group, locator))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Determines whether any locator of a group starts with a locator.</summary>
    /// <param name="group">The group.</param>
    /// <param name="locator">The locator to look for.</param>
    /// <returns>True when a locator of the group matches.</returns>
    private static bool StartsWithAny(ContentLocatorGroup group, ContentLocator locator)
    {
        foreach (var member in group.Locators)
        {
            if (member.StartsWith(locator))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Stops listening to the change events of an annotation.</summary>
    /// <param name="annotation">The annotation.</param>
    private void Detach(Annotation annotation)
    {
        annotation.AuthorChanged -= OnAuthorChanged;
        annotation.AnchorChanged -= OnAnchorChanged;
        annotation.CargoChanged -= OnCargoChanged;
    }

    /// <summary>Marks the annotation dirty and forwards an anchor change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change.</param>
    private void OnAnchorChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        MarkDirty(args.Annotation);
        _anchorChanged(sender, args);
    }

    /// <summary>Marks the annotation dirty and forwards a cargo change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change.</param>
    private void OnCargoChanged(object sender, AnnotationResourceChangedEventArgs args)
    {
        MarkDirty(args.Annotation);
        _cargoChanged(sender, args);
    }

    /// <summary>Marks the annotation dirty and forwards an author change.</summary>
    /// <param name="sender">The annotation.</param>
    /// <param name="args">The change.</param>
    private void OnAuthorChanged(object sender, AnnotationAuthorChangedEventArgs args)
    {
        MarkDirty(args.Annotation);
        _authorChanged(sender, args);
    }

    /// <summary>Marks an annotation of the map as different from its stored XML.</summary>
    /// <param name="annotation">The annotation.</param>
    private void MarkDirty(Annotation annotation)
    {
        if (!_currentAnnotations.TryGetValue(annotation.Id, out var cached))
        {
            return;
        }

        cached.Dirty = true;
    }

    /// <summary>An annotation of the map with the flag that tells whether it must be written again.</summary>
    private sealed class CachedAnnotation
    {
        /// <summary>Initializes a new instance of the <see cref="CachedAnnotation"/> class.</summary>
        /// <param name="annotation">The annotation.</param>
        /// <param name="dirty">Whether the annotation differs from its stored XML.</param>
        internal CachedAnnotation(Annotation annotation, bool dirty)
        {
            Annotation = annotation;
            Dirty = dirty;
        }

        /// <summary>Gets the annotation.</summary>
        internal Annotation Annotation { get; }

        /// <summary>Gets or sets a value indicating whether the annotation differs from its stored XML.</summary>
        internal bool Dirty { get; set; }
    }
}
