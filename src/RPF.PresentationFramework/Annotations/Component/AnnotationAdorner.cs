// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/AnnotationAdorner.cs.
using System.Windows.Documents;

namespace MS.Internal.Annotations.Component;

/// <summary>An adorner that wraps one annotation component, which is its only visual child, and bridges the component and the adorner layer.</summary>
internal sealed class AnnotationAdorner : Adorner
{
    /// <summary>The wrapped component, or null after the adorner was removed from its layer.</summary>
    private IAnnotationComponent? _annotationComponent;

    /// <summary>The element whose layout update the adorner waits for, to place the component again.</summary>
    private UIElement? _annotatedElement;

    /// <summary>Initializes a new instance of the <see cref="AnnotationAdorner"/> class.</summary>
    /// <param name="component">The component to wrap, which must be a UI element.</param>
    /// <param name="annotatedElement">The element that is annotated.</param>
    internal AnnotationAdorner(IAnnotationComponent component, UIElement annotatedElement)
        : base(annotatedElement)
    {
        if (component is not UIElement element)
        {
            throw new ArgumentException("The annotation component must be a UI element.", nameof(component));
        }

        _annotationComponent = component;
        AddVisualChild(element);
    }

    /// <summary>Gets the component that the adorner wraps.</summary>
    internal IAnnotationComponent? AnnotationComponent => _annotationComponent;

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _annotationComponent is null ? 0 : 1;

    /// <summary>Asks the component for its transform relative to the annotated element.</summary>
    /// <param name="transform">The transform to the adorned element.</param>
    /// <returns>The transform to the component.</returns>
    public override GeneralTransform? GetDesiredTransform(GeneralTransform transform)
    {
        if (_annotationComponent is null)
        {
            return null;
        }

        transform = base.GetDesiredTransform(transform);
        var componentTransform = _annotationComponent.GetDesiredTransform(transform);
        if (_annotationComponent.AnnotatedElement is not { } annotated)
        {
            return null;
        }

        if (componentTransform is not null)
        {
            return componentTransform;
        }

        // The component cannot place itself yet, since the text view is not valid: try again after the next layout.
        _annotatedElement = annotated;
        annotated.LayoutUpdated += OnLayoutUpdated;
        return transform;
    }

    /// <summary>Removes the component from the visual children, when the adorner leaves its layer.</summary>
    internal void RemoveChildren()
    {
        if (_annotationComponent is not UIElement element)
        {
            return;
        }

        RemoveVisualChild(element);
        _annotationComponent = null;
    }

    /// <summary>Measures and places the component again, after what its transform depends on changed.</summary>
    internal void InvalidateTransform()
    {
        InvalidateMeasure();
        (ParentVisual as UIElement)?.InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        if (index != 0 || _annotationComponent is not UIElement element)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "The adorner has one visual child.");
        }

        return element;
    }

    /// <summary>Measures the component without a limit and takes no space itself.</summary>
    /// <param name="constraint">The available size, which is not used.</param>
    /// <returns>An empty size.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        (_annotationComponent as UIElement)?.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        return default;
    }

    /// <summary>Places the component at the origin of the adorner, with the size it asked for.</summary>
    /// <param name="finalSize">The size the adorner is given.</param>
    /// <returns>The size that the adorner is given for the component.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        var element = _annotationComponent as UIElement;
        element?.Arrange(new(element.DesiredSize));
        return finalSize;
    }

    /// <summary>Places the component again after the annotated element updated its layout.</summary>
    /// <param name="sender">The annotated element.</param>
    /// <param name="args">Not used.</param>
    private void OnLayoutUpdated(object? sender, EventArgs args)
    {
        if (_annotatedElement is { } annotated)
        {
            annotated.LayoutUpdated -= OnLayoutUpdated;
            _annotatedElement = null;
        }

        if (_annotationComponent is not { AttachedAnnotations.Count: > 0 } component)
        {
            return;
        }

        component.PresentationContext?.Host.InvalidateMeasure();
        InvalidateMeasure();
    }
}
