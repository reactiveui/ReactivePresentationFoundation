// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Markup;
using System.Windows.Media.Effects;
using RPF.Presentation;

namespace System.Windows.Media.Media3D;

/// <summary>Owns three-dimensional visuals and projects their retained scene into a two-dimensional rectangle.</summary>
[ContentProperty("Children")]
public sealed class Viewport3DVisual : Visual
{
    /// <summary>Identifies the camera dependency property.</summary>
    public static readonly DependencyProperty CameraProperty = DependencyProperty.Register(
        nameof(Camera),
        typeof(Camera),
        typeof(Viewport3DVisual),
        new(new PerspectiveCamera()));

    /// <summary>Identifies the viewport rectangle dependency property.</summary>
    public static readonly DependencyProperty ViewportProperty = DependencyProperty.Register(
        nameof(Viewport),
        typeof(Rect),
        typeof(Viewport3DVisual),
        new(Rect.Empty));

    /// <summary>Stores the children value.</summary>
    private Visual3DCollection? _children;

    /// <summary>Stores the scene value.</summary>
    private ViewportSceneSource? _scene;

    /// <summary>Stores the cameraSubscription value.</summary>
    private WeakSceneSubscription? _cameraSubscription;

    /// <summary>Stores the sceneRevision value.</summary>
    private ulong _sceneRevision = 1;

    /// <summary>Stores the cameraRevision value.</summary>
    private ulong _cameraRevision = 1;

    /// <summary>Stores the opacity value.</summary>
    private double _opacity = 1;

    /// <summary>Stores the wasAttached value.</summary>
    private bool _wasAttached;

    /// <summary>Gets or sets the camera used to project the scene.</summary>
    public Camera? Camera
    {
        get => GetValue(CameraProperty) as Camera;
        set => SetValue(CameraProperty, value);
    }

    /// <summary>Gets the owned three-dimensional visual children.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children
    {
        get
        {
            VerifyAccess();
            return _children ??= new(this);
        }
    }

    /// <summary>Gets or sets the retired bitmap effect.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 Viewport3DVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffect BitmapEffect
#nullable restore annotations
    {
        get => VisualBitmapEffect;
        set => VisualBitmapEffect = value;
    }

    /// <summary>Gets or sets the retired bitmap effect input.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 Viewport3DVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffectInput BitmapEffectInput
#nullable restore annotations
    {
        get => VisualBitmapEffectInput;
        set => VisualBitmapEffectInput = value;
    }

    /// <summary>Gets or sets the local geometry clip.</summary>
#nullable disable annotations
    public Geometry Clip
#nullable restore annotations
    {
        get => VisualClip!;
        set => VisualClip = value;
    }

    /// <summary>Gets or sets the two-dimensional viewport rectangle.</summary>
    public Rect Viewport
    {
        get => (Rect)GetValue(ViewportProperty)!;
        set => SetValue(ViewportProperty, value);
    }

    /// <summary>Gets or sets the local transform applied before the parent offset.</summary>
#nullable disable annotations
    public Transform Transform
#nullable restore annotations
    {
        get => LocalTransform!;
        set => LocalTransform = value;
    }

    /// <summary>Gets or sets the translation relative to the parent.</summary>
    public Vector Offset
    {
        get => VisualOffset;
        set => VisualOffset = value;
    }

    /// <summary>Gets or sets the opacity applied when composing the rendered viewport.</summary>
    public double Opacity
    {
        get
        {
            VerifyAccess();
            return _opacity;
        }

        set
        {
            VerifyAccess();

            // WPF compares using IEEE equality, so each NaN assignment updates the stored value.
            if (!double.IsNaN(value) && _opacity.CompareTo(value) == 0)
            {
                return;
            }

            _opacity = value;
            InvalidateVisual();
        }
    }

    /// <summary>Gets or sets the brush whose alpha multiplies the rendered viewport.</summary>
#nullable disable annotations
    public Brush OpacityMask
#nullable restore annotations
    {
        get => VisualOpacityMask;
        set => VisualOpacityMask = value;
    }

