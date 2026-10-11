// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/AnnotationMap.cs.
using System.Runtime.InteropServices;

namespace MS.Internal.Annotations;

/// <summary>The attached annotations of a service, by the identifier of their annotation.</summary>
internal sealed class AnnotationMap
{
    /// <summary>The list that is returned when there are no attached annotations.</summary>
    private static readonly List<IAttachedAnnotation> EmptyList = [];

    /// <summary>The attached annotations by annotation identifier.</summary>
    private readonly Dictionary<Guid, List<IAttachedAnnotation>> _annotationIdToAttachedAnnotations = [];

    /// <summary>Gets a value indicating whether there are no attached annotations.</summary>
    internal bool IsEmpty => _annotationIdToAttachedAnnotations.Count == 0;

    /// <summary>Adds an attached annotation.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    internal void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        ref var list = ref CollectionsMarshal.GetValueRefOrAddDefault(_annotationIdToAttachedAnnotations, attachedAnnotation.Annotation.Id, out _);
        list ??= [with(1)];
        list.Add(attachedAnnotation);
    }

    /// <summary>Removes an attached annotation.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    internal void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation)
    {
        if (!_annotationIdToAttachedAnnotations.TryGetValue(attachedAnnotation.Annotation.Id, out var list))
        {
            return;
        }

        _ = list.Remove(attachedAnnotation);
        if (list.Count > 0)
        {
            return;
        }

        _ = _annotationIdToAttachedAnnotations.Remove(attachedAnnotation.Annotation.Id);
    }

    /// <summary>Gets the attached annotations of an annotation.</summary>
    /// <param name="annotationId">The identifier of the annotation.</param>
    /// <returns>The attached annotations, which are empty when the annotation has none.</returns>
    internal List<IAttachedAnnotation> GetAttachedAnnotations(Guid annotationId) =>
        _annotationIdToAttachedAnnotations.TryGetValue(annotationId, out var list) ? list : EmptyList;

    /// <summary>Gets all attached annotations.</summary>
    /// <returns>A new list, or the empty list when there are none.</returns>
    internal List<IAttachedAnnotation> GetAllAttachedAnnotations()
    {
        List<IAttachedAnnotation> result = [with(_annotationIdToAttachedAnnotations.Count)];
        foreach (var list in _annotationIdToAttachedAnnotations.Values)
        {
            result.AddRange(list);
        }

        return result.Count == 0 ? EmptyList : result;
    }
}
