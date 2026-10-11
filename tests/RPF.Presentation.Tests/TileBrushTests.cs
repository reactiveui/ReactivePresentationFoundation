// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies tile-brush dependency properties and inherited resource semantics.</summary>
public sealed class TileBrushTests
{
    /// <summary>An undefined enum value.</summary>
    private const int InvalidEnum = 99;

    /// <summary>The inherited opacity used by copy tests.</summary>
    private const double HalfOpacity = 0.5;

    /// <summary>Identifies a tile alignment resource.</summary>
    private static readonly object AlignmentKey = new();

    /// <summary>Verifies the eight documented property defaults and content-bounds extension point.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAndDerivedContentBoundsMatchContract()
    {
        var brush = new ProbeTileBrush();
        await Assert.That(brush.ViewportUnits).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
        await Assert.That(brush.ViewboxUnits).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
        await Assert.That(brush.Viewport).IsEqualTo(new(0, 0, 1, 1));
        await Assert.That(brush.Viewbox).IsEqualTo(new(0, 0, 1, 1));
        await Assert.That(brush.Stretch).IsEqualTo(Stretch.Fill);
        await Assert.That(brush.TileMode).IsEqualTo(TileMode.None);
        await Assert.That(brush.AlignmentX).IsEqualTo(AlignmentX.Center);
        await Assert.That(brush.AlignmentY).IsEqualTo(AlignmentY.Center);
        await Assert.That(brush.ContentBounds).IsEqualTo(new(0, 0, 1, 1));
        await Assert.That(TileBrush.ViewportProperty.OwnerType).IsEqualTo(typeof(TileBrush));
        await Assert.That(TileBrush.ViewboxProperty.PropertyType).IsEqualTo(typeof(Rect));
    }

    /// <summary>Verifies enum validation through both wrappers and direct dependency-property writes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UndefinedEnumsAreRejectedWithoutChangingDefaults()
    {
        var brush = new ProbeTileBrush();
        await Assert.That(() => brush.AlignmentX = (AlignmentX)InvalidEnum).Throws<ArgumentException>();
        await Assert.That(() => brush.AlignmentY = (AlignmentY)InvalidEnum).Throws<ArgumentException>();
        await Assert.That(() => brush.Stretch = (Stretch)InvalidEnum).Throws<ArgumentException>();
        await Assert.That(() => brush.TileMode = (TileMode)InvalidEnum).Throws<ArgumentException>();
        await Assert.That(() => brush.ViewboxUnits = (BrushMappingMode)InvalidEnum).Throws<ArgumentException>();
        await Assert.That(() => brush.SetValue(TileBrush.ViewportUnitsProperty, (BrushMappingMode)InvalidEnum)).Throws<ArgumentException>();
        await Assert.That(brush.AlignmentX).IsEqualTo(AlignmentX.Center);
        await Assert.That(brush.AlignmentY).IsEqualTo(AlignmentY.Center);
        await Assert.That(brush.Stretch).IsEqualTo(Stretch.Fill);
        await Assert.That(brush.TileMode).IsEqualTo(TileMode.None);
        await Assert.That(brush.ViewboxUnits).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
        await Assert.That(brush.ViewportUnits).IsEqualTo(BrushMappingMode.RelativeToBoundingBox);
    }

    /// <summary>Verifies rectangles have no additional validation and clearing restores metadata defaults.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RectangleValuesAndChangesUseDependencyPropertyStorage()
    {
        var brush = new ProbeTileBrush();
        const int expectedChanges = 2;
        var changes = 0;
        brush.Changed += (_, _) => changes++;
        brush.Viewbox = Rect.Empty;
        brush.Viewport = new(double.NaN, 0, double.PositiveInfinity, 1);
        var viewport = (Rect)brush.GetValue(TileBrush.ViewportProperty)!;
        await Assert.That(brush.Viewbox.IsEmpty).IsTrue();
        await Assert.That(double.IsNaN(viewport.X)).IsTrue();
        await Assert.That(double.IsPositiveInfinity(viewport.Width)).IsTrue();
        await Assert.That(changes).IsEqualTo(expectedChanges);
        brush.ClearValue(TileBrush.ViewboxProperty);
        await Assert.That(brush.Viewbox).IsEqualTo(new(0, 0, 1, 1));
    }

