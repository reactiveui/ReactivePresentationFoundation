// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Composes child transforms in collection order.</summary>
[ContentProperty("Children")]
public sealed class Transform3DGroup : Transform3D
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(Transform3DCollection),
        typeof(Transform3DGroup),
        new(CreateEmptyChildren()));

    /// <summary>Tracks recursive transform evaluation on the current thread.</summary>
    [ThreadStatic]
    private static HashSet<Transform3DGroup>? _evaluationPath;

    /// <summary>Retains the weak default-collection promotion subscription.</summary>
    private EventHandler? _defaultChildrenChanged;

    /// <summary>Retains the per-owner mutable default collection until promotion.</summary>
    private Transform3DCollection? _defaultChildren;

    /// <summary>Initializes a new instance of the <see cref="Transform3DGroup"/> class.</summary>
    public Transform3DGroup() => _ = Children;

    /// <inheritdoc/>
    public override bool IsAffine => Value.IsAffine;

    /// <inheritdoc/>
    public override Matrix3D Value
    {
        get
        {
            ReadPreamble();
            var matrix = Matrix3D.Identity;
            AppendChildren(ref matrix, false);
            return matrix;
        }
    }

    /// <summary>Gets or sets the Children value.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Design",
        "SST2305",
        Justification = "The public WPF contract exposes a replaceable collection dependency property.")]
    public Transform3DCollection Children
    {
        get => (Transform3DCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Transform3DGroup Clone() => (Transform3DGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Transform3DGroup CloneCurrentValue() => (Transform3DGroup)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override void AppendForProjection(ref Matrix3D matrix)
    {
        ReadPreamble();
        AppendChildren(ref matrix, true);
    }

    /// <inheritdoc/>
    protected override object? ResolveFallbackValue(DependencyProperty dependencyProperty)
    {
        if (!ReferenceEquals(dependencyProperty, ChildrenProperty))
        {
            return base.ResolveFallbackValue(dependencyProperty);
        }

        if (_defaultChildren is null)
        {
            _defaultChildren = new();
            OnFreezablePropertyChanged(null, _defaultChildren);
            _defaultChildrenChanged = DefaultCollectionPromotion.Listen(
                this,
                _defaultChildren,
                static (owner, child) => ((Transform3DGroup)owner).PromoteChildren(child));
        }

        return _defaultChildren;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (!ReferenceEquals(e.Property, ChildrenProperty) || _defaultChildren is null || ReferenceEquals(e.NewValue, _defaultChildren))
        {
            return;
        }

        DefaultCollectionPromotion.Remove(_defaultChildren, _defaultChildrenChanged);
        _defaultChildrenChanged = null;
        OnFreezablePropertyChanged(_defaultChildren, null);
        _defaultChildren = null;
    }

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        var source = (Transform3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren(originalChildren.Clone());
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        var source = (Transform3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren(originalChildren.CloneCurrentValue());
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        var source = (Transform3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren((Transform3DCollection)originalChildren.GetAsFrozen());
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        var source = (Transform3DGroup)sourceFreezable;
        if (HasLocalValue(ChildrenProperty) || source._defaultChildren is not { } originalChildren)
        {
            return;
        }

        ReplaceDefaultChildren((Transform3DCollection)originalChildren.GetCurrentValueAsFrozen());
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new Transform3DGroup();

    /// <summary>Creates the shared frozen empty metadata collection.</summary>
    /// <returns>The computed value.</returns>
    private static Transform3DCollection CreateEmptyChildren()
    {
        var value = new Transform3DCollection();
        value.Freeze();
        return value;
    }

    /// <summary>Promotes the edited owner-specific default collection to a local value.</summary>
    /// <param name="child">The edited default collection.</param>
    private void PromoteChildren(Freezable child)
    {
        if (!ReferenceEquals(_defaultChildren, child))
        {
            return;
        }

        SetValue(ChildrenProperty, child);
        DefaultCollectionPromotion.Remove(child, _defaultChildrenChanged);
        _defaultChildrenChanged = null;
        OnFreezablePropertyChanged(_defaultChildren, null);
        _defaultChildren = null;
    }

    /// <summary>Replaces the tracked default graph edge and its weak promotion subscription.</summary>
    /// <param name="copy">The copy value.</param>
    private void ReplaceDefaultChildren(Transform3DCollection copy)
    {
        DefaultCollectionPromotion.Remove(_defaultChildren, _defaultChildrenChanged);
        OnFreezablePropertyChanged(_defaultChildren, copy);
        _defaultChildren = copy;
        _defaultChildrenChanged = DefaultCollectionPromotion.Listen(
            this,
            copy,
            static (owner, child) => ((Transform3DGroup)owner).PromoteChildren(child));
        _ = GetValue(ChildrenProperty);
    }

    /// <summary>Appends the current children while rejecting cyclic evaluation.</summary>
    /// <param name="matrix">The accumulated transformation matrix.</param>
    /// <param name="appendNestedChildren">Whether to append nested children directly to the accumulator.</param>
    private void AppendChildren(ref Matrix3D matrix, bool appendNestedChildren)
    {
        var path = _evaluationPath ??= new HashSet<Transform3DGroup>(ReferenceEqualityComparer.Instance);
        if (!path.Add(this))
        {
            throw new InvalidOperationException("A cyclic transform group cannot be evaluated.");
        }

        try
        {
            if (Children is not { } children)
            {
                return;
            }

            foreach (var child in children)
            {
                if (appendNestedChildren)
                {
                    child.AppendForProjection(ref matrix);
                }
                else
                {
                    matrix.Append(child.Value);
                }
            }
        }
        finally
        {
            _ = path.Remove(this);
        }
    }
}
