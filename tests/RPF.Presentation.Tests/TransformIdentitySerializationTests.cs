// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media.Animation;
using System.Windows.Media.Converters;

namespace RPF.Presentation.Tests;

/// <summary>Checks the pinned WPF distinction between current matrix identity and serializable transform identity.</summary>
public sealed class TransformIdentitySerializationTests
{
    /// <summary>An exactly representable offset for cancelling translations.</summary>
    private const double Offset = 8;

    /// <summary>A nonzero center that does not affect scalar identity predicates.</summary>
    private const double Center = 17;

    /// <summary>Null, scalar identities, and recursively identity groups permit stream geometry markup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IdentityTransformsPermitGeometryMarkup()
    {
        foreach (var transform in new Transform?[]
        {
            null, Transform.Identity, new MatrixTransform(), new TranslateTransform(),
            new ScaleTransform(1, 1, Center, -Center), new RotateTransform(0, Center, -Center),
            new SkewTransform(0, 0, Center, -Center), new TransformGroup(),
            new TransformGroup { Children = null! },
            new TransformGroup { Children = [new TranslateTransform(), new TransformGroup { Children = [new ScaleTransform()] }] },
        })
        {
            await AssertGeometrySerialization(transform, false);
        }
    }

    /// <summary>Group serialization preserves nonidentity children even when their matrices cancel exactly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CancellingChildrenStillRequireTransformSerialization()
    {
        var group = new TransformGroup { Children = [new TranslateTransform(Offset, 0), new TranslateTransform(-Offset, 0)] };
        await Assert.That(group.Value.IsIdentity).IsTrue();
        await AssertGeometrySerialization(group, true);
        await AssertGeometrySerialization(new TransformGroup { Children = [group] }, true);
        await AssertGeometrySerialization(new MatrixTransform(group.Value), false);
    }

    /// <summary>An animated identity remains significant until the animation is removed, for every scalar transform kind.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnimatedScalarIdentitiesRejectLossyGeometryMarkup()
    {
        foreach (var item in new (Transform Transform, DependencyProperty Property)[]
        {
            (new TranslateTransform(), TranslateTransform.XProperty),
            (new ScaleTransform(), ScaleTransform.CenterXProperty),
            (new RotateTransform(), RotateTransform.CenterXProperty),
            (new SkewTransform(), SkewTransform.CenterXProperty),
        })
        {
            item.Transform.BeginAnimation(item.Property, new DoubleAnimation());
            await Assert.That(item.Transform.Value.IsIdentity).IsTrue();
            await Assert.That(item.Transform.CanFreeze).IsFalse();
            await AssertGeometrySerialization(item.Transform, true);
            await AssertGeometrySerialization(new TransformGroup { Children = [item.Transform] }, true);
            item.Transform.BeginAnimation(item.Property, null);
            await AssertGeometrySerialization(item.Transform, false);
        }

        var matrix = new MatrixTransform();
        matrix.BeginAnimation(MatrixTransform.MatrixProperty, new MatrixAnimationUsingKeyFrames());
        await Assert.That(matrix.Value.IsIdentity).IsTrue();
        await AssertGeometrySerialization(matrix, true);
        matrix.BeginAnimation(MatrixTransform.MatrixProperty, null);
        await AssertGeometrySerialization(matrix, false);
    }

    /// <summary>Scalar identity depends on the defining factors and angles, independently of nonfinite centers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScalarIdentityDoesNotReadCenterCoordinates()
    {
        foreach (var transform in new Transform[]
        {
            new ScaleTransform(1, 1, double.NaN, double.NaN),
            new RotateTransform(0, double.NaN, double.NaN),
            new SkewTransform(0, 0, double.NaN, double.NaN),
        })
        {
            var geometry = new StreamGeometry { Transform = transform };
            await Assert.That(geometry.ShouldSerializeTransform()).IsFalse();
        }

        await AssertGeometrySerialization(new TranslateTransform(double.Epsilon, 0), true);
    }

    /// <summary>Frozen scalar identity transforms remain readable through frozen geometry on another thread.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenGeometryIdentityCanBeReadAcrossThreads()
    {
        List<StreamGeometry> geometries = [];
        foreach (var transform in new Transform[]
        {
            new MatrixTransform(), new TranslateTransform(), new ScaleTransform(),
            new RotateTransform(), new SkewTransform(), new TransformGroup(),
        })
        {
            var geometry = new StreamGeometry { Transform = transform };
            geometry.Freeze();
            geometries.Add(geometry);
        }

        foreach (var geometry in geometries)
        {
            var shouldSerialize = await Task.Run(geometry.ShouldSerializeTransform);
            await Assert.That(shouldSerialize).IsFalse();
        }
    }

    /// <summary>Checks both public eligibility surfaces and guarded converter output for one transform.</summary>
    /// <param name="transform">The transform assigned to a stream geometry.</param>
    /// <param name="shouldSerialize">Whether the transform must be retained in object markup.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertGeometrySerialization(Transform? transform, bool shouldSerialize)
    {
        var geometry = new StreamGeometry { Transform = transform };
        var converter = new GeometryConverter();
        var serializer = new GeometryValueSerializer();
        var context = new ConversionContext(geometry);
        await Assert.That(geometry.ShouldSerializeTransform()).IsEqualTo(shouldSerialize);
        await Assert.That(converter.CanConvertTo(context, typeof(string))).IsEqualTo(!shouldSerialize);
        await Assert.That(serializer.CanConvertToString(geometry, null!)).IsEqualTo(!shouldSerialize);
        if (!shouldSerialize)
        {
            return;
        }

        await Assert.That(() => converter.ConvertTo(context, CultureInfo.InvariantCulture, geometry, typeof(string))).Throws<NotSupportedException>();
        await Assert.That(() => serializer.ConvertToString(geometry, null!)).Throws<NotSupportedException>();
    }

    /// <summary>Provides the geometry instance consulted by the serialization-aware converter.</summary>
    /// <param name="geometry">The geometry being serialized.</param>
    private sealed class ConversionContext(Geometry geometry) : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object Instance => geometry;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
