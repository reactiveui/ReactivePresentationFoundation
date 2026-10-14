// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Defines a shareable scene resource with transform and bounds.</summary>
public abstract class Model3D : Animatable, IFormattable
{
    /// <summary>Identifies the Transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(
        nameof(Transform),
        typeof(Transform3D),
        typeof(Model3D),
        new(Transform3D.Identity));

    /// <summary>Tracks recursive bounds evaluation on the current thread.</summary>
    [ThreadStatic]
    private static HashSet<Model3D>? _boundsPath;

    /// <summary>Caches the mutable model's transformed bounds.</summary>
    private Rect3D _bounds;

    /// <summary>Records whether the mutable bounds cache is current.</summary>
    private bool _boundsValid;

    /// <summary>Initializes a new instance of the <see cref="Model3D"/> class.</summary>
    internal Model3D()
    {
    }

    /// <summary>Gets or sets the Transform value.</summary>
    public Transform3D Transform
    {
        get => (Transform3D)GetValue(TransformProperty)!;
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Gets the transformed axis-aligned model bounds.</summary>
    public Rect3D Bounds
    {
        get
        {
            ReadPreamble();
            return _boundsValid ? _bounds : ComputeBounds();
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Model3D Clone() => (Model3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Model3D CloneCurrentValue() => (Model3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the model using the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    public string ToString(IFormatProvider? provider)
    {
        ReadPreamble();
        return GetType().FullName!;
    }

    /// <summary>Computes local bounds before applying the model transform.</summary>
    /// <returns>The computed value.</returns>
    internal abstract Rect3D GetBoundsCore();

    /// <inheritdoc/>
    protected override void OnChanged()
    {
        _boundsValid = false;
        base.OnChanged();
    }

    /// <summary>Evaluates local bounds with cycle detection and caches only mutable-owner results.</summary>
    /// <returns>The transformed model bounds.</returns>
    private Rect3D ComputeBounds()
    {
        var path = _boundsPath ??= new HashSet<Model3D>(ReferenceEqualityComparer.Instance);
        if (!path.Add(this))
        {
            throw new InvalidOperationException("A cyclic model graph has no finite recursively evaluated bounds.");
        }

        try
        {
            var bounds = GetBoundsCore();
            if (Transform is { } transform)
            {
                bounds = transform.TransformBounds(bounds);
            }

            if (!IsFrozen)
            {
                _bounds = bounds;
                _boundsValid = true;
            }

            return bounds;
        }
        finally
        {
            _ = path.Remove(this);
        }
    }

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider);
}
