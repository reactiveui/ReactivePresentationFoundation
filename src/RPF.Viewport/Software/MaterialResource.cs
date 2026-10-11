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
    private const ulong LayerBytes = 80;

    /// <summary>The budget charge for the material.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>Initializes a new instance of the <see cref="MaterialResource"/> class.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="values">The shading inputs.</param>
    /// <param name="charge">The budget charge.</param>
    internal MaterialResource(ulong revision, MaterialValues[] values, BudgetCharge charge)
    {
        Revision = revision;
        Values = values;
        _charge = charge;
    }

    /// <summary>Gets the revision of the upload.</summary>
    internal ulong Revision { get; }

    /// <summary>Gets the shading inputs.</summary>
    internal MaterialValues[] Values { get; }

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
        var charge = budget.Reserve(BaseBytes + ((ulong)layers.Length * LayerBytes));
        try
        {
            var values = new MaterialValues[layers.Length];
            for (var index = 0; index < layers.Length; index++)
            {
                var layer = new NativeMaterialLayerExtended(layers[index], new() { Red = 1, Green = 1, Blue = 1, Alpha = 1 });
                values[index] = MaterialValues.From(layer);
            }

            return new(revision, values, charge);
        }
        catch
        {
            charge.Dispose();
            throw;
        }
    }

    /// <summary>Validates layers with independent brush colors and creates the material.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="layers">The extended layers.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The material.</returns>
    internal static MaterialResource Create(ulong revision, ReadOnlySpan<NativeMaterialLayerExtended> layers, ViewportBudget budget)
    {
        var charge = budget.Reserve(BaseBytes + ((ulong)layers.Length * LayerBytes));
        try
        {
            var values = new MaterialValues[layers.Length];
            for (var index = 0; index < layers.Length; index++)
            {
                values[index] = MaterialValues.From(layers[index]);
            }

            return new(revision, values, charge);
        }
        catch
        {
            charge.Dispose();
            throw;
        }
    }

    /// <summary>Validates managed layers, some of which sample an image, and creates the material.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="layers">The managed layers.</param>
    /// <param name="limit">The largest permitted texture side.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The material.</returns>
    /// <exception cref="ViewportStatusException">A layer is invalid or its image does not fit the limits.</exception>
    internal static MaterialResource CreateManaged(ulong revision, ReadOnlySpan<ViewportMaterialLayer> layers, uint limit, ViewportBudget budget)
    {
        var values = new MaterialValues[layers.Length];
        var bytes = BaseBytes + ((ulong)layers.Length * LayerBytes);
        for (var index = 0; index < layers.Length; index++)
        {
            var image = layers[index].Texture is { } texture ? TextureImage.Create(texture, limit) : null;
            values[index] = MaterialValues.FromManaged(in layers[index], image);
            bytes += image?.ByteLength ?? 0;
        }

        return new(revision, values, budget.Reserve(bytes));
    }
}
