// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks TransformGroup's pinned WPF default collection and matrix contracts.</summary>
public sealed class TransformGroupDefaultTests
{
    /// <summary>The translation used to distinguish copies and composition order.</summary>
    private const double Offset = 7;

    /// <summary>The scale used to distinguish multiplication order.</summary>
    private const double Scale = 3;

    /// <summary>The expected number of composed transformations.</summary>
    private const int ChildCount = 2;

    /// <summary>Content metadata admits implicit transformation children in WPF markup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitXamlChildrenComposeInOrder()
    {
        const string markup = """
            <TransformGroup xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <TranslateTransform X="7" />
              <ScaleTransform ScaleX="3" ScaleY="1" />
            </TransformGroup>
            """;
        var group = (TransformGroup)System.Xaml.XamlServices.Parse(markup);
        await Assert.That(group.Children.Count).IsEqualTo(ChildCount);
        await Assert.That(group.Value.Transform(default(Point)).X).IsEqualTo(Offset * Scale);
    }

    /// <summary>Each owner lazily exposes a stable mutable default while metadata keeps a frozen prototype.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAreStablePerOwnerAndRemainUnsetUntilMutation()
    {
        var first = new TransformGroup();
        var second = new TransformGroup();
        var property = TransformGroup.ChildrenProperty;
        var prototype = (TransformCollection)property.GetMetadata(typeof(TransformGroup)).DefaultValue;
        await Assert.That(first.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(prototype.IsFrozen).IsTrue();
        await Assert.That(prototype.Count).IsEqualTo(0);
        var children = first.Children;
        await Assert.That(children).IsSameReferenceAs(first.Children);
        await Assert.That(children).IsNotSameReferenceAs(second.Children);
        await Assert.That(children).IsNotSameReferenceAs(prototype);
        await Assert.That(children.IsFrozen).IsFalse();
        await Assert.That(first.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        children.Add(new TranslateTransform(Offset, 0));
        await Assert.That(first.ReadLocalValue(property)).IsSameReferenceAs(children);
        await Assert.That(second.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(second.Children.Count).IsEqualTo(0);
        await Assert.That(prototype.Count).IsEqualTo(0);
    }

    /// <summary>Clearing a promoted default creates a fresh default and retires the former ownership edge.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClearedPromotedDefaultCannotPromoteItsFormerOwner()
    {
        var group = new TransformGroup();
        var retired = group.Children;
        retired.Add(new TranslateTransform(Offset, 0));
        group.ClearValue(TransformGroup.ChildrenProperty);
        var fresh = group.Children;
        var changes = 0;
        group.Changed += (_, _) => changes++;
        retired.Add(new ScaleTransform(Scale, Scale));
        await Assert.That(changes).IsEqualTo(0);
        await Assert.That(fresh).IsNotSameReferenceAs(retired);
        await Assert.That(group.Children).IsSameReferenceAs(fresh);
        await Assert.That(fresh.Count).IsEqualTo(0);
        await Assert.That(group.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        fresh.Add(new TranslateTransform());
        await Assert.That(group.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(fresh);
        await Assert.That(changes).IsEqualTo(1);
    }

    /// <summary>Replacing an unpromoted cached default also retires its promotion subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacedCachedDefaultDoesNotReturnAfterClear()
    {
        var group = new TransformGroup();
        var retired = group.Children;
        group.Children = new();
        group.ClearValue(TransformGroup.ChildrenProperty);
        retired.Add(new TranslateTransform(Offset, 0));
        await Assert.That(group.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(group.Children).IsNotSameReferenceAs(retired);
        await Assert.That(group.Children.Count).IsEqualTo(0);
    }

    /// <summary>Null and empty children yield identity and populated children multiply in collection order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueHandlesNullEmptyAndOrderedChildren()
    {
        var group = new TransformGroup();
        await Assert.That(group.Value).IsEqualTo(Matrix.Identity);
        group.Children = null;
        await Assert.That(group.Value).IsEqualTo(Matrix.Identity);
        var translate = new TranslateTransform(Offset, 0);
        var scale = new ScaleTransform(Scale, 1);
        group.Children = new TransformCollection { translate, scale };
        await Assert.That(group.Value).IsEqualTo(translate.Value * scale.Value);
        await Assert.That(group.Value.OffsetX).IsEqualTo(Offset * Scale);
        group.Children = new TransformCollection { scale, translate };
        await Assert.That(group.Value).IsEqualTo(scale.Value * translate.Value);
        await Assert.That(group.Value.OffsetX).IsEqualTo(Offset);
        group.Children = new TransformCollection { translate };
        await Assert.That(group.Value).IsEqualTo(translate.Value);
    }

    /// <summary>All four copy modes deeply copy populated mutable child graphs.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllCloneModesCopyPopulatedChildren()
    {
        var leaf = new TranslateTransform(Offset, 0);
        var nested = new TransformGroup { Children = new TransformCollection { leaf } };
        var source = new TransformGroup { Children = new TransformCollection { nested } };
        TransformGroup[] copies = [source.Clone(), source.CloneCurrentValue(), (TransformGroup)source.GetAsFrozen(), (TransformGroup)source.GetCurrentValueAsFrozen()];
        foreach (var copy in copies)
        {
            await Assert.That(copy.Value).IsEqualTo(source.Value);
            await Assert.That(copy.Children).IsNotSameReferenceAs(source.Children);
            var copiedNested = (TransformGroup)copy.Children[0];
            await Assert.That(copiedNested).IsNotSameReferenceAs(nested);
            await Assert.That(copiedNested.Children[0]).IsNotSameReferenceAs(leaf);
            await Assert.That(copiedNested.IsFrozen).IsEqualTo(copy.IsFrozen);
            await Assert.That(copiedNested.Children.IsFrozen).IsEqualTo(copy.IsFrozen);
            await Assert.That(copiedNested.Children[0].IsFrozen).IsEqualTo(copy.IsFrozen);
        }

        await Assert.That(copies[0].IsFrozen).IsFalse();
        await Assert.That(copies[1].IsFrozen).IsFalse();
        await Assert.That(copies[ChildCount].IsFrozen).IsTrue();
        await Assert.That(copies[ChildCount + 1].IsFrozen).IsTrue();
        ((TransformGroup)copies[0].Children[0]).Children.Clear();
        await Assert.That(leaf.X).IsEqualTo(Offset);
        await Assert.That(nested.Children.Count).IsEqualTo(1);
    }

    /// <summary>Cached untouched defaults and explicit null survive all four copy modes independently.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AllCloneModesHandleCachedDefaultsAndNull()
    {
        var source = new TransformGroup();
        var cached = source.Children;
        TransformGroup[] defaults = [source.Clone(), source.CloneCurrentValue(), (TransformGroup)source.GetAsFrozen(), (TransformGroup)source.GetCurrentValueAsFrozen()];
        foreach (var copy in defaults)
        {
            await Assert.That(copy.Children.Count).IsEqualTo(0);
            await Assert.That(copy.ReadLocalValue(TransformGroup.ChildrenProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(copy.Children).IsNotSameReferenceAs(cached);
            await Assert.That(copy.Children.IsFrozen).IsEqualTo(copy.IsFrozen);
            await Assert.That(copy.Value).IsEqualTo(Matrix.Identity);
        }

        cached.Add(new TranslateTransform(Offset, 0));
        foreach (var copy in defaults)
        {
            await Assert.That(copy.Children.Count).IsEqualTo(0);
        }

        source.Children = null;
        foreach (var copy in new[] { source.Clone(), source.CloneCurrentValue(), (TransformGroup)source.GetAsFrozen(), (TransformGroup)source.GetCurrentValueAsFrozen() })
        {
            await Assert.That(copy.Children).IsNull();
            await Assert.That(copy.ReadLocalValue(TransformGroup.ChildrenProperty)).IsNull();
            await Assert.That(copy.Value).IsEqualTo(Matrix.Identity);
        }
    }

    /// <summary>Mutable group reads enforce dispatcher affinity and recursively frozen graphs allow worker reads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FrozenPopulatedGraphSupportsWorkerReads()
    {
        var leaf = new TranslateTransform(Offset, 0);
        var nested = new TransformGroup { Children = new TransformCollection { leaf } };
        var group = new TransformGroup { Children = new TransformCollection { nested, new ScaleTransform(Scale, 1) } };
        var valueFailure = RunOnWorker(() => _ = group.Value);
        var childrenFailure = RunOnWorker(() => _ = group.Children);
        var writeFailure = RunOnWorker(() => group.Children = null);
        await Assert.That(valueFailure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(childrenFailure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        await Assert.That(writeFailure?.GetType()).IsEqualTo(typeof(InvalidOperationException));
        group.Freeze();
        await Assert.That(group.Children.IsFrozen).IsTrue();
        await Assert.That(nested.IsFrozen).IsTrue();
        await Assert.That(nested.Children.IsFrozen).IsTrue();
        await Assert.That(leaf.IsFrozen).IsTrue();
        var matrix = Matrix.Identity;
        var count = 0;
        var failure = RunOnWorker(() =>
        {
            matrix = group.Value;
            count = group.Children.Count;
        });
        await Assert.That(failure).IsNull();
        await Assert.That(matrix.OffsetX).IsEqualTo(Offset * Scale);
        await Assert.That(count).IsEqualTo(ChildCount);
    }

    /// <summary>Content metadata and reference signatures retain the canonical nullable-oblivious surface.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentAndReferenceMetadataMatchCanonicalSurface()
    {
        var type = typeof(TransformGroup);
        var content = type.GetCustomAttribute<ContentPropertyAttribute>();
        await Assert.That(content!.Name).IsEqualTo(nameof(TransformGroup.Children));
        var context = new NullabilityInfoContext();
        var children = type.GetProperty(nameof(TransformGroup.Children))!;
        await Assert.That(context.Create(children).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(children).WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(type.GetField(nameof(TransformGroup.ChildrenProperty))!).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var name in new[] { nameof(TransformGroup.Clone), nameof(TransformGroup.CloneCurrentValue) })
        {
            var method = type.GetMethod(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
            await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        }

        var factory = type.GetMethod("CreateInstanceCore", BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(context.Create(factory.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Runs a worker synchronously so the test resumes on the creating thread.</summary>
    /// <param name="action">The operation to execute on the worker.</param>
    /// <returns>The worker's exception, or null when the operation succeeded.</returns>
    private static Exception? RunOnWorker(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();
        return failure;
    }
}