    /// <summary>Gets the two-dimensional visual parent.</summary>
    public DependencyObject? Parent
    {
        get
        {
            VerifyAccess();
            return ParentVisual;
        }
    }

    /// <summary>Gets the viewport's retained drawing-surface rectangle.</summary>
    public Rect ContentBounds
    {
        get
        {
            VerifyAccess();
            var rectangle = Viewport;
            if (!IsFiniteViewport(rectangle))
            {
                return Rect.Empty;
            }

            return (_children?.Count ?? 0) == 0 || Camera is null ? default : rectangle;
        }
    }

    /// <summary>Gets the local bounds of the viewport's retained drawing surface.</summary>
    public Rect DescendantBounds => ContentBounds;

    /// <summary>Gets or sets the element that is the inheritance context of the child visuals, because a two-dimensional visual cannot be one.</summary>
    internal DependencyObject? InheritanceContextForChildren { get; set; }

    /// <summary>Gets the lazily owned scene source.</summary>
    internal ViewportSceneSource SceneSource
    {
        get
        {
            VerifyAccess();
            return _scene ??= new(this);
        }
    }

    /// <summary>Gets the current scene revision.</summary>
    internal ulong SceneRevision
    {
        get
        {
            VerifyAccess();
            return _sceneRevision;
        }
    }

    /// <summary>Gets the current camera revision.</summary>
    internal ulong CameraRevision
    {
        get
        {
            VerifyAccess();
            return _cameraRevision;
        }
    }

    /// <summary>Enumerates point-projected intersections synchronously.</summary>
    /// <param name="filterCallback">The filter callback value.</param>
    /// <param name="resultCallback">The result callback value.</param>
    /// <param name="hitTestParameters">The hit test parameters value.</param>
    public void HitTest(HitTestFilterCallback? filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters) =>
        VisualTreeHelper.HitTest(this, filterCallback, resultCallback, hitTestParameters);

    /// <summary>Gets a two-dimensional result when projected scene geometry is intersected.</summary>
    /// <param name="point">The point to transform.</param>
    /// <returns>The computed value.</returns>
    public HitTestResult? HitTest(Point point)
    {
        var result = VisualTreeHelper.HitTest(this, point);
        return result is null ? null : new PointHitTestResult(this, point);
    }

    /// <summary>Retains a scene identity for native rendering inside the current drawing state.</summary>
    /// <param name="context">The context value.</param>
    public override void RenderDrawing(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        VerifyAccess();
        var rectangle = Viewport;
        if (!HasDrawableArea(rectangle) || Camera is null || double.IsNaN(_opacity) || _opacity <= 0)
        {
            return;
        }

        context.DrawViewport(this, rectangle, Math.Min(_opacity, 1));
    }

    /// <summary>Checks whether the viewport can be used to render or pick scene geometry.</summary>
    /// <param name="rectangle">The viewport rectangle.</param>
    /// <returns>Whether the rectangle has positive finite dimensions and a finite position.</returns>
    internal static bool HasDrawableArea(Rect rectangle) => rectangle.Width > 0 && rectangle.Height > 0 && IsFiniteViewport(rectangle);

    /// <summary>Projects the scene's combined bounds for two-dimensional geometry hit-test traversal.</summary>
    /// <returns>The projected scene bounds in the viewport's local coordinates.</returns>
    internal Rect GetGeometryHitTestBounds()
    {
        var rectangle = Viewport;
        if (rectangle.IsEmpty || Camera is not { } camera)
        {
            return Rect.Empty;
        }

        var sceneBounds = SceneHitTester.GetSceneBounds(this);
        if (sceneBounds.IsEmpty)
        {
            return Rect.Empty;
        }

        camera.GetCoordinateMatrices(rectangle.Width / rectangle.Height, out var view, out var projection);
        var bounds = ProjectedBounds.Project(sceneBounds, view * projection);
        var mapping = Visual3D.CreateViewportMapping(rectangle);
        bounds.Transform(new(mapping.M11, 0, 0, mapping.M22, mapping.OffsetX, mapping.OffsetY));
        return bounds;
    }

