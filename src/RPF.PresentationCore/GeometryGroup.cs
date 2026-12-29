// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Combines multiple geometries into one geometry.</summary>
[System.Windows.Markup.ContentProperty(nameof(Children))]
public sealed class GeometryGroup : Geometry
{
    /// <summary>Identifies the FillRule dependency property.</summary>
    public static readonly DependencyProperty FillRuleProperty = DependencyProperty.Register(
        nameof(FillRule),
        typeof(FillRule),
        typeof(GeometryGroup),
        new(FillRule.EvenOdd),
        static value => value is FillRule.EvenOdd or FillRule.Nonzero);

    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(GeometryCollection),
        typeof(GeometryGroup),
        PropertyMetadata.CreateFreezableDefault(CreateDefaultChildren()));

    /// <summary>Gets or sets the fill rule used to combine child figures.</summary>
    public FillRule FillRule
    {
        get => (FillRule)GetValue(FillRuleProperty)!;
        set => SetValue(FillRuleProperty, value);
    }

    /// <summary>Gets or sets the geometries in this group.</summary>
    public GeometryCollection Children
    {
        get => (GeometryCollection)GetValue(ChildrenProperty)!;
        set => SetValue(ChildrenProperty, value);
    }

    /// <inheritdoc/>
    public override bool IsEmpty()
    {
        ReadPreamble();
        var children = Children;
        if (children is null)
        {
            return true;
        }

        for (var index = 0; index < children.Count; index++)
        {
            if (!children[index].IsEmpty())
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public override bool MayHaveCurves()
    {
        ReadPreamble();
        if (Children is null)
        {
            return false;
        }

        foreach (var child in Children)
        {
            if (child.MayHaveCurves())
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryGroup Clone() => (GeometryGroup)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new GeometryGroup CloneCurrentValue() => (GeometryGroup)base.CloneCurrentValue();

    /// <summary>Measures path children without losing curve extrema to the absolute flattening tolerance.</summary>
    /// <returns>The union of the transformed paths or the general bounds for a mixed group.</returns>
    internal override Rect CalculateBounds()
    {
        var bounds = Rect.Empty;
        return TryIncludePaths(Matrix.Identity, ref bounds) ? bounds : base.CalculateBounds();
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeometryGroup();

    /// <summary>Creates the frozen prototype used for per-group default children.</summary>
    /// <returns>The immutable empty geometry collection.</returns>
    private static GeometryCollection CreateDefaultChildren()
    {
        var children = new GeometryCollection();
        children.Freeze();
        return children;
    }

    /// <summary>Accumulates nested glyph paths in the coordinate system of the outer group.</summary>
    /// <param name="parent">The accumulated ancestor transforms.</param>
    /// <param name="bounds">The bounds of all paths so far.</param>
    /// <returns>Whether every descendant was a path or a group of paths.</returns>
    private bool TryIncludePaths(Matrix parent, ref Rect bounds)
    {
        var children = Children;
        if (children is null)
        {
            return true;
        }

        var matrix = (Transform?.Value ?? Matrix.Identity) * parent;
        for (var i = 0; i < children.Count; i++)
        {
            var child = children[i];
            if (child is PathGeometry path)
            {
                bounds.Union(PathGeometryBounds.Calculate(path.Figures, (path.Transform?.Value ?? Matrix.Identity) * matrix));
            }
            else if (child is not GeometryGroup group || !group.TryIncludePaths(matrix, ref bounds))
            {
                return false;
            }
        }

        return true;
    }
}
