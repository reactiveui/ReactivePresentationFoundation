// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides visual behavior.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1496", Justification = "WPF declares Visual abstract with only virtual members.")]
public abstract partial class Visual : DependencyObject
{
    /// <summary>Counts the changes of the parent of any visual.</summary>
    private static int _parentChangeCount;

    /// <summary>Stores the children.</summary>
    private readonly List<Visual> _children = [];

    /// <summary>Stores the physical visual parent.</summary>
    private Visual? _parentVisual;

    /// <summary>Retains the affine mapping from local coordinates to the parent before offset.</summary>
    private Transform? _localTransform;

    /// <summary>Retains a weak resource notification callback.</summary>
    private EventHandler? _localTransformChanged;

    /// <summary>Observes changes to the retained visual clip.</summary>
    private Media3D.WeakSceneSubscription? _visualClipSubscription;

    /// <summary>Observes changes to the retained opacity mask.</summary>
    private Media3D.WeakSceneSubscription? _visualOpacityMaskSubscription;

    /// <summary>Retains the parent-relative translation from explicit positioning or completed layout.</summary>
    private Vector _visualOffset;

    /// <summary>Notifies subscribers when the invalidated changes.</summary>
    public event EventHandler? Invalidated;

    /// <summary>Gets the visual children.</summary>
    public IReadOnlyList<Visual> VisualChildren => _children;

    /// <summary>Gets children in back-to-front drawing order.</summary>
    public virtual IReadOnlyList<Visual> DrawingChildren => _children;

    /// <summary>Gets the bounds.</summary>
    public Rect Bounds { get; protected set; }

    /// <summary>Gets the number of parent changes of any visual so far; layout queues use it to know that cached tree depths may be stale.</summary>
    internal static int ParentChangeCount => Volatile.Read(ref _parentChangeCount);

    /// <summary>Gets the physical visual parent for framework code that must read it outside derived instances.</summary>
    internal Visual? ParentVisual
    {
        get => _parentVisual;
        private set
        {
            _parentVisual = value;
            _ = Interlocked.Increment(ref _parentChangeCount);
        }
    }

    /// <summary>Gets or sets whether actual visual detachment suspended layout for this subtree.</summary>
    internal bool IsLayoutSuspended { get; set; }

    /// <summary>Gets whether this visual starts an independent document layout island.</summary>
    internal bool IsLayoutIslandRoot { get; init; }

    /// <summary>Gets or sets the shared affine rendering transform.</summary>
    internal Transform? LocalTransform
    {
        get
        {
            VerifyAccess();
            return _localTransform;
        }

        set
        {
            VerifyVisualWriteAccess();
            value?.VerifyAccess();
            if (ReferenceEquals(_localTransform, value))
            {
                return;
            }

            if (_localTransform is { IsFrozen: false } previous)
            {
                previous.Changed -= _localTransformChanged;
            }

            _localTransform = value;
            if (value is { IsFrozen: false })
            {
                var weak = new WeakReference<Visual>(this);
                _localTransformChanged ??= (_, _) => OnLocalTransformChanged(weak);
                value.Changed += _localTransformChanged;
            }

            InvalidateVisualBoundsResource();
        }
    }

    /// <summary>Gets the geometry clipping this visual in local coordinates.</summary>
#nullable disable annotations
    protected internal Geometry VisualClip
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetVisualResource(ref field, value, ref _visualClipSubscription);
    }

    /// <summary>Gets the brush whose alpha multiplies the rendered visual subtree.</summary>
