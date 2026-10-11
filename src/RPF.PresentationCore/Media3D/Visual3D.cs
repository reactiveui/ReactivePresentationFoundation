// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Media3D;

/// <summary>Defines a thread-affine node in a single-parent three-dimensional visual tree.</summary>
[SuppressMessage(
    "StyleSharp",
    "SST1496",
    Justification = "Verified WPF reference metadata declares Visual3D abstract with virtual child hooks and no abstract members.")]
public abstract partial class Visual3D : DependencyObject
{
/// <summary>Identifies the transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform3D),
        typeof(Visual3D),
        new(Transform3D.Identity));

/// <summary>Stores the modelSubscription value.</summary>
    private WeakSceneSubscription? _modelSubscription;

/// <summary>Stores the transformSubscription value.</summary>
    private WeakSceneSubscription? _transformSubscription;

/// <summary>Stores the revision value.</summary>
    private ulong _revision = 1;

/// <summary>Initializes a new instance of the <see cref="Visual3D"/> class.</summary>
    internal Visual3D()
    {
    }

/// <summary>Gets or sets the local transform of the visual.</summary>
    public Transform3D Transform
    {
        get => (Transform3D)GetValue(TransformProperty)!;
        set => SetValue(TransformProperty, value);
    }

/// <summary>Gets the actual three-dimensional visual parent.</summary>
    internal DependencyObject? Parent3D
    {
        get;
        private set;
    }

/// <summary>Gets the current scene revision.</summary>
    internal ulong SceneRevision
    {
        get
        {
            VerifyAccess();
            return _revision;
        }
    }

/// <summary>Gets the retained model content.</summary>
    internal Model3D? Model => Visual3DModel;

/// <summary>Gets the declared three-dimensional child count.</summary>
    internal int ChildCount
    {
        get
        {
            VerifyAccess();
            return Visual3DChildrenCount;
        }
    }

/// <summary>Gets the number of child visuals.</summary>
    protected virtual int Visual3DChildrenCount => 0;

/// <summary>Gets or sets the shareable model associated with this visual.</summary>
    protected Model3D? Visual3DModel
    {
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyAccess();
            value?.VerifyAccess();
            if (ReferenceEquals(field, value))
            {
                return;
            }

            SceneTree.Viewport(this)?.SceneSource.ForgetVisual(this, false);
            field = value;
            UpdateModelSubscription(value);
        }
    }

/// <summary>Finds the first visual ancestor shared with another node.</summary>
    /// <param name="otherVisual">The other visual value.</param>
    /// <returns>The computed value.</returns>
    public DependencyObject? FindCommonVisualAncestor(DependencyObject otherVisual)
    {
        ArgumentNullException.ThrowIfNull(otherVisual);
        VerifyAccess();
        otherVisual.VerifyAccess();
        var ancestors = new HashSet<DependencyObject>(ReferenceEqualityComparer.Instance);
        for (DependencyObject? node = this; node is not null; node = SceneTree.Parent(node))
        {
            _ = ancestors.Add(node);
        }

        for (DependencyObject? node = otherVisual; node is not null; node = SceneTree.Parent(node))
        {
            if (ancestors.Contains(node))
            {
                return node;
            }
        }

        return null;
    }

    /// <summary>Determines whether this visual is an ancestor of the supplied visual, including itself.</summary>
    /// <param name="descendant">The two-dimensional or three-dimensional visual to inspect.</param>
    /// <returns>Whether the supplied visual's ancestry contains this visual.</returns>
#nullable disable annotations
    public bool IsAncestorOf(DependencyObject descendant)
#nullable restore annotations
    {
        // WPF reports the argument name of its visual conversion helper.
        ArgumentNullException.ThrowIfNull(descendant, "element");
        if (descendant is not (Visual or Visual3D))
        {
            throw new InvalidOperationException($"'{descendant.GetType()}' is not a Visual or Visual3D.");
        }

        descendant.VerifyAccess();
        VerifyAccess();
        return HasVisualAncestor(descendant, this);
    }

    /// <summary>Determines whether this visual descends from the supplied visual, including itself.</summary>
    /// <param name="ancestor">The two-dimensional or three-dimensional visual to inspect.</param>
    /// <returns>Whether this visual's ancestry contains the supplied visual.</returns>
#nullable disable annotations
    public bool IsDescendantOf(DependencyObject ancestor)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        if (ancestor is not (Visual or Visual3D))
        {
            // WPF passes the visual type resource without formatting it for this method.
            throw new ArgumentException("'{0}' is not a Visual or Visual3D.");
        }

        ancestor.VerifyAccess();
        return HasVisualAncestor(this, ancestor);
    }

