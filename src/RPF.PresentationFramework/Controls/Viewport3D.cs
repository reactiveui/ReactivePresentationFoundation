// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;
using System.Windows.Media.Media3D;
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Arranges a native-rendered three-dimensional scene within the ordinary desktop layout tree.</summary>
[ContentProperty("Children")]
public class Viewport3D : FrameworkElement, IAddChild
{
    /// <summary>Identifies the camera dependency property.</summary>
    public static readonly DependencyProperty CameraProperty = Viewport3DVisual.CameraProperty.AddOwner(
        typeof(Viewport3D),
        new FrameworkPropertyMetadata(
            new PerspectiveCamera(),
            static (owner, args) =>
            {
                if (ReferenceEquals(args.OldValue, args.NewValue))
                {
                    return;
                }

                ((Viewport3D)owner).OwnedViewport.Camera = args.NewValue as Camera;
            }));

    /// <summary>Identifies the read-only collection of owned three-dimensional visual children.</summary>
    public static readonly DependencyProperty ChildrenProperty;

    /// <summary>Authorizes this control's per-instance bridge collection assignment.</summary>
    private static readonly DependencyPropertyKey ChildrenPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(Children),
        typeof(Visual3DCollection),
        typeof(Viewport3D),
        new FrameworkPropertyMetadata(null));

    /// <summary>Retains the single owned viewport visual bridge.</summary>
    private Viewport3DVisual? _viewport;

    /// <summary>Records whether the control has joined a visual parent.</summary>
    private bool _wasAttached;

    /// <summary>Initializes static members of the <see cref="Viewport3D"/> class.</summary>
    static Viewport3D() => ChildrenProperty = ChildrenPropertyKey.DependencyProperty;

    /// <summary>Initializes a new instance of the <see cref="Viewport3D"/> class.</summary>
    public Viewport3D() => _ = OwnedViewport;

    /// <summary>Gets or sets the scene camera.</summary>
    public Camera? Camera
    {
        get => GetValue(CameraProperty) as Camera;
        set => SetValue(CameraProperty, value);
    }

    /// <summary>Gets the actual viewport visual's owned three-dimensional children.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children => (Visual3DCollection)GetValue(ChildrenProperty)!;

    /// <inheritdoc/>
    protected override int VisualChildrenCount
    {
        get
        {
            _ = OwnedViewport;
            return 1;
        }
    }

    /// <summary>Gets the owner-thread viewport bridge established during construction.</summary>
    private Viewport3DVisual OwnedViewport
    {
        get
        {
            VerifyAccess();
            return _viewport ?? CreateViewport();
        }
    }

    /// <summary>Arranges the native viewport in the allocated content rectangle.</summary>
    /// <param name="finalSize">The allocated content size.</param>
    /// <returns>The size retained by the layout protocol.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        OwnedViewport.Viewport = new(0, 0, finalSize.Width, finalSize.Height);
        return finalSize;
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override Visual GetVisualChild(int index)
#nullable restore annotations
        => index == 0 ? OwnedViewport : throw new ArgumentOutOfRangeException(nameof(index));

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        _ = OwnedViewport;
        return base.MeasureOverride(availableSize);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, VisibilityProperty) || (Visibility)e.NewValue! == Visibility.Visible)
        {
            return;
        }

        RetireViewport();
    }

    /// <inheritdoc/>
    protected override void OnVisualParentChanged()
    {
        if (ParentVisual is not null)
        {
            _wasAttached = true;
            _ = OwnedViewport;
            base.OnVisualParentChanged();
            return;
        }

        base.OnVisualParentChanged();
        if (!_wasAttached)
        {
            return;
        }

        _wasAttached = false;
        RetireViewport();
    }

    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(value);
        if (value is not Visual3D child)
        {
            throw new ArgumentException("Viewport3D accepts Visual3D children.", nameof(value));
        }

        Children.Add(child);
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        throw new ArgumentException("Viewport3D does not accept text content.", nameof(text));
    }

    /// <summary>Initializes local child identity before committing the single owned visual bridge.</summary>
    /// <returns>The attached viewport visual.</returns>
    private Viewport3DVisual CreateViewport()
    {
        Viewport3DVisual viewport = new() { CanBeInheritanceContext = false, InheritanceContextForChildren = this };
        _viewport = viewport;
        SetValue(ChildrenPropertyKey, viewport.Children);
        AttachVisual(viewport);
        return viewport;
    }

    /// <summary>Retires an existing native target without creating an unused bridge.</summary>
    private void RetireViewport()
    {
        if (_viewport is not { } viewport)
        {
            return;
        }

        ViewportRendering.RetireTarget(viewport);
    }
}
