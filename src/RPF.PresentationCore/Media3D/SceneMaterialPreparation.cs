// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;
#if NET9_0_OR_GREATER
using ThreadLock = System.Threading.Lock;
#endif

namespace System.Windows.Media.Media3D;

/// <summary>Preserves ordered WPF responses within the native opaque material capability.</summary>
internal sealed class SceneMaterialPreparation
{
    /// <summary>Defines the maximum encoded color channel.</summary>
    private const float ChannelMaximum = 255F;

    /// <summary>Defines the fully opaque alpha channel.</summary>
    private const byte OpaqueAlpha = 255;

    /// <summary>Defines the sRGB linear branch threshold.</summary>
    private const float LinearThreshold = 0.04045F;

    /// <summary>Defines the sRGB linear branch divisor.</summary>
    private const float LinearSlope = 12.92F;

    /// <summary>Defines the sRGB power branch offset.</summary>
    private const float GammaOffset = 0.055F;

    /// <summary>Defines the sRGB power branch divisor.</summary>
    private const float GammaScale = 1.055F;

    /// <summary>Defines the sRGB power branch exponent.</summary>
    private const double GammaExponent = 2.4;

    /// <summary>Defines the native emissive response kind.</summary>
    private const uint EmissiveKind = 2;

    /// <summary>Stores the Caches value.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<Material, SceneMaterialPreparation> Caches = new();

    /// <summary>Stores the id value.</summary>
    private readonly ulong _id;

#if NET9_0_OR_GREATER
    /// <summary>Stores the gate value.</summary>
    private readonly ThreadLock _gate = new();
#else
    /// <summary>Stores the gate value.</summary>
    private readonly object _gate = new();
#endif

    /// <summary>Stores the revision value.</summary>
    private ulong _revision = 1;

    /// <summary>Stores the snapshot value.</summary>
    private ViewportMaterialResource? _snapshot;

    /// <summary>Stores the combined image version of the prepared snapshot.</summary>
    private ulong _textureVersion;

    /// <summary>Retains the weak subscription handle for the cache lifetime.</summary>
    private WeakSceneSubscription? _subscription;

    /// <summary>Initializes a new instance of the <see cref="SceneMaterialPreparation"/> class.</summary>
    /// <param name="material">The shared front-face material.</param>
    private SceneMaterialPreparation(Material material)
    {
        _id = SceneResourceIdentity.Get(material);
    }

    /// <summary>Stores the Get value.</summary>
    /// <param name="material">The shared front-face material.</param>
    /// <returns>The computed value.</returns>
    internal static ViewportMaterialResource Get(Material material)
    {
        var cache = Caches.GetValue(material, static source => new(source));
        var snapshot = cache.Prepare(material);
        GC.KeepAlive(cache._subscription);
        return snapshot;
    }

    /// <summary>Stores the Linear value.</summary>
    /// <param name="color">The light or material color.</param>
    /// <returns>The computed value.</returns>
    internal static ViewportColor Linear(Color color) => new(ToLinear(color.R), ToLinear(color.G), ToLinear(color.B), color.A / ChannelMaximum);

    /// <summary>Stores the AddLayers value.</summary>
    /// <param name="material">The shared front-face material.</param>
    /// <param name="layers">The layers value.</param>
    /// <param name="path">The path value.</param>
    private static void AddLayers(Material material, List<ViewportMaterialLayer> layers, HashSet<Material> path)
    {
        if (!path.Add(material))
        {
            throw new InvalidOperationException("A cyclic material group cannot be prepared.");
        }

        try
        {
            if (material is MaterialGroup { Children: { } children })
            {
                foreach (var child in children)
                {
                    AddLayers(child, layers, path);
                }

                return;
            }

            if (VisualTextureSource.Find(material) is { } source)
            {
                AddTexturedLayer(material, source, layers);
                return;
            }

            var brush = material switch
            {
                DiffuseMaterial diffuse => diffuse.Brush,
                SpecularMaterial specular => specular.Brush,
                EmissiveMaterial emissive => emissive.Brush,
                _ => throw new NotSupportedException("The material type is unsupported."),
            };
            if (brush is null)
            {
                return;
            }

            if (brush is not SolidColorBrush solid)
            {
                throw new NotSupportedException("Only opaque solid-color brushes are currently prepared; texture brushes require their own resource snapshot integration.");
            }

            AddSolidLayer(material, solid, layers);
        }
        finally
        {
            _ = path.Remove(material);
        }
    }

    /// <summary>Adds the response layer of a material whose brush is the rendered hosted visual.</summary>
    /// <param name="material">The host material.</param>
    /// <param name="source">The source that renders the hosted visual.</param>
    /// <param name="layers">The layers value.</param>
    private static void AddTexturedLayer(Material material, VisualTextureSource source, List<ViewportMaterialLayer> layers)
    {
        var texture = source.GetTexture();
        if (texture is null)
        {
            return;
        }

        var filter = material switch
        {
            DiffuseMaterial diffuseFilter => diffuseFilter.Color,
            SpecularMaterial specularFilter => specularFilter.Color,
            EmissiveMaterial emissiveFilter => emissiveFilter.Color,
            _ => default,
        };
        if (filter.A != OpaqueAlpha)
        {
            throw new NotSupportedException("The native v1 renderer does not support transparent material layers.");
        }

        var white = Linear(Colors.White);
        var color = Multiply(Colors.White, filter);
        if (material is DiffuseMaterial diffuse)
        {
            layers.Add(new(0, texture.Id, color, Multiply(Colors.White, diffuse.AmbientColor), 0) { Brush = white, Texture = texture });
        }
        else if (material is SpecularMaterial specular)
        {
            layers.Add(new(1, texture.Id, color, new(0, 0, 0, 1), SceneMeshPreparation.ToFloat(specular.SpecularPower)) { Brush = white, Texture = texture });
        }
        else
        {
            layers.Add(new(EmissiveKind, texture.Id, color, new(0, 0, 0, 1), 0) { Brush = white, Texture = texture });
        }
    }