    /// <summary>Verifies typed copies preserve tile values and deep-copy inherited transform graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CopiesAndFreezePreserveTileValuesAndTransformOwnership()
    {
        const double scale = 2;
        const double viewboxSize = 2;
        var transform = new TranslateTransform(1, 1);
        var relative = new ScaleTransform(scale, scale);
        var brush = new ProbeTileBrush
        {
            AlignmentX = AlignmentX.Right,
            AlignmentY = AlignmentY.Bottom,
            Stretch = Stretch.UniformToFill,
            TileMode = TileMode.FlipXY,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            Viewport = Rect.Empty,
            Viewbox = new(1, 1, viewboxSize, viewboxSize),
            Opacity = HalfOpacity,
            Transform = transform,
            RelativeTransform = relative,
        };
        TileBrush clone = brush.Clone();
        TileBrush current = brush.CloneCurrentValue();
        await Assert.That(clone).IsTypeOf<ProbeTileBrush>();
        await Assert.That(clone.AlignmentX).IsEqualTo(AlignmentX.Right);
        await Assert.That(clone.AlignmentY).IsEqualTo(AlignmentY.Bottom);
        await Assert.That(clone.Stretch).IsEqualTo(Stretch.UniformToFill);
        await Assert.That(clone.TileMode).IsEqualTo(TileMode.FlipXY);
        await Assert.That(clone.ViewportUnits).IsEqualTo(BrushMappingMode.Absolute);
        await Assert.That(clone.ViewboxUnits).IsEqualTo(BrushMappingMode.Absolute);
        await Assert.That(clone.Viewport.IsEmpty).IsTrue();
        await Assert.That(clone.Viewbox).IsEqualTo(brush.Viewbox);
        await Assert.That(clone.Opacity).IsEqualTo(HalfOpacity);
        await Assert.That(clone.Transform).IsNotSameReferenceAs(transform);
        await Assert.That(current.RelativeTransform).IsNotSameReferenceAs(relative);
        clone.AlignmentX = AlignmentX.Left;
        await Assert.That(brush.AlignmentX).IsEqualTo(AlignmentX.Right);
        brush.Freeze();
        await Assert.That(transform.IsFrozen).IsTrue();
        await Assert.That(relative.IsFrozen).IsTrue();
        await Assert.That(() => brush.TileMode = TileMode.Tile).Throws<InvalidOperationException>();
        await Assert.That(() => transform.X = 0).Throws<InvalidOperationException>();
        await Assert.That(clone.IsFrozen).IsFalse();
        await Assert.That(current.IsFrozen).IsFalse();
    }

    /// <summary>Verifies resource references resolve through brush owners and participate in cloning and freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DynamicResourcesFollowOwnerAndCopySemantics()
    {
        var brush = new ProbeTileBrush();
        brush.SetValue(TileBrush.AlignmentXProperty, new DynamicResourceExtension(AlignmentKey).ProvideValue(null!));
        var owner = new Border();
        owner.Resources[AlignmentKey] = AlignmentX.Right;
        owner.Background = brush;
        await Assert.That(brush.AlignmentX).IsEqualTo(AlignmentX.Right);
        var clone = brush.Clone();
        var current = brush.CloneCurrentValue();
        var frozen = (TileBrush)brush.GetCurrentValueAsFrozen();
        owner.Resources[AlignmentKey] = AlignmentX.Left;
        await Assert.That(brush.AlignmentX).IsEqualTo(AlignmentX.Left);
        await Assert.That(current.AlignmentX).IsEqualTo(AlignmentX.Right);
        await Assert.That(frozen.AlignmentX).IsEqualTo(AlignmentX.Right);
        await Assert.That(frozen.IsFrozen).IsTrue();
        await Assert.That(brush.CanFreeze).IsFalse();
        await Assert.That(clone.CanFreeze).IsFalse();
        await Assert.That(() => brush.Freeze()).Throws<InvalidOperationException>();
        var cloneOwner = new Border();
        cloneOwner.Resources[AlignmentKey] = AlignmentX.Left;
        cloneOwner.Background = clone;
        await Assert.That(clone.AlignmentX).IsEqualTo(AlignmentX.Left);
        await Assert.That(current.CanFreeze).IsTrue();
    }

    /// <summary>Provides the minimal externally derivable tile-brush content contract.</summary>
    private sealed class ProbeTileBrush : TileBrush
    {
        /// <summary>Gets the bounds exposed by the protected extension point.</summary>
        internal Rect ContentBounds
        {
            get
            {
                GetContentBounds(out var bounds);
                return bounds;
            }
        }

        /// <inheritdoc/>
        protected override void GetContentBounds(out Rect contentBounds) => contentBounds = new(0, 0, 1, 1);

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new ProbeTileBrush();
    }
}