#nullable disable annotations
    protected internal Brush VisualOpacityMask
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetVisualResource(ref field, value, ref _visualOpacityMaskSubscription);
    }

    /// <summary>Gets the translation relative to the visual's parent.</summary>
    protected internal Vector VisualOffset
    {
        get => _visualOffset;
        protected set
        {
            VerifyVisualWriteAccess();
            if (value == _visualOffset)
            {
                return;
            }

            var bounds = Bounds;
            if (!IsResolvingLayoutBounds && !bounds.IsEmpty)
            {
                Bounds = new(value.X, value.Y, bounds.Width, bounds.Height);
            }

            _visualOffset = value;
            InvalidateVisualBoundsResource();
        }
    }

    /// <summary>Gets the parent of this visual in the visual tree.</summary>
    protected DependencyObject? VisualParent => ParentVisual;

    /// <summary>Gets or sets whether layout callbacks are still computing this visual's arrangement bounds.</summary>
    private protected bool IsResolvingLayoutBounds { get; set; }

    /// <summary>Performs the invalidate visual operation.</summary>
    public void InvalidateVisual()
    {
        VerifyAccess();
        OnRenderInvalidated();
        NotifyVisualInvalidated();
    }

    /// <summary>Performs the render drawing operation.</summary>
    /// <param name = "context">The context value.</param>
    public virtual void RenderDrawing(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
    }

    /// <summary>Dispatches point testing through the protected virtual contract.</summary>
    /// <param name="parameters">The local point parameters.</param>
    /// <returns>The derived visual's hit result.</returns>
    internal HitTestResult? HitTestContent(PointHitTestParameters parameters) => HitTestCore(parameters);

    /// <summary>Dispatches geometry testing through the protected virtual contract.</summary>
    /// <param name="parameters">The local geometry parameters.</param>
    /// <returns>The derived visual's geometry result.</returns>
    internal GeometryHitTestResult? HitTestContent(GeometryHitTestParameters parameters) => HitTestCore(parameters);

    /// <summary>Marks local retained rendering dirty without dirtying ancestor content.</summary>
    internal virtual void OnRenderInvalidated()
    {
    }

    /// <summary>Requests presentation of live resources without replacing retained drawing commands.</summary>
    internal void InvalidateVisualResource()
    {
        VerifyAccess();
        NotifyVisualInvalidated();
    }

    /// <summary>Notifies the visual that its physical parent has changed.</summary>
    /// <param name="oldParent">The captured previous parent, or null for attachment.</param>
#nullable disable annotations
    protected internal virtual void OnVisualParentChanged(DependencyObject oldParent)
#nullable restore annotations
    {
        OnVisualParentChanged();
    }

    /// <summary>Called when the set of visual children changes.</summary>
    /// <param name="visualAdded">The child that was added, or null.</param>
    /// <param name="visualRemoved">The child that was removed, or null.</param>
    protected internal virtual void OnVisualChildrenChanged(DependencyObject? visualAdded, DependencyObject? visualRemoved)
    {
    }

    /// <summary>Tests a local point against this visual's content bounds.</summary>
    /// <param name="hitTestParameters">The local point parameters.</param>
    /// <returns>The local hit, or null when the point misses the content.</returns>
#nullable disable annotations
    protected virtual HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        return VisualTreeHelper.GetContentBounds(this).Contains(hitTestParameters.HitPoint)
            ? new PointHitTestResult(this, hitTestParameters.HitPoint)
            : null;
    }

    /// <summary>Tests a local geometry against this visual's content bounds.</summary>
    /// <param name="hitTestParameters">The local geometry parameters.</param>
    /// <returns>The intersection, or null when the geometry misses the content.</returns>