    /// <summary>Reads the combined version of the images a material paints with.</summary>
    /// <param name="material">The material or material group.</param>
    /// <returns>The sum of the versions, or zero when no image is involved.</returns>
    private static ulong ReadTextureVersion(Material material)
    {
        if (VisualTextureSource.Find(material) is { } source)
        {
            return source.Version;
        }

        var version = 0UL;
        if (material is MaterialGroup { Children: { } children })
        {
            foreach (var child in children)
            {
                version = unchecked(version + ReadTextureVersion(child));
            }
        }

        return version;
    }

    /// <summary>Stores the AddSolidLayer value.</summary>
    /// <param name="material">The shared front-face material.</param>
    /// <param name="brush">The shared paint resource.</param>
    /// <param name="layers">The layers value.</param>
    private static void AddSolidLayer(Material material, SolidColorBrush brush, List<ViewportMaterialLayer> layers)
    {
        var filter = material switch
        {
            DiffuseMaterial diffuseFilter => diffuseFilter.Color,
            SpecularMaterial specularFilter => specularFilter.Color,
            EmissiveMaterial emissiveFilter => emissiveFilter.Color,
            _ => default,
        };
        if (brush.Opacity < 1 || brush.Color.A != OpaqueAlpha || filter.A != OpaqueAlpha)
        {
            throw new NotSupportedException("The native v1 renderer does not support transparent material layers.");
        }

        var color = Multiply(brush.Color, filter);
        if (material is DiffuseMaterial { AmbientColor.A: not OpaqueAlpha })
        {
            throw new NotSupportedException("The native v1 renderer requires an opaque ambient filter.");
        }

        if (material is DiffuseMaterial diffuse)
        {
            layers.Add(new(0, 0, color, Multiply(brush.Color, diffuse.AmbientColor), 0) { Brush = Linear(brush.Color) });
        }
        else if (material is SpecularMaterial specular)
        {
            var power = SceneMeshPreparation.ToFloat(specular.SpecularPower);
            if (power < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(material), "Specular power must be nonnegative.");
            }

            layers.Add(new(1, 0, color, new(0, 0, 0, 1), power) { Brush = Linear(brush.Color) });
        }
        else
        {
            layers.Add(new(EmissiveKind, 0, color, new(0, 0, 0, 1), 0) { Brush = Linear(brush.Color) });
        }
    }

    /// <summary>Stores the Multiply value.</summary>
    /// <param name="a">The a value.</param>
    /// <param name="b">The b value.</param>
    /// <returns>The computed value.</returns>
    private static ViewportColor Multiply(Color a, Color b) => new(
        ToLinear((a.R / ChannelMaximum) * (b.R / ChannelMaximum)),
        ToLinear((a.G / ChannelMaximum) * (b.G / ChannelMaximum)),
        ToLinear((a.B / ChannelMaximum) * (b.B / ChannelMaximum)),
        (a.A / ChannelMaximum) * (b.A / ChannelMaximum));

    /// <summary>Stores the ToLinear value.</summary>
    /// <param name="channel">The channel value.</param>
    /// <returns>The computed value.</returns>
    private static float ToLinear(byte channel) => ToLinear(channel / ChannelMaximum);

    /// <summary>Decodes a normalized sRGB channel to the linear packet representation.</summary>
    /// <param name="value">The sRGB channel.</param>
    /// <returns>The linear channel.</returns>
    private static float ToLinear(float value) =>
        value <= LinearThreshold ? value / LinearSlope : (float)Math.Pow((value + GammaOffset) / GammaScale, GammaExponent);

    /// <summary>Stores the Invalidate value.</summary>
    private void Invalidate()
    {
        lock (_gate)
        {
            _revision = checked(_revision + 1);
            _snapshot = null;
        }
    }

    /// <summary>Stores the Prepare value.</summary>
    /// <param name="material">The shared front-face material.</param>
    /// <returns>The computed value.</returns>
    private ViewportMaterialResource Prepare(Material material)
    {
        _subscription ??= WeakSceneSubscription.Create(material, this, static cache => cache.Invalidate());
        lock (_gate)
        {
            var textureVersion = ReadTextureVersion(material);
            if (_snapshot is not null && textureVersion != _textureVersion)
            {
                _revision = checked(_revision + 1);
                _snapshot = null;
            }

            if (_snapshot is not null)
            {
                return _snapshot;
            }

            _textureVersion = textureVersion;
            List<ViewportMaterialLayer> layers = [];
            AddLayers(material, layers, [with(comparer: ReferenceEqualityComparer.Instance)]);
            _snapshot = new(_id, _revision, layers.ToArray());
            return _snapshot;
        }
    }
}
