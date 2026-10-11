// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Reserves the adorned element's layout size inside a validation error template.</summary>
[ContentProperty(nameof(Child))]
public class AdornedElementPlaceholder : FrameworkElement, IAddChild
{
    /// <summary>Stores the optional logical and visual child.</summary>
    private UIElement? _child;

    /// <summary>Gets the element whose rendered size this placeholder reserves.</summary>
#nullable disable annotations
    public UIElement AdornedElement => TemplatedAdorner?.AdornedElement;
#nullable restore annotations

    /// <summary>Gets or sets the optional logical and visual child.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public virtual UIElement Child
#nullable restore annotations
    {
        get => _child;
        set
        {
            if (ReferenceEquals(_child, value))
            {
                return;
            }

            var previous = _child;
            RemoveVisualChild(previous);
            RemoveLogicalChild(previous);
            _child = value;
            AddVisualChild(value);
            AddLogicalChild(value);
            InvalidateMeasure();
        }
    }

    /// <summary>Gets an enumerator over the single logical child.</summary>
    protected internal override IEnumerator LogicalChildren => new ChildEnumerator(_child);

    /// <summary>Gets the number of visual children.</summary>
    protected override int VisualChildrenCount => _child is null ? 0 : 1;

    /// <summary>Gets the validation adorner and registers its first alignment reference.</summary>
    private TemplatedAdorner? TemplatedAdorner
    {
        get
        {
            if (field is null && TemplatedParent is FrameworkElement owner && owner.ParentVisual is TemplatedAdorner adorner)
            {
                field = adorner;
                adorner.ReferenceElement ??= this;
            }

            return field;
        }
    }

    /// <summary>Gets the child at visual index zero.</summary>
    /// <param name="index">The visual child index.</param>
    /// <returns>The retained child.</returns>
    protected override Visual GetVisualChild(int index)
    {
        if (_child is null || index != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(index),
                index,
                "Specified index is out of range or child at index is null. " +
                "Do not call this method if VisualChildrenCount returns zero, indicating that the Visual has no children.");
        }

        return _child;
    }

    /// <summary>Requires an owning template before publishing initialization.</summary>
    /// <param name="e">The initialization event data.</param>
    protected override void OnInitialized(EventArgs e)
    {
        RequireTemplate();
        base.OnInitialized(e);
    }

    /// <summary>Measures the child against the adorned element's rendered size.</summary>
    /// <param name="constraint">The available layout size.</param>
    /// <returns>The adorned element's rendered size, or zero for an unrelated template.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF AdornedElementPlaceholder override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF AdornedElementPlaceholder override parameter name.")]
    protected override Size MeasureOverride(Size constraint)
    {
        RequireTemplate();
        if (AdornedElement is not { } element)
        {
            return default;
        }

        var size = element.RenderSize;
        Child?.Measure(size);
        return size;
    }

    /// <summary>Arranges the child to fill the allocated placeholder rectangle.</summary>
    /// <param name="arrangeBounds">The allocated placeholder size.</param>
    /// <returns>The allocated size.</returns>
    [SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF AdornedElementPlaceholder override parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF AdornedElementPlaceholder override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        Child?.Arrange(new Rect(arrangeBounds));
        return arrangeBounds;
    }

    /// <summary>Accepts one visual child through the virtual content property.</summary>
    /// <param name="value">The proposed child.</param>
    void IAddChild.AddChild(object value)
    {
        if (value is null)
        {
            return;
        }

        if (value is not UIElement child)
        {
            throw new ArgumentException($"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(UIElement)}'.", nameof(value));
        }

        if (Child is not null)
        {
            throw new ArgumentException($"'{GetType()}' already has a child and cannot add '{value.GetType()}'. '{GetType()}' can accept only one child.");
        }

        Child = child;
    }

    /// <summary>Accepts markup whitespace and rejects content text.</summary>
    /// <param name="text">The markup text.</param>
    void IAddChild.AddText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
    }

    /// <summary>Rejects use outside a template.</summary>
    private void RequireTemplate()
    {
        if (TemplatedParent is not null)
        {
            return;
        }

        throw new InvalidOperationException("Can only use AdornedElementPlaceholder as part of Template.");
    }

    /// <summary>Enumerates a captured logical child.</summary>
    /// <param name="child">The captured child, if any.</param>
    private sealed class ChildEnumerator(UIElement? child) : IEnumerator
    {
        /// <summary>Stores the current enumeration position.</summary>
        private int _position = -1;

        /// <summary>Gets the current logical child.</summary>
#nullable disable annotations
        public object Current => _position == 0 ? child : null;
#nullable restore annotations

        /// <summary>Advances to the child, if one was captured.</summary>
        /// <returns>Whether the child is current.</returns>
        public bool MoveNext()
        {
            if (_position < 0 && child is not null)
            {
                _position = 0;
                return true;
            }

            _position = 1;
            return false;
        }

        /// <summary>Restarts the captured enumeration.</summary>
        public void Reset() => _position = -1;
    }
}
