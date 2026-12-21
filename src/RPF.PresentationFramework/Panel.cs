// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;

namespace System.Windows.Controls;

/// <summary>Provides panel behavior.</summary>
[Localizability(LocalizationCategory.Ignore)]
[Markup.ContentProperty(nameof(Children))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares Panel abstract without abstract members; adding an abstract member would change its API.")]
public abstract partial class Panel : FrameworkElement, Markup.IAddChild
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(
        nameof(Background),
        typeof(Brush),
        typeof(Panel),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>Identifies the attached drawing-order dependency property.</summary>
    public static readonly DependencyProperty ZIndexProperty = DependencyProperty.RegisterAttached(
        "ZIndex",
        typeof(int),
        typeof(Panel),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.None) { PropertyChangedCallback = ZIndexChanged });

    /// <summary>Shares the stateless cursor used before any logical child exists.</summary>
    internal static readonly IEnumerator EmptyLogicalChildren = new EmptyLogicalEnumerator();

    /// <summary>The cached children in drawing order, or null for source order.</summary>
    private Visual[]? _drawingChildren;

    /// <summary>Whether child membership or an attached index changed.</summary>
    private bool _drawingOrderDirty = true;

    /// <summary>Retains child slots only after collection use.</summary>
    private UIElementCollection? _children;

    /// <summary>Initializes a new instance of the <see cref="Panel"/> class.</summary>
    protected Panel()
    {
    }

#nullable disable annotations

    /// <summary>Gets the children.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public UIElementCollection Children => InternalChildren;

#nullable restore annotations

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets children sorted by index, preserving source order for equal indices.</summary>
    public override IReadOnlyList<Visual> DrawingChildren
    {
        get
        {
            VerifyAccess();
            if (_drawingOrderDirty)
            {
                UpdateDrawingOrder();
            }

            return _drawingChildren ?? VisualChildren;
        }
    }

    /// <summary>Gets the children that are logical children: the child collection when the panel is not an items host and has children, otherwise null.</summary>
    internal UIElementCollection? OwnedLogicalChildren => !IsItemsHost && _children is { Count: > 0 } ? _children : null;

    /// <summary>Gets whether the panel hits its own bounds: as in WPF, a panel takes a point that no child takes only where it draws its background.</summary>
    internal override bool HitsOwnBounds => Background is not null;

#nullable disable annotations

    /// <summary>Gets the cached collection supplied by the panel's collection factory.</summary>
    protected internal UIElementCollection InternalChildren
    {
        get
        {
            VerifyAccess();
            VerifyItemsHostOwner();
            return IsItemsHost && _generatedItemsOwner is not null
                ? GetGeneratedItemsChildren()
                : _children ??= CreateUIElementCollection(this);
        }
    }

#nullable restore annotations

    /// <summary>Gets the actual manually owned logical children.</summary>
    protected internal override IEnumerator LogicalChildren
    {
        get
        {
            VerifyAccess();
            return OwnedLogicalChildren?.GetEnumerator() ?? EmptyLogicalChildren;
        }
    }

    /// <inheritdoc/>
    protected override int VisualChildrenCount => _children?.Count ?? 0;

    /// <summary>Gets the drawing index of an element.</summary>
    /// <param name="element">The element whose index is read.</param>
    /// <returns>The drawing index.</returns>
    public static int GetZIndex(UIElement element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(ZIndexProperty)!;
    }

    /// <summary>Sets the drawing index of an element.</summary>
    /// <param name="element">The element whose index is set.</param>
    /// <param name="value">The drawing index.</param>
    public static void SetZIndex(UIElement element, int value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ZIndexProperty, value);
    }

#nullable disable annotations

    /// <summary>Creates a collection with this visual owner and the supplied logical owner.</summary>
    /// <param name="logicalParent">The optional logical parent of collection members.</param>
    /// <returns>The new child collection.</returns>
    protected virtual UIElementCollection CreateUIElementCollection(FrameworkElement logicalParent) => new(this, logicalParent);

