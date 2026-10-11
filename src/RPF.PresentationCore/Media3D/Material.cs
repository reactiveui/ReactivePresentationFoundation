// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Animation;

namespace System.Windows.Media.Media3D;

/// <summary>Defines a shareable surface appearance.</summary>
public abstract class Material : Animatable, IFormattable
{
    /// <summary>Initializes a new instance of the <see cref="Material"/> class.</summary>
    internal Material()
    {
    }

    /// <summary>Gets the brush retained by this material, when present.</summary>
    internal virtual Brush? ResourceBrush => null;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Material Clone() => (Material)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Material CloneCurrentValue() => (Material)base.CloneCurrentValue();

    /// <inheritdoc/>
    public override string ToString() => ToString(System.Globalization.CultureInfo.CurrentCulture);

    /// <summary>Formats the material using the supplied culture.</summary>
    /// <param name="provider">The formatting provider.</param>
    /// <returns>The computed value.</returns>
    public string ToString(IFormatProvider? provider)
    {
        ReadPreamble();
        return GetType().FullName!;
    }

    /// <inheritdoc/>
    protected override bool FreezeCore(bool isChecking) => IsBrushFoundationAvailable() && base.FreezeCore(isChecking);

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        CheckBrushFoundation((Material)sourceFreezable);
        base.CloneCore(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        CheckBrushFoundation((Material)sourceFreezable);
        base.CloneCurrentValueCore(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        CheckBrushFoundation((Material)sourceFreezable);
        base.GetAsFrozenCore(sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        CheckBrushFoundation((Material)sourceFreezable);
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
    }

    /// <summary>Rejects paint that cannot participate in deep graph copying.</summary>
    /// <param name="source">The source resource.</param>
    private static void CheckBrushFoundation(Material source)
    {
        if (source.IsBrushFoundationAvailable())
        {
            return;
        }

        throw new InvalidOperationException("Material resources require a Freezable Brush foundation for deep copying.");
    }

    /// <summary>Checks that retained paint supports deep freezable ownership.</summary>
    /// <returns>Whether the requested condition holds.</returns>
    private bool IsBrushFoundationAvailable() => ResourceBrush is null || (object)ResourceBrush is Freezable;

    /// <inheritdoc/>
    string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => ToString(formatProvider);
}