#nullable disable annotations
    protected virtual GeometryHitTestResult HitTestCore(GeometryHitTestParameters hitTestParameters)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(hitTestParameters);
        var detail = new RectangleGeometry(VisualTreeHelper.GetContentBounds(this)).FillContainsWithDetail(hitTestParameters.HitGeometry);
        return detail == IntersectionDetail.Empty ? null : new GeometryHitTestResult(this, detail);
    }

    /// <summary>Performs the attach visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void AttachVisual(Visual child) => AttachVisual(child, _children.Count);

    /// <summary>Attaches a child at its requested visual position.</summary>
    /// <param name="child">The unparented child.</param>
    /// <param name="index">The insertion position.</param>
    protected void AttachVisual(Visual child, int index)
    {
        VerifyAccess();
        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        ArgumentNullException.ThrowIfNull(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, _children.Count);
        child.VerifyAccess();
        if (child.ParentVisual is not null)
        {
            throw new InvalidOperationException("A visual already has a parent.");
        }

        for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.ParentVisual)
        {
            if (ReferenceEquals(ancestor, child))
            {
                throw new InvalidOperationException("A visual cannot contain itself.");
            }
        }

        ValidateContextAttachment(child);
        _children.Insert(index, child);
        child.ParentVisual = this;
        child.IsEmptyPrecomputeDirty = true;
        child.IsPointPrecomputeDirty = true;
        InvalidateEmptyPrecompute();
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        NotifyChildChange(child, this, child._parentChangeVersion);
    }

    /// <summary>Moves a retained child without changing its parent or lifecycle state.</summary>
    /// <param name="child">The attached child.</param>
    /// <param name="index">The child's final visual position.</param>
    protected void MoveVisualChild(Visual child, int index)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(child);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _children.Count);
        child.VerifyAccess();
        var previousIndex = IndexOfChildIdentity(child);
        if (!ReferenceEquals(child.ParentVisual, this) || previousIndex < 0)
        {
            throw new InvalidOperationException("The visual is not a child of this parent.");
        }

        if (previousIndex == index)
        {
            return;
        }

        _children.RemoveAt(previousIndex);
        _children.Insert(index, child);
        InvalidateEmptyPrecompute();
        OnVisualChildrenChanged();
    }

    /// <summary>Performs the detach visual operation.</summary>
    /// <param name = "child">The child value.</param>
    protected void DetachVisual(Visual child)
    {
        VerifyAccess();
        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        var index = IndexOfChildIdentity(child);
        if (index < 0)
        {
            return;
        }

        _children.RemoveAt(index);
        child.ParentVisual = null;
        InvalidateEmptyPrecompute();
        child._parentChangeVersion = unchecked(child._parentChangeVersion + 1);
        NotifyChildChange(child, null, child._parentChangeVersion);
    }

    /// <summary>Invalidates layout after children are attached or detached.</summary>
    protected virtual void OnVisualChildrenChanged()
    {
        if (ParentVisual is not null)
        {
            Invalidated?.Invoke(this, EventArgs.Empty);
            ParentVisual.OnVisualChildrenChanged();
        }
        else
        {
            InvalidateVisual();
        }
    }

    /// <summary>Performs the on visual parent changed operation.</summary>
    protected virtual void OnVisualParentChanged()
    {
    }

    /// <summary>Compares layout coordinates using WPF's relative tolerance.</summary>
    /// <param name="previous">The previously accepted coordinate.</param>
    /// <param name="current">The coordinate from the current arrange pass.</param>
    /// <returns>Whether the coordinates are equal or within the layout tolerance.</returns>
    private protected static bool AreLayoutCoordinatesClose(double previous, double current)
    {
        if (double.IsNaN(previous) || double.IsNaN(current))
        {
            return false;
        }

        if (!(previous < current) && !(previous > current))
        {
            return true;
        }

        const double MachineEpsilon = 2.2204460492503131e-16;
        const double ToleranceOffset = 10;
        var tolerance = (Math.Abs(previous) + Math.Abs(current) + ToleranceOffset) * MachineEpsilon;
        var difference = previous - current;
        return -tolerance < difference && difference < tolerance;
    }

    /// <summary>Retains the resolved arrangement separately from the bounds used during layout.</summary>
    private protected void PublishLayoutVisualOffset()
    {
        var bounds = Bounds;
        if (AreLayoutCoordinatesClose(_visualOffset.X, bounds.X) && AreLayoutCoordinatesClose(_visualOffset.Y, bounds.Y))
        {
            return;
        }

        _visualOffset = new(bounds.X, bounds.Y);
    }

    /// <summary>Requests presentation when the retained affine transform changes.</summary>
    /// <param name="weak">The weak visual owner.</param>
    private static void OnLocalTransformChanged(WeakReference<Visual> weak)
    {
        if (!weak.TryGetTarget(out var owner))
        {
            return;
        }

        owner.InvalidateVisualBoundsResource();
    }

    /// <summary>Replaces a shared rendering resource and its weak invalidation subscription.</summary>
    /// <typeparam name="T">The retained resource type.</typeparam>
    /// <param name="resource">The current resource.</param>
    /// <param name="value">The replacement resource.</param>
    /// <param name="subscription">The current weak subscription.</param>
    private void SetVisualResource<T>(ref T? resource, T? value, ref Media3D.WeakSceneSubscription? subscription)
        where T : Freezable
    {
        VerifyVisualWriteAccess();
        if (value?.CheckAccess() == false)
        {
            throw new ArgumentException("This API was accessed with arguments from the wrong context.");
        }

        if (ReferenceEquals(resource, value))
        {
            return;
        }

        var replacement = Media3D.WeakSceneSubscription.Create(value, this, static visual => visual.InvalidateVisualBoundsResource());
        try
        {
            subscription?.Dispose();
        }
        catch (InvalidOperationException)
        {
            // An active Freezable operation can prevent detaching the previous resource.
            replacement?.Dispose();
            throw;
        }

        subscription = replacement;
        resource = value;
        InvalidateVisualBoundsResource();
    }

    /// <summary>Propagates presentation invalidation without rebuilding ancestor drawings.</summary>
    private void NotifyVisualInvalidated()
    {
        Invalidated?.Invoke(this, EventArgs.Empty);
        ParentVisual?.NotifyVisualInvalidated();
    }
}
