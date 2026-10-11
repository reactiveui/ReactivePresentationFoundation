// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/AdornerPresentationContext.cs.
using System.Collections.Concurrent;
using System.Windows.Documents;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// The presentation context for components that are wrapped in an <see cref="AnnotationAdorner"/> and hosted in an adorner layer.
/// A context is created for every component; working on the context of another component of the same layer works, but is slower.
/// </summary>
internal sealed class AdornerPresentationContext : IPresentationContext
{
    /// <summary>The z-level of the types that have none registered.</summary>
    private const int DefaultLevel = 0;

    /// <summary>The z-levels of the component types.</summary>
    private static readonly ConcurrentDictionary<Type, int> ZLevels = new();

    /// <summary>The range of adorner z-orders of each z-level.</summary>
    private static readonly ConcurrentDictionary<int, ZRange> ZRanges = new();

    /// <summary>The adorner layer that holds the components.</summary>
    private readonly AdornerLayer _adornerLayer;

    /// <summary>The adorner of the component that this context is for, or null for a context of an enclosing layer.</summary>
    private AnnotationAdorner? _annotationAdorner;

    /// <summary>Initializes a new instance of the <see cref="AdornerPresentationContext"/> class.</summary>
    /// <param name="adornerLayer">The layer of the context.</param>
    /// <param name="adorner">The adorner that wraps the component, or null for the enclosing context.</param>
    private AdornerPresentationContext(AdornerLayer adornerLayer, AnnotationAdorner? adorner)
    {
        ArgumentNullException.ThrowIfNull(adornerLayer);
        _adornerLayer = adornerLayer;
        if (adorner is null)
        {
            return;
        }

        if (adorner.AnnotationComponent is not { } component)
        {
            throw new ArgumentNullException(nameof(adorner));
        }

        _annotationAdorner = component.PresentationContext is null ? adorner : throw new InvalidOperationException("The component is already in a presentation context.");
    }

    /// <summary>Gets the adorner layer, which holds the components.</summary>
    public UIElement Host => _adornerLayer;

    /// <summary>Gets the context of the adorner layer that encloses this layer, or null when there is none.</summary>
    public IPresentationContext? EnclosingContext
    {
        get => _adornerLayer.ParentVisual is { } parent && AdornerLayer.GetAdornerLayer(parent) is { } parentLayer ? new AdornerPresentationContext(parentLayer, null) : null;
    }

    /// <summary>Hosts a component in the layer of this context, as an additional component of an annotation.</summary>
    /// <param name="component">The component.</param>
    public void AddToHost(IAnnotationComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        HostComponent(_adornerLayer, component, component.AnnotatedElement!, false);
    }

    /// <summary>Removes the adorner of a component from the layer and gives the component no context.</summary>
    /// <param name="component">The component.</param>
    /// <param name="reorder">Not used.</param>
    public void RemoveFromHost(IAnnotationComponent component, bool reorder)
    {
        ArgumentNullException.ThrowIfNull(component);
        if (IsInternalComponent(component))
        {
            var adorner = _annotationAdorner!;
            component.PresentationContext = null;
            _adornerLayer.Remove(adorner);
            adorner.RemoveChildren();
            _annotationAdorner = null;
            return;
        }

        var foundAdorner = FindAnnotationAdorner(component) ?? throw new InvalidOperationException("The component is not in the presentation context.");
        _adornerLayer.Remove(foundAdorner);
        foundAdorner.RemoveChildren();
        (component.PresentationContext as AdornerPresentationContext)?._annotationAdorner = null;
        component.PresentationContext = null;
    }

    /// <summary>Measures and places the adorner of a component again.</summary>
    /// <param name="component">The component.</param>
    public void InvalidateTransform(IAnnotationComponent component) => GetAnnotationAdorner(component).InvalidateTransform();

    /// <summary>Puts a component on top of its z-level.</summary>
    /// <param name="component">The component.</param>
    public void BringToFront(IAnnotationComponent component)
    {
        var adorner = GetAnnotationAdorner(component);
        var level = GetComponentLevel(component);
        var nextZOrder = GetNextZOrder(_adornerLayer, level);
        if (nextZOrder == component.ZOrder + 1)
        {
            return;
        }

        component.ZOrder = nextZOrder;
        _adornerLayer.SetAdornerZOrder(adorner, ComponentToAdorner(component.ZOrder, level));
    }

