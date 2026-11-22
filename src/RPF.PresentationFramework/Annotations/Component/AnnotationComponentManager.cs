// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/AnnotationComponentManager.cs.
using System.Runtime.InteropServices;
using System.Windows.Annotations;
using System.Windows.Documents;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// Listens to the annotation service and creates, removes and modifies annotation components for the attached annotations that it reports.
/// The components are chosen by the chooser of the annotated element, and are hosted, wrapped in annotation adorners, in the adorner layer of that element.
/// </summary>
internal sealed class AnnotationComponentManager
{
    /// <summary>The message of the exception for an annotated element without an adorner layer.</summary>
    private const string NoAdornerLayer = "The annotated element has no adorner layer to host the annotation components in.";

    /// <summary>The components of each attached annotation that the manager knows.</summary>
    private readonly Dictionary<IAttachedAnnotation, List<IAnnotationComponent>> _attachedAnnotations = [];

    /// <summary>Initializes a new instance of the <see cref="AnnotationComponentManager"/> class.</summary>
    /// <param name="service">The service whose attached annotations the manager follows, or null when the manager is called directly.</param>
    internal AnnotationComponentManager(AnnotationService? service) => service?.AttachedAnnotationChanged += OnAttachedAnnotationChanged;

    /// <summary>Finds the components of an attached annotation that the service added, and hosts those that are not hosted yet.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="reorder">True to update the z-order of the components.</param>
    internal void AddAttachedAnnotation(IAttachedAnnotation attachedAnnotation, bool reorder)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        var component = FindComponent(attachedAnnotation);
        if (component is null)
        {
            return;
        }

        AddComponent(attachedAnnotation, component, reorder);
    }

    /// <summary>Lets the components of an attached annotation that the service removed know, and removes those that have no attached annotation left.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="reorder">True to update the z-order of the components.</param>
    internal void RemoveAttachedAnnotation(IAttachedAnnotation attachedAnnotation, bool reorder)
    {
        ArgumentNullException.ThrowIfNull(attachedAnnotation);
        if (!_attachedAnnotations.Remove(attachedAnnotation, out var components))
        {
            // An annotation can resolve without a component being found for it.
            return;
        }

        foreach (var component in components)
        {
            component.RemoveAttachedAnnotation(attachedAnnotation);
            if (component.AttachedAnnotations.Count == 0)
            {
                component.PresentationContext?.RemoveFromHost(component, reorder);
            }
        }
    }

    /// <summary>Asks the chooser of the annotated element for the component of an attached annotation.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <returns>The component, or null when there is none.</returns>
    private static IAnnotationComponent? FindComponent(IAttachedAnnotation attachedAnnotation) =>
        attachedAnnotation.Parent is UIElement annotatedElement ? AnnotationService.GetChooser(annotatedElement).ChooseAnnotationComponent(attachedAnnotation) : null;

    /// <summary>Hosts a component in the adorner layer of the annotated element, and gives it the attached annotation.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="component">The component.</param>
    /// <param name="reorder">True to put the component on top.</param>
    /// <returns>True when the component was hosted.</returns>
    private static bool HostComponent(IAttachedAnnotation attachedAnnotation, IAnnotationComponent component, bool reorder)
    {
        var annotatedElement = (UIElement)attachedAnnotation.Parent!;
        var layer = AdornerLayer.GetAdornerLayer(annotatedElement);
        if (layer is null)
        {
            // When the annotated element left the tree of the application while the annotation was being attached, there is nothing to host.
            return PresentationSource.FromVisual(annotatedElement) is null ? false : throw new InvalidOperationException(NoAdornerLayer);
        }

        component.AddAttachedAnnotation(attachedAnnotation);
        AdornerPresentationContext.HostComponent(layer, component, annotatedElement, reorder);
        return true;
    }

    /// <summary>Applies a change that the service reports.</summary>
    /// <param name="sender">The service.</param>
    /// <param name="e">The change.</param>
    private void OnAttachedAnnotationChanged(object? sender, AttachedAnnotationChangedEventArgs e)
    {
        var attachedAnnotation = e.AttachedAnnotation;
        if (e.Action is AttachedAnnotationAction.Added or AttachedAnnotationAction.Loaded)
        {
            AddAttachedAnnotation(attachedAnnotation, e.Action == AttachedAnnotationAction.Added);
            return;
        }

        if (e.Action is AttachedAnnotationAction.Deleted or AttachedAnnotationAction.Unloaded)
        {
            RemoveAttachedAnnotation(attachedAnnotation, e.Action == AttachedAnnotationAction.Deleted);
            return;
        }

        if (e.Action != AttachedAnnotationAction.AnchorModified)
        {
            return;
        }

        ModifyAttachedAnnotation(attachedAnnotation, e.PreviousAttachedAnchor, e.PreviousAttachmentLevel);
    }

    /// <summary>Remembers the component of an attached annotation, and hosts it when it is not hosted yet.</summary>
    /// <param name="attachedAnnotation">The attached annotation.</param>
    /// <param name="component">The component.</param>
    /// <param name="reorder">True to put the component on top.</param>
    private void AddComponent(IAttachedAnnotation attachedAnnotation, IAnnotationComponent component, bool reorder)
    {
        if (component.PresentationContext is not null)
        {
            return;
        }

        ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_attachedAnnotations, attachedAnnotation, out _);
        var components = slot ??= [];
        components.Add(component);
        if (HostComponent(attachedAnnotation, component, reorder))
        {
            return;
        }

        // Nothing could host it, so the attached annotation has no component.
        _ = components.Remove(component);
        if (components.Count != 0)
        {
            return;
        }

        _ = _attachedAnnotations.Remove(attachedAnnotation);
    }

    /// <summary>Replaces the components of an attached annotation whose anchor changed, or lets them handle the change.</summary>
    /// <param name="attachedAnnotation">The attached annotation after the change.</param>
    /// <param name="previousAttachedAnchor">The anchor before the change.</param>
    /// <param name="previousAttachmentLevel">The attachment level before the change.</param>
    private void ModifyAttachedAnnotation(IAttachedAnnotation attachedAnnotation, object? previousAttachedAnchor, AttachmentLevel previousAttachmentLevel)
    {
        if (!_attachedAnnotations.TryGetValue(attachedAnnotation, out var components))
        {
            // No component was found for the attached annotation before: the change is an addition.
            AddAttachedAnnotation(attachedAnnotation, true);
            return;
        }

        var newComponent = FindComponent(attachedAnnotation);
        if (newComponent is null)
        {
            RemoveAttachedAnnotation(attachedAnnotation, true);
            return;
        }

        if (!components.Contains(newComponent))
        {
            RemoveAttachedAnnotation(attachedAnnotation, true);
            AddComponent(attachedAnnotation, newComponent, true);
            return;
        }

        foreach (var component in components.ToArray())
        {
            component.ModifyAttachedAnnotation(attachedAnnotation, previousAttachedAnchor, previousAttachmentLevel);
            if (component.AttachedAnnotations.Count == 0)
            {
                component.PresentationContext!.RemoveFromHost(component, true);
            }
        }
    }
}