#nullable restore annotations

    /// <summary>Adds a UIElement supplied by the markup reader.</summary>
    /// <param name="value">The child object.</param>
    void Markup.IAddChild.AddChild(object value)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(value);
        if (IsItemsHost)
        {
            throw new InvalidOperationException(ExplicitItemsHostChildrenMessage);
        }

        if (value is not UIElement child)
        {
            throw new ArgumentException(
                $"Parameter is unexpected type '{value.GetType()}'. Expected type is '{typeof(UIElement)}'.",
                nameof(value));
        }

        _ = Children.Add(child);
    }

    /// <summary>Accepts null and insignificant markup whitespace.</summary>
    /// <param name="text">The markup text.</param>
    void Markup.IAddChild.AddText(string text)
    {
        VerifyAccess();
        if (text is null)
        {
            return;
        }

        foreach (var character in text)
        {
            if (!char.IsWhiteSpace(character))
            {
                throw new ArgumentException($"'{text}' text cannot be added because text is not valid in this element.");
            }
        }
    }

    /// <inheritdoc/>
    protected override Visual GetVisualChild(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _children?.Count ?? 0);
        return _children![index];
    }

    /// <summary>Discards drawing order after child membership changes.</summary>
    protected override void OnVisualChildrenChanged()
    {
        _drawingOrderDirty = true;
        _drawingChildren = null;
        base.OnVisualChildrenChanged();
    }

    /// <summary>Invalidates the visual when a dependency property changes.</summary>
    /// <param name="e">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        InvalidateRenderOnly();
    }

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(Background, null, new(0, 0, ActualWidth, ActualHeight));
    }

    /// <summary>Invalidates drawing order without invalidating panel layout.</summary>
    /// <param name="target">The changed element.</param>
    /// <param name="args">The property change.</param>
    private static void ZIndexChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not UIElement { ParentVisual: Panel panel })
        {
            return;
        }

        panel._drawingOrderDirty = true;
        panel._drawingChildren = null;
        panel.InvalidateRenderOnly();
    }

    /// <summary>Rebuilds drawing order only when indices are out of source order.</summary>
    private void UpdateDrawingOrder()
    {
        var children = VisualChildren;
        var ordered = true;
        var previous = int.MinValue;
        for (var index = 0; index < children.Count; index++)
        {
            var drawingIndex = children[index] is UIElement element ? GetZIndex(element) : 0;
            if (drawingIndex < previous)
            {
                ordered = false;
                break;
            }

            previous = drawingIndex;
        }

        if (ordered)
        {
            _drawingChildren = null;
            _drawingOrderDirty = false;
            return;
        }

        var entries = new DrawingOrderEntry[children.Count];
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            entries[index] = new(child, child is UIElement element ? GetZIndex(element) : 0, index);
        }

        Array.Sort(entries, static (left, right) =>
        {
            var comparison = left.ZIndex.CompareTo(right.ZIndex);
            return comparison != 0 ? comparison : left.SourceIndex.CompareTo(right.SourceIndex);
        });
        var drawingChildren = new Visual[children.Count];
        for (var index = 0; index < entries.Length; index++)
        {
            drawingChildren[index] = entries[index].Child;
        }

        _drawingChildren = drawingChildren;
        _drawingOrderDirty = false;
    }

    /// <summary>A child and its stable drawing-order key.</summary>
    /// <param name="Child">The child visual.</param>
    /// <param name="ZIndex">The attached drawing index.</param>
    /// <param name="SourceIndex">The original visual position.</param>
    private readonly record struct DrawingOrderEntry(Visual Child, int ZIndex, int SourceIndex);

    /// <summary>Enumerates no children without allocating a collection or mutable cursor.</summary>
    private sealed class EmptyLogicalEnumerator : IEnumerator
    {
        /// <inheritdoc/>
        public object Current => throw new InvalidOperationException();

        /// <inheritdoc/>
        public bool MoveNext() => false;

        /// <inheritdoc/>
        public void Reset()
        {
        }
    }
}