/// <summary>Creates a frozen transform from this node into an ancestor's coordinates.</summary>
    /// <param name="ancestor">The ancestor value.</param>
    /// <returns>The computed value.</returns>
    public GeneralTransform3D TransformToAncestor(Visual3D ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        VerifyAccess();
        ancestor.VerifyAccess();
        var matrix = Matrix3D.Identity;
        for (Visual3D? node = this; node is not null; node = node.Parent3D as Visual3D)
        {
            if (ReferenceEquals(node, ancestor))
            {
                var result = new MatrixTransform3D(matrix);
                result.Freeze();
                return result;
            }

            if (node.Transform is { } transform)
            {
                matrix.Append(transform.Value);
            }
        }

        throw new InvalidOperationException("The supplied visual is not an ancestor.");
    }

    /// <summary>Creates a frozen transform from this node into a two-dimensional ancestor's coordinates.</summary>
    /// <param name="ancestor">The destination visual.</param>
    /// <returns>The projection transform, or null when the node has no containing viewport.</returns>
    public GeneralTransform3DTo2D? TransformToAncestor(Visual ancestor)
    {
        ArgumentNullException.ThrowIfNull(ancestor);
        VerifyAccess();
        ancestor.VerifyAccess();

        var world = Matrix3D.Identity;
        DependencyObject? current = this;
        while (current is Visual3D node)
        {
            node.Transform?.AppendForProjection(ref world);
            current = node.Parent3D;
        }

        if (current is not Viewport3DVisual viewport)
        {
            return null;
        }

        var rectangle = viewport.Viewport;
        var camera = viewport.Camera!;
        var aspect = rectangle.Width / rectangle.Height;
        camera.GetCoordinateMatrices(aspect, out var view, out var projection);

        var localToViewport = world * (view * projection * CreateViewportMapping(rectangle));

        var viewportToAncestor = Matrix.Identity;
        for (Visual? visual = viewport; !ReferenceEquals(visual, ancestor); visual = visual.ParentVisual)
        {
            if (visual is null)
            {
                throw new InvalidOperationException("The supplied visual is not an ancestor.");
            }

            if (visual.LocalTransform is { } transform)
            {
                viewportToAncestor.Append(transform.Value);
            }

            viewportToAncestor.Translate(visual.Bounds.X, visual.Bounds.Y);
        }

        var result = new GeneralTransform3DTo2D(localToViewport, viewportToAncestor);
        result.Freeze();
        return result;
    }

/// <summary>Creates a frozen inverse transform into a descendant's coordinates.</summary>
    /// <param name="descendant">The descendant value.</param>
    /// <returns>The computed value.</returns>
    public GeneralTransform3D? TransformToDescendant(Visual3D descendant)
    {
        ArgumentNullException.ThrowIfNull(descendant);
        VerifyAccess();
        descendant.VerifyAccess();
        var result = descendant.TransformToAncestor(this).Inverse;
        result?.Freeze();
        return result;
    }

    /// <summary>Maps homogeneous clip coordinates into the viewport rectangle.</summary>
    /// <param name="rectangle">The viewport rectangle.</param>
    /// <returns>The mapping from clip space into the viewport.</returns>
    internal static Matrix3D CreateViewportMapping(Rect rectangle)
    {
        const double half = 0.5;
        var halfWidth = rectangle.Width * half;
        var halfHeight = rectangle.Height * half;
        return new(
            halfWidth,
            0,
            0,
            0,
            0,
            -halfHeight,
            0,
            0,
            0,
            0,
            1,
            0,
            rectangle.X + halfWidth,
            rectangle.Y + halfHeight,
            0,
            1);
    }

/// <summary>Stores the ValidateChild value.</summary>
    /// <param name="owner">The owner value.</param>
    /// <param name="child">The edited default collection.</param>
    internal static void ValidateChild(DependencyObject owner, Visual3D child)
    {
        ArgumentNullException.ThrowIfNull(child);
        owner.VerifyAccess();
        child.VerifyAccess();
        if (child.Parent3D is not null)
        {
            throw new InvalidOperationException("A Visual3D already has a parent.");
        }

        for (DependencyObject? node = owner; node is not null; node = SceneTree.Parent(node))
        {
            if (ReferenceEquals(node, child))
            {
                throw new InvalidOperationException("A visual cannot contain itself or its ancestor.");
            }
        }
    }

/// <summary>Stores the ChildAt value.</summary>
    /// <param name="index">The index value.</param>
    /// <returns>The computed value.</returns>
    internal Visual3D ChildAt(int index)
    {
        VerifyAccess();
        return GetVisual3DChild(index);
    }

/// <summary>Stores the CommitParent value.</summary>
    /// <param name="parent">The parent value.</param>
    /// <returns>The computed value.</returns>
    internal DependencyObject? CommitParent(DependencyObject? parent)
    {
        var previous = Parent3D;
        Parent3D = parent;
        GetContextProvider(previous)?.RemoveSelfAsInheritanceContext(this, null);
        GetContextProvider(parent)?.ProvideSelfAsInheritanceContext(this, null);
        return previous;
    }

