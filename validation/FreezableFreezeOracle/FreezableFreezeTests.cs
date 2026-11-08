// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RPF.Validation.FreezableFreezeOracle;

/// <summary>Checks the native freeze notification boundary.</summary>
public sealed class FreezableFreezeTests
{
    /// <summary>Checks the order, sender and state observed by nested freeze callbacks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedFreezeNotifiesOwnersFirstAndCallsOnChangedTwice()
    {
        var log = new List<string>();
        var child = new Node { Name = "child", Log = log };
        var parent = new Node { Name = "parent", Child = child, Log = log };
        var ordinary = new Owner { Child = parent, Log = log };
        child.Changed += (sender, args) => log.Add($"child.changed:{((Node)sender!).Name}:{ReferenceEquals(args, EventArgs.Empty)}");
        parent.Changed += (sender, args) => log.Add($"parent.changed:{((Node)sender!).Name}:{ReferenceEquals(args, EventArgs.Empty)}");
        log.Clear();
        var canFreeze = parent.CanFreeze;
        parent.Freeze();
        parent.Freeze();
        child.Freeze();
        GC.KeepAlive(ordinary);

        var runtime = typeof(Freezable).Assembly.Location;
        await Assert.That(runtime).Contains("10.0.13");
        await Assert.That(canFreeze).IsTrue();
        await Assert.That(string.Join("|", log)).IsEqualTo(
            "child.on:True:True|parent.on:False:False|owner.metadata:parent:False:True|parent.metadata:child:True:True|parent.changed:child:True|child.changed:child:True|child.on:True:True|" +
            "parent.on:True:True|owner.metadata:parent:True:True|parent.changed:parent:True|parent.on:True:True");
    }

    /// <summary>Checks partial publication and context retention when a handler throws.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingChildHandlerLeavesChildFrozenAndParentMutableUntilRetry()
    {
        var log = new List<string>();
        var child = new Node { Name = "child", Log = log };
        var parent = new Node { Name = "parent", Child = child, Log = log };
        var expected = new InvalidOperationException("changed handler failed");
        var context = typeof(Freezable).GetProperty("InheritanceContext", BindingFlags.Instance | BindingFlags.NonPublic)!;
        object? contextDuringHandler = null;
        var late = 0;
        parent.Changed += (sender, _) => log.Add($"parent.changed:{((Node)sender!).Name}");
        child.Changed += (_, _) =>
        {
            contextDuringHandler = context.GetValue(child);
            log.Add("throw");
            throw expected;
        };
        child.Changed += (_, _) => late++;
        log.Clear();
        Exception? failure = null;
        try
        {
            parent.Freeze();
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var firstLog = string.Join("|", log);
        var childFrozenAfterFailure = child.IsFrozen && child.Dispatcher is null;
        var parentMutableAfterFailure = !parent.IsFrozen && parent.Dispatcher is not null;
        var childContextAfterFailure = context.GetValue(child);
        log.Clear();
        parent.Freeze();
        var retryLog = string.Join("|", log);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(firstLog).IsEqualTo("child.on:True:True|parent.on:False:False|parent.metadata:child:True:True|parent.changed:child|throw");
        await Assert.That(childFrozenAfterFailure).IsTrue();
        await Assert.That(parentMutableAfterFailure).IsTrue();
        await Assert.That(contextDuringHandler).IsSameReferenceAs(parent);
        await Assert.That(childContextAfterFailure).IsSameReferenceAs(parent);
        await Assert.That(late).IsEqualTo(0);
        await Assert.That(retryLog).IsEqualTo("parent.on:True:True|parent.changed:parent|parent.on:True:True");
    }

    /// <summary>Checks reentrant calls and mutations during a descendant's freeze notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildCallbackCanMutateParentAndFreezeIndependentNode()
    {
        const int UpdatedValue = 17;
        var child = new Node();
        var parent = new Node { Child = child };
        var unrelated = new Node();
        child.Changed += (_, _) =>
        {
            child.Freeze();
            parent.SetValue(Node.NumberProperty, UpdatedValue);
            unrelated.Freeze();
        };
        parent.Freeze();

        await Assert.That(parent.GetValue(Node.NumberProperty)).IsEqualTo(UpdatedValue);
        await Assert.That(unrelated.IsFrozen).IsTrue();
    }

    /// <summary>Checks that explicitly freezing an exposed mutable default promotes it to a local value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeCachedDefaultPromotesItToLocalValue()
    {
        var geometry = new PathGeometry();
        var cachedDefault = geometry.Figures;
        var localBefore = geometry.ReadLocalValue(PathGeometry.FiguresProperty);
        var callbacks = 0;
        cachedDefault.Changed += (_, _) => callbacks++;

        cachedDefault.Freeze();
        var localAfter = geometry.ReadLocalValue(PathGeometry.FiguresProperty);
        var effectiveAfter = geometry.Figures;

        await Assert.That(localBefore).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(localAfter).IsSameReferenceAs(cachedDefault);
        await Assert.That(effectiveAfter).IsSameReferenceAs(cachedDefault);
        await Assert.That(cachedDefault.IsFrozen).IsTrue();
        await Assert.That(geometry.IsFrozen).IsFalse();
        await Assert.That(callbacks).IsEqualTo(1);
    }

    /// <summary>Checks that freezing the owner replaces its cached default with the frozen prototype.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeOwnerDiscardsCachedDefaultAndItsHandlers()
    {
        var geometry = new PathGeometry();
        var cachedDefault = geometry.Figures;
        var prototype = PathGeometry.FiguresProperty.GetMetadata(typeof(PathGeometry)).DefaultValue;
        var callbacks = 0;
        cachedDefault.Changed += (_, _) => callbacks++;

        geometry.Freeze();
        var localAfter = geometry.ReadLocalValue(PathGeometry.FiguresProperty);
        var effectiveAfter = geometry.Figures;

        await Assert.That(localAfter).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(effectiveAfter).IsSameReferenceAs(prototype);
        await Assert.That(cachedDefault).IsNotSameReferenceAs(effectiveAfter);
        await Assert.That(cachedDefault.IsFrozen).IsTrue();
        await Assert.That(geometry.IsFrozen).IsTrue();
        await Assert.That(callbacks).IsEqualTo(0);
    }

    /// <summary>Checks that a false preparation return after freezing a child does not veto native publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezeIgnoresFalsePreparationReturn()
    {
        var child = new Node();
        var parent = new FalsePreparationNode(child);
        var canFreeze = parent.CanFreeze;

        parent.Freeze();

        await Assert.That(canFreeze).IsTrue();
        await Assert.That(parent.ChildFrozenInsidePreparation).IsTrue();
        await Assert.That(child.IsFrozen).IsTrue();
        await Assert.That(parent.IsFrozen).IsTrue();
        await Assert.That(parent.Dispatcher).IsNull();
    }

    /// <summary>Returns false from preparation after successfully freezing an owned CLR child.</summary>
    /// <param name="child">The child frozen by the static helper.</param>
    private sealed class FalsePreparationNode(Node child) : Freezable
    {
        /// <summary>Gets whether child publication completed before preparation returned.</summary>
        internal bool ChildFrozenInsidePreparation { get; private set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new FalsePreparationNode(new());

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return Freeze(child, true);
            }

            _ = Freeze(child, false);
            ChildFrozenInsidePreparation = child.IsFrozen;
            return false;
        }
    }

