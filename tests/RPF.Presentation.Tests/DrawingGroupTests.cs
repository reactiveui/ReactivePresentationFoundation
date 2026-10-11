// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace RPF.Presentation.Tests;

/// <summary>Verifies supported retained drawing graph and input resource behavior.</summary>
public sealed class DrawingGroupTests
{
    /// <summary>The side of a recorded rectangle.</summary>
    private const double Extent = 10;

    /// <summary>The applied horizontal translation.</summary>
    private const double Translation = 5;

    /// <summary>The number of children after appending.</summary>
    private const int TwoChildren = 2;

    /// <summary>Verifies per-owner children and live transformed/clipped bounds.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenBoundsCloneAndFreezeRetainGraph()
    {
        DrawingGroup first = new();
        DrawingGroup second = new();
        RectangleGeometry geometry = new(new Rect(0, 0, Extent, Extent));
        first.Children.Add(new GeometryDrawing(Brushes.Red, null, geometry));
        first.ClipGeometry = new RectangleGeometry(new Rect(0, 0, Translation, Extent));
        first.Transform = new TranslateTransform(Translation, 0);
        await Assert.That(second.Children.Count).IsEqualTo(0);
        await Assert.That(first.Bounds).IsEqualTo(new(Translation, 0, Translation, Extent));
        var clone = first.Clone();
        geometry.Rect = new(0, 0, Translation, Translation);
        await Assert.That(first.Bounds.Height).IsEqualTo(Translation);
        await Assert.That(clone.Bounds.Height).IsEqualTo(Extent);
        first.Freeze();
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(first.Children.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
    }

    /// <summary>Verifies open replaces atomically and append retains previous children.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RecordingPublishesGeometryClipsAndImages()
    {
        DrawingGroup group = new();
        using (var context = group.Open())
        {
            context.PushClip(new Rect(0, 0, Extent, Extent));
            context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
            context.Pop();
        }

        await Assert.That(group.Children.Count).IsEqualTo(1);
        await Assert.That(group.Bounds).IsEqualTo(new(0, 0, Extent, Extent));
        using (var context = group.Append())
        {
            DrawingImage image = new(new GeometryDrawing(Brushes.Blue, null, new RectangleGeometry(new Rect(0, 0, Extent, Extent))));
            context.DrawImage(image, new(Extent, 0, Extent, Extent));
        }

        await Assert.That(group.Children.Count).IsEqualTo(TwoChildren);
        await Assert.That(group.Bounds.Width).IsEqualTo(Extent + Extent);
        var children = group.Children;
        using (var context = group.Open())
        {
            await Assert.That(group.Children).IsEqualTo(children);
            context.DrawGeometry(Brushes.Blue, null, new RectangleGeometry(new Rect(0, 0, Translation, Translation)));
        }

        await Assert.That(group.Children.Count).IsEqualTo(1);
        await Assert.That(group.Bounds.Width).IsEqualTo(Translation);
    }

    /// <summary>Verifies append rollback when a collection notification fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AppendNotificationFailureRollsBackChildren()
    {
        DrawingGroup group = new();
        group.Children.Add(new GeometryDrawing());
        group.Children.Changed += static (_, _) => throw new InvalidOperationException("Observer failure");
        var context = group.Append();
        context.DrawRectangle(Brushes.Red, null, new(0, 0, Extent, Extent));
        await Assert.That(context.Close).Throws<InvalidOperationException>();
        await Assert.That(group.Children.Count).IsEqualTo(1);
    }

    /// <summary>Verifies frozen marker identity, serialization and explicit bitmap cloning.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyInputDefaultsAndClonesAreIndependent()
    {
        BitmapEffectInput input = new();
        await Assert.That(input.Input).IsEqualTo(BitmapEffectInput.ContextInputSource);
        await Assert.That(input.ShouldSerializeInput()).IsFalse();
        await Assert.That(BitmapEffectInput.ContextInputSource.IsFrozen).IsTrue();
        BitmapSource bitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(ReadOnlySpan<byte>.Empty, 1, 1);
        input.Input = bitmap;
        input.AreaToApplyEffect = new(0, 0, Extent, Extent);
        var clone = input.Clone();
        await Assert.That(clone.ShouldSerializeInput()).IsTrue();
        await Assert.That(ReferenceEquals(clone.Input, bitmap)).IsFalse();
        await Assert.That(clone.Input?.Width).IsEqualTo(bitmap.Width);
        input.Freeze();
        await Assert.That(bitmap.IsFrozen).IsTrue();
        await Assert.That(clone.IsFrozen).IsFalse();
    }
}
