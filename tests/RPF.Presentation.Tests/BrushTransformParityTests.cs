// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks shared identity defaults and brush transform ownership.</summary>
public sealed class BrushTransformParityTests
{
    /// <summary>The translation used to distinguish a cloned transform.</summary>
    private const double Offset = 12;

    /// <summary>Default transforms are immutable and do not allocate on each read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAreSharedFrozenIdentity()
    {
        var brush = new SolidColorBrush();
        await Assert.That(Transform.Identity).IsSameReferenceAs(Transform.Identity);
        await Assert.That(Transform.Identity.IsFrozen).IsTrue();
        await Assert.That(brush.Transform).IsSameReferenceAs(Transform.Identity);
        await Assert.That(brush.RelativeTransform).IsSameReferenceAs(Transform.Identity);
        await Assert.That(brush.ReadLocalValue(Brush.TransformProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>Transforms participate in deep cloning and recursive freezing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloneAndFreezeFollowTransformChildren()
    {
        var absolute = new TranslateTransform(Offset, 0);
        var relative = new ScaleTransform(Offset, 1);
        var brush = new SolidColorBrush { Transform = absolute, RelativeTransform = relative };
        var clone = brush.Clone();
        await Assert.That(clone.Transform).IsNotSameReferenceAs(absolute);
        await Assert.That(clone.RelativeTransform).IsNotSameReferenceAs(relative);
        await Assert.That(clone.Transform!.Value).IsEqualTo(absolute.Value);
        absolute.X = 0;
        await Assert.That(clone.Transform.Value.OffsetX).IsEqualTo(Offset);
        brush.Freeze();
        await Assert.That(absolute.IsFrozen).IsTrue();
        await Assert.That(relative.IsFrozen).IsTrue();
        await Assert.That(() => absolute.X = Offset).Throws<InvalidOperationException>();
    }

    /// <summary>Child mutation notifies brush listeners and null represents identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildMutationNotifiesAndNullIsAccepted()
    {
        var transform = new TranslateTransform();
        var brush = new SolidColorBrush { Transform = transform };
        var changes = 0;
        brush.Changed += (_, _) => changes++;
        transform.X = Offset;
        await Assert.That(changes).IsEqualTo(1);
        brush.Transform = null;
        brush.RelativeTransform = null;
        await Assert.That(brush.Transform).IsNull();
        await Assert.That(brush.RelativeTransform).IsNull();
    }

    /// <summary>Scalar color text is unavailable when it would lose an absolute transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SerializerRejectsLossyAbsoluteTransform()
    {
        var serializer = new System.Windows.Media.Converters.BrushValueSerializer();
        var brush = new SolidColorBrush(Colors.Red);
        await Assert.That(serializer.CanConvertToString(brush, null)).IsTrue();
        brush.Transform = new TranslateTransform(Offset, 0);
        await Assert.That(serializer.CanConvertToString(brush, null)).IsFalse();
        await Assert.That(() => serializer.ConvertToString(brush, null)).Throws<NotSupportedException>();
        brush.Transform = Transform.Identity;
        await Assert.That(serializer.CanConvertToString(brush, null)).IsTrue();
    }
}