    /// <summary>Reconciles the effective visibility of the elements that surfaces of this viewport host.</summary>
    internal void RefreshHostedVisibility()
    {
        if (_children is null)
        {
            return;
        }

        foreach (var child in _children)
        {
            RefreshHostedVisibility(child);
        }
    }

    /// <summary>Lists the visuals that surfaces of this viewport host, in tree order.</summary>
    /// <returns>The hosted visuals, or null when no surface hosts a visual.</returns>
    internal List<Visual>? GetHostedVisuals()
    {
        List<Visual>? hosted = null;
        if (_children is null)
        {
            return hosted;
        }

        foreach (var child in _children)
        {
            AppendHostedVisuals(child, ref hosted);
        }

        return hosted;
    }

    /// <summary>Stores the InvalidateScene value.</summary>
    internal void InvalidateScene()
    {
        VerifyAccess();
        _sceneRevision = checked(_sceneRevision + 1);
        InvalidateVisual();
    }

    /// <inheritdoc/>
#nullable disable annotations
    protected override GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters) =>
        throw new NotSupportedException("'GeometryHitTestParameters' HitTestParameters are not supported on 'Viewport3DVisual'.");
#nullable restore annotations

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (ReferenceEquals(e.Property, CameraProperty))
        {
            _cameraSubscription?.Dispose();
            _cameraSubscription = WeakSceneSubscription.Create(e.NewValue as Camera, this, static viewport => viewport.InvalidateCamera());
            InvalidateCamera();
            if (e.NewValue is null)
            {
                _scene?.RetireTarget();
            }
        }
        else if (ReferenceEquals(e.Property, ViewportProperty))
        {
            InvalidateCamera();
            var rectangle = (Rect)e.NewValue!;
            if (!HasDrawableArea(rectangle))
            {
                _scene?.RetireTarget();
            }
        }
    }

    /// <inheritdoc/>
    protected override void OnVisualParentChanged()
    {
        base.OnVisualParentChanged();
        if (ParentVisual is not null)
        {
            _wasAttached = true;
        }
        else if (_wasAttached)
        {
            _wasAttached = false;
            _scene?.RetireTarget();
        }
    }

    /// <summary>Adds the visual that a surface hosts, and those of every surface below it, to a list.</summary>
    /// <param name="visual">The three-dimensional visual to visit.</param>
    /// <param name="hosted">The list, created when the first hosted visual is found.</param>
    private static void AppendHostedVisuals(Visual3D visual, ref List<Visual>? hosted)
    {
        if (visual is Viewport2DVisual3D { Visual: { } root })
        {
            (hosted ??= []).Add(root);
        }

        for (var index = 0; index < visual.ChildCount; index++)
        {
            AppendHostedVisuals(visual.ChildAt(index), ref hosted);
        }
    }

    /// <summary>Reconciles the visibility of the visual a surface hosts and of every surface below it.</summary>
    /// <param name="visual">The three-dimensional visual to visit.</param>
    private static void RefreshHostedVisibility(Visual3D visual)
    {
        if (visual is Viewport2DVisual3D { Visual: { } hosted })
        {
            UIElement.UpdateIsVisibleSubtree(hosted);
        }

        for (var index = 0; index < visual.ChildCount; index++)
        {
            RefreshHostedVisibility(visual.ChildAt(index));
        }
    }

    /// <summary>Checks whether all viewport coordinates are finite.</summary>
    /// <param name="rectangle">The viewport rectangle.</param>
    /// <returns>Whether the position and dimensions are finite.</returns>
    private static bool IsFiniteViewport(Rect rectangle) => double.IsFinite(rectangle.X) && double.IsFinite(rectangle.Y) &&
        double.IsFinite(rectangle.Width) && double.IsFinite(rectangle.Height);

    /// <summary>Stores the InvalidateCamera value.</summary>
    private void InvalidateCamera()
    {
        VerifyAccess();
        _cameraRevision = checked(_cameraRevision + 1);
        InvalidateVisual();
    }
}