    /// <summary>Records freeze and subproperty notifications in a Freezable graph.</summary>
    private sealed class Node : Freezable
    {
        /// <summary>Identifies the nested graph node.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.Register(nameof(Child), typeof(Node), typeof(Node), new(null, MetadataChanged));

        /// <summary>Identifies the value set by a reentrant callback.</summary>
        internal static readonly DependencyProperty NumberProperty = DependencyProperty.Register("Number", typeof(int), typeof(Node));

        /// <summary>Gets or sets the nested graph node.</summary>
        internal Node? Child
        {
            get => (Node?)GetValue(ChildProperty);
            set => SetValue(ChildProperty, value);
        }

        /// <summary>Gets the name recorded in the callback log.</summary>
        internal string Name { get; init; } = string.Empty;

        /// <summary>Gets the callback log.</summary>
        internal List<string>? Log { get; init; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new Node();

        /// <inheritdoc/>
        protected override void OnChanged() => Log?.Add($"{Name}.on:{IsFrozen}:{Dispatcher is null}");

        /// <summary>Records the state and identity of the value when the callback runs.</summary>
        /// <param name="owner">The node whose property is invalidated.</param>
        /// <param name="args">The property values observed by the callback.</param>
        private static void MetadataChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            if (owner is not Node { Log: { } log } parent || args.NewValue is not Node child)
            {
                return;
            }

            log.Add($"{parent.Name}.metadata:{child.Name}:{child.IsFrozen}:{ReferenceEquals(args.OldValue, args.NewValue)}");
        }
    }

    /// <summary>Records subproperty notifications outside the Freezable graph.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the property that owns the Freezable graph.</summary>
        internal static readonly DependencyProperty ChildProperty = DependencyProperty.Register(nameof(Child), typeof(Node), typeof(Owner), new(null, MetadataChanged));

        /// <summary>Gets or sets the root of the owned graph.</summary>
        internal Node? Child
        {
            get => (Node?)GetValue(ChildProperty);
            set => SetValue(ChildProperty, value);
        }

        /// <summary>Gets the callback log.</summary>
        internal List<string>? Log { get; init; }

        /// <summary>Records the state and identity of the value when the callback runs.</summary>
        /// <param name="owner">The object whose property is invalidated.</param>
        /// <param name="args">The property values observed by the callback.</param>
        private static void MetadataChanged(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            if (owner is not Owner { Log: { } log } || args.NewValue is not Node child)
            {
                return;
            }

            log.Add($"owner.metadata:{child.Name}:{child.IsFrozen}:{ReferenceEquals(args.OldValue, args.NewValue)}");
        }
    }
}