/// <summary>Stores the InvalidateScene value.</summary>
    internal void InvalidateScene()
    {
        VerifyAccess();
        _revision = checked(_revision + 1);
        if (Parent3D is Visual3D parent)
        {
            parent.InvalidateScene();
        }
        else if (Parent3D is Viewport3DVisual viewport)
        {
            viewport.InvalidateScene();
        }
    }

/// <summary>Stores the NotifyParentChanged value.</summary>
    /// <param name="previous">The previous value.</param>
    internal void NotifyParentChanged(DependencyObject? previous)
    {
        OnVisualParentChanged(previous);
        NotifyDescendantsAncestorChanged();
    }

    /// <summary>Notifies derived classes that an ancestor changed.</summary>
    internal virtual void OnAncestorChanged()
    {
    }

/// <summary>Notifies derived classes when child ownership changes.</summary>
    /// <param name="visualAdded">The visual added value.</param>
    /// <param name="visualRemoved">The visual removed value.</param>
    protected internal virtual void OnVisualChildrenChanged(DependencyObject? visualAdded, DependencyObject? visualRemoved)
    {
    }

/// <summary>Notifies derived classes when this node is reparented.</summary>
    /// <param name="oldParent">The old parent value.</param>
    protected internal virtual void OnVisualParentChanged(DependencyObject? oldParent)
    {
    }

/// <summary>Associates a child with this visual.</summary>
    /// <param name="child">The edited default collection.</param>
    protected void AddVisual3DChild(Visual3D child)
    {
        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        ValidateChild(this, child);
        var previous = child.CommitParent(this);
        System.Windows.Diagnostics.VisualDiagnostics.OnVisualChildChanged(this, child, true);
        SceneCallbacks.Run(() => child.NotifyParentChanged(previous), () => OnVisualChildrenChanged(child, null), InvalidateScene);
    }

/// <summary>Returns the child at the supplied index.</summary>
    /// <param name="index">The index value.</param>
    /// <returns>The computed value.</returns>
    protected virtual Visual3D GetVisual3DChild(int index) => throw new ArgumentOutOfRangeException(nameof(index));

/// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, TransformProperty))
        {
            return;
        }

        _transformSubscription?.Dispose();
        _transformSubscription = WeakSceneSubscription.Create(e.NewValue as Transform3D, this, static visual => visual.InvalidateScene());
        InvalidateScene();
    }

/// <summary>Disassociates a child from this visual.</summary>
    /// <param name="child">The edited default collection.</param>
    protected void RemoveVisual3DChild(Visual3D child)
    {
        ArgumentNullException.ThrowIfNull(child);
        VerifyAccess();
        child.VerifyAccess();
        if (!ReferenceEquals(child.Parent3D, this))
        {
            throw new InvalidOperationException("The visual is not owned by this parent.");
        }

        System.Windows.Diagnostics.VisualDiagnostics.VerifyVisualTreeChange();
        var previous = child.CommitParent(null);
        System.Windows.Diagnostics.VisualDiagnostics.OnVisualChildChanged(this, child, false);
        SceneCallbacks.Run(() => child.NotifyParentChanged(previous), () => OnVisualChildrenChanged(null, child), InvalidateScene);
    }

    /// <summary>Tests whether the physical parent chain includes the supplied visual.</summary>
    /// <param name="descendant">The visual where the walk starts.</param>
    /// <param name="ancestor">The visual to find.</param>
    /// <returns>Whether the ancestor is found.</returns>
    private static bool HasVisualAncestor(DependencyObject descendant, DependencyObject ancestor)
    {
        for (DependencyObject? node = descendant; node is not null; node = SceneTree.Parent(node))
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }
        }

        return false;
    }

/// <summary>Stores the OnModelChanged value.</summary>
    private void OnModelChanged()
    {
        SceneTree.Viewport(this)?.SceneSource.PruneVisualModels(this);
        InvalidateScene();
    }

/// <summary>Replaces the observed model resource after its ownership changes.</summary>
    /// <param name="model">The newly retained model resource.</param>
    private void UpdateModelSubscription(Model3D? model)
    {
        _modelSubscription?.Dispose();
        _modelSubscription = WeakSceneSubscription.Create(model, this, static visual => visual.OnModelChanged());
        InvalidateScene();
    }

    /// <summary>Notifies every descendant that its ancestry changed.</summary>
    private void NotifyDescendantsAncestorChanged()
    {
        for (var i = 0; i < ChildCount; i++)
        {
            var child = ChildAt(i);
            child.OnAncestorChanged();
            child.NotifyDescendantsAncestorChanged();
        }
    }
}