    /// <summary>Puts a component at the bottom of its z-level, and the components that were below it above it.</summary>
    /// <param name="component">The component.</param>
    public void SendToBack(IAnnotationComponent component)
    {
        if (component.ZOrder == 0)
        {
            return;
        }

        component.ZOrder = 0;
        UpdateComponentZOrder(component);
    }

    /// <summary>Determines whether another context hosts in the same adorner layer.</summary>
    /// <param name="obj">The other object.</param>
    /// <returns>True when it is a context of the same layer.</returns>
    public override bool Equals(object? obj) => obj is AdornerPresentationContext other && ReferenceEquals(other._adornerLayer, _adornerLayer);

    /// <summary>Gets the hash code of the adorner layer of the context.</summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode() => _adornerLayer.GetHashCode();

    /// <summary>Sets the z-level of a component type.</summary>
    /// <param name="type">The component type.</param>
    /// <param name="level">The z-level, where lower levels are drawn on top.</param>
    internal static void SetTypeZLevel(Type type, int level)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentOutOfRangeException.ThrowIfNegative(level);
        ZLevels[type] = level;
    }

    /// <summary>Sets the range of adorner z-orders of a z-level, unless the level has one.</summary>
    /// <param name="level">The z-level.</param>
    /// <param name="min">One end of the range.</param>
    /// <param name="max">The other end of the range.</param>
    internal static void SetZLevelRange(int level, int min, int max) => _ = ZRanges.TryAdd(level, new(min, max));

    /// <summary>Hosts a component in an adorner layer: wraps it in an adorner, adds that to the layer and gives the component its context.</summary>
    /// <param name="adornerLayer">The layer.</param>
    /// <param name="component">The component.</param>
    /// <param name="annotatedElement">The element that is annotated.</param>
    /// <param name="reorder">True to put the component on top of its level and calculate its z-order.</param>
    internal static void HostComponent(AdornerLayer adornerLayer, IAnnotationComponent component, UIElement annotatedElement, bool reorder)
    {
        AnnotationAdorner newAdorner = new(component, annotatedElement);
        component.PresentationContext = new AdornerPresentationContext(adornerLayer, newAdorner);
        var level = GetComponentLevel(component);
        if (reorder)
        {
            component.ZOrder = GetNextZOrder(adornerLayer, level);
        }

        adornerLayer.Add(newAdorner, ComponentToAdorner(component.ZOrder, level));
    }

    /// <summary>Updates the z-order of a component and of the components of its z-level that have the same or a higher z-order.</summary>
    /// <param name="component">The component.</param>
    internal void UpdateComponentZOrder(IAnnotationComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        var level = GetComponentLevel(component);
        if (FindAnnotationAdorner(component) is not { } adorner)
        {
            return;
        }

        _adornerLayer.SetAdornerZOrder(adorner, ComponentToAdorner(component.ZOrder, level));
        var lastZOrder = component.ZOrder + 1;
        foreach (var topAdorner in GetTopAnnotationAdorners(level, component))
        {
            topAdorner.AnnotationComponent!.ZOrder = lastZOrder;
            _adornerLayer.SetAdornerZOrder(topAdorner, ComponentToAdorner(lastZOrder, level));
            lastZOrder++;
        }
    }

    /// <summary>Gets the next free z-order of a z-level.</summary>
    /// <param name="adornerLayer">The layer.</param>
    /// <param name="level">The z-level.</param>
    /// <returns>The z-order after the highest one in the level.</returns>
    private static int GetNextZOrder(AdornerLayer adornerLayer, int level)
    {
        var result = 0;
        var count = VisualTreeHelper.GetChildrenCount(adornerLayer);
        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(adornerLayer, index) is AnnotationAdorner { AnnotationComponent: { } component }
                && GetComponentLevel(component) == level
                && component.ZOrder >= result)
            {
                result = component.ZOrder + 1;
            }
        }

        return result;
    }

    /// <summary>Gets the z-level of a component from the level that was registered for its type.</summary>
    /// <param name="component">The component.</param>
    /// <returns>The level, where lower levels are drawn on top; level 0 for a type that has none.</returns>
    private static int GetComponentLevel(IAnnotationComponent component) => ZLevels.TryGetValue(component.GetType(), out var level) ? level : DefaultLevel;

    /// <summary>Converts the z-order of a component to the z-order of its adorner, which is shifted into the range of the level and limited to it.</summary>
    /// <param name="order">The z-order of the component.</param>
    /// <param name="level">The z-level.</param>
    /// <returns>The z-order of the adorner.</returns>
    private static int ComponentToAdorner(int order, int level)
    {
        if (!ZRanges.TryGetValue(level, out var range))
        {
            return order;
        }

        var result = unchecked(order + range.Min);
        if (result < range.Min)
        {
            result = range.Min;
        }

        return result > range.Max ? range.Max : result;
    }

    /// <summary>Adds an adorner to a list that is sorted by the z-order of the components, after the last adorner with a smaller or the same z-order.</summary>
    /// <param name="adorners">The list.</param>
    /// <param name="adorner">The adorner.</param>
    private static void AddAdorner(List<AnnotationAdorner> adorners, AnnotationAdorner adorner)
    {
        var index = adorners.Count;
        while (index > 0 && adorners[index - 1].AnnotationComponent!.ZOrder > adorner.AnnotationComponent!.ZOrder)
        {
            index--;
        }

        adorners.Insert(index, adorner);
    }

    /// <summary>Tests whether a component is the one that this context was created for.</summary>
    /// <param name="component">The component.</param>
    /// <returns>True when it is.</returns>
    private bool IsInternalComponent(IAnnotationComponent component) => _annotationAdorner is not null && ReferenceEquals(component, _annotationAdorner.AnnotationComponent);

    /// <summary>Finds the adorner of a component by searching the adorners of the annotated element in the layer.</summary>
    /// <param name="component">The component.</param>
    /// <returns>The adorner, or null when there is none.</returns>
    private AnnotationAdorner? FindAnnotationAdorner(IAnnotationComponent component)
    {
        if (component.AnnotatedElement is not { } element || _adornerLayer.GetAdorners(element) is not { } adorners)
        {
            return null;
        }

        foreach (var adorner in adorners)
        {
            if (adorner is AnnotationAdorner annotationAdorner && ReferenceEquals(annotationAdorner.AnnotationComponent, component))
            {
                return annotationAdorner;
            }
        }

        return null;
    }

    /// <summary>Finds the adorners of a z-level that are above or at the z-order of a component.</summary>
    /// <param name="level">The z-level.</param>
    /// <param name="component">The component.</param>
    /// <returns>The adorners, sorted by z-order.</returns>
    private List<AnnotationAdorner> GetTopAnnotationAdorners(int level, IAnnotationComponent component)
    {
        List<AnnotationAdorner> result = [];
        var count = VisualTreeHelper.GetChildrenCount(_adornerLayer);
        for (var index = 0; index < count; index++)
        {
            if (VisualTreeHelper.GetChild(_adornerLayer, index) is AnnotationAdorner { AnnotationComponent: { } other } adorner
                && !ReferenceEquals(other, component)
                && GetComponentLevel(other) == level
                && other.ZOrder >= component.ZOrder)
            {
                AddAdorner(result, adorner);
            }
        }

        return result;
    }

    /// <summary>Gets the adorner of a component.</summary>
    /// <param name="component">The component.</param>
    /// <returns>The adorner.</returns>
    private AnnotationAdorner GetAnnotationAdorner(IAnnotationComponent component)
    {
        ArgumentNullException.ThrowIfNull(component);
        return IsInternalComponent(component)
            ? _annotationAdorner!
            : FindAnnotationAdorner(component) ?? throw new InvalidOperationException("The component is not in the presentation context.");
    }

    /// <summary>The range of adorner z-orders of a z-level.</summary>
    private readonly struct ZRange
    {
        /// <summary>Initializes a new instance of the <see cref="ZRange"/> struct; the ends are put in order.</summary>
        /// <param name="min">One end of the range.</param>
        /// <param name="max">The other end of the range.</param>
        internal ZRange(int min, int max)
        {
            Min = Math.Min(min, max);
            Max = Math.Max(min, max);
        }

        /// <summary>Gets the smallest adorner z-order of the level.</summary>
        internal int Min { get; }

        /// <summary>Gets the largest adorner z-order of the level.</summary>
        internal int Max { get; }
    }
}
