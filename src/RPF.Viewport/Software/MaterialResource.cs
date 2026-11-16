// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Software;

/// <summary>An uploaded material whose shading inputs the context owns.</summary>
internal sealed class MaterialResource : IDisposable
{
    /// <summary>The fixed bytes charged per material.</summary>
    private const ulong BaseBytes = 104;

    /// <summary>The bytes charged per layer.</summary>
    private const ulong LayerBytes = 64;

    /// <summary>The maximum number of layers kept on the stack.</summary>
    private const int MaximumStackLayers = 3;

    /// <summary>The budget charge for the material.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>Initializes a new instance of the <see cref="MaterialResource"/> class.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="values">The shading inputs.</param>
    /// <param name="charge">The budget charge.</param>
    internal MaterialResource(ulong revision, in MaterialValues values, BudgetCharge charge)
    {
        Revision = revision;
        Values = values;
        _charge = charge;
    }

    /// <summary>Gets the revision of the upload.</summary>
    internal ulong Revision { get; }

    /// <summary>Gets the shading inputs.</summary>
    internal MaterialValues Values { get; }

    /// <inheritdoc />
    public void Dispose() => _charge.Dispose();

    /// <summary>Validates layers and creates the material.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="layers">The layers.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The material.</returns>
    /// <exception cref="ViewportStatusException">The layers are invalid, unsupported or name a texture that does not exist.</exception>
    internal static MaterialResource Create(ulong revision, ReadOnlySpan<NativeMaterialLayer> layers, ViewportBudget budget)
    {
        Span<NativeMaterialLayerExtended> extended = layers.Length <= MaximumStackLayers
            ? stackalloc NativeMaterialLayerExtended[layers.Length]
            : new NativeMaterialLayerExtended[layers.Length];
        for (var index = 0; index < layers.Length; index++)
        {
            extended[index] = new() { Layer = layers[index], Brush = new() { Red = 1, Green = 1, Blue = 1, Alpha = 1 } };
        }

        return Create(revision, extended, budget);
    }

    /// <summary>Validates layers with independent brush colors and creates the material.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="layers">The extended layers.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The material.</returns>
    internal static MaterialResource Create(ulong revision, ReadOnlySpan<NativeMaterialLayerExtended> layers, ViewportBudget budget)
    {
        var values = MaterialValues.From(layers);
        ViewportStatusException.Require(layers[0].Layer.TextureHandle == 0, ViewportStatus.MissingResource);
        return new(revision, values, budget.Reserve(BaseBytes + ((ulong)layers.Length * LayerBytes)));
    }
}
