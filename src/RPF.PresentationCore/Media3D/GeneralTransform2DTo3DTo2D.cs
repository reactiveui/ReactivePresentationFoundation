// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Maps points of a hosted visual to an ancestor of its surface, or back, through the projection of the surface.</summary>
internal sealed class GeneralTransform2DTo3DTo2D : GeneralTransform
{
    /// <summary>Stores the visual that the forward mapping starts from.</summary>
    private Visual? _from;

    /// <summary>Stores the visual that the forward mapping ends at.</summary>
    private Visual? _ancestor;

    /// <summary>Stores whether the mapping runs from the ancestor back to the visual.</summary>
    private bool _inverse;

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform2DTo3DTo2D"/> class.</summary>
    internal GeneralTransform2DTo3DTo2D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform2DTo3DTo2D"/> class.</summary>
    /// <param name="from">The visual that the forward mapping starts from.</param>
    /// <param name="ancestor">The ancestor that the forward mapping ends at.</param>
    /// <param name="inverse">Whether the mapping runs from the ancestor back to the visual.</param>
    internal GeneralTransform2DTo3DTo2D(Visual from, Visual ancestor, bool inverse = false)
    {
        _from = from;
        _ancestor = ancestor;
        _inverse = inverse;
    }

    /// <inheritdoc/>
    public override GeneralTransform? Inverse => _from is null || _ancestor is null ? null : new GeneralTransform2DTo3DTo2D(_from, _ancestor, !_inverse);

    /// <inheritdoc/>
    public override Rect TransformBounds(Rect rect)
    {
        if (rect.IsEmpty)
        {
            return Rect.Empty;
        }

        var bounds = Rect.Empty;
        foreach (var corner in new[] { rect.TopLeft, rect.TopRight, rect.BottomRight, rect.BottomLeft })
        {
            if (!TryTransform(corner, out var mapped))
            {
                return Rect.Empty;
            }

            bounds.Union(mapped);
        }

        return bounds;
    }

    /// <inheritdoc/>
    public override bool TryTransform(Point inPoint, out Point result)
    {
        result = default;
        if (_from is null || _ancestor is null)
        {
            return false;
        }

        return _inverse
            ? HostedPointMapper.TryFromAncestor(_from, _ancestor, inPoint, out result)
            : HostedPointMapper.TryToAncestor(_from, _ancestor, inPoint, out result);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransform2DTo3DTo2D();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3DTo2D)sourceFreezable);
    }

    /// <summary>Copies the endpoints of a mapping.</summary>
    /// <param name="source">The mapping to copy.</param>
    private void CopyState(GeneralTransform2DTo3DTo2D source)
    {
        _from = source._from;
        _ancestor = source._ancestor;
        _inverse = source._inverse;
    }
}
