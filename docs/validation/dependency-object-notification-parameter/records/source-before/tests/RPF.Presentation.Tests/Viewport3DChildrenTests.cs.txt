// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks real viewport child dependency values, markup ownership and dispatcher rejection.</summary>
public sealed class Viewport3DChildrenTests
{
    /// <summary>The bounded wait for dedicated ownership-test threads.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>Checks local and effective values retain each actual bridge's distinct mutable collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildrenPropertyStoresThePerInstanceOwnedBridgeCollection()
    {
        var first = new Viewport3D();
        var second = new Viewport3D();
        var children = first.Children;
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(first, 0);
        var effectiveIdentity = ReferenceEquals(first.GetValue(Viewport3D.ChildrenProperty), children);
        var localIdentity = ReferenceEquals(first.ReadLocalValue(Viewport3D.ChildrenProperty), children);
        var bridgeIdentity = ReferenceEquals(bridge.Children, children);
        var parentIdentity = ReferenceEquals(VisualTreeHelper.GetParent(bridge), first);
        var distinctInstances = !ReferenceEquals(second.Children, children);
        var localAssigned = first.HasLocalValue(Viewport3D.ChildrenProperty);
        await Assert.That(Viewport3D.ChildrenProperty.ReadOnly).IsTrue();
        await Assert.That(Viewport3D.ChildrenProperty.PropertyType).IsEqualTo(typeof(Visual3DCollection));
        await Assert.That(effectiveIdentity && localIdentity && bridgeIdentity && parentIdentity).IsTrue();
        await Assert.That(distinctInstances && localAssigned).IsTrue();
    }

    /// <summary>Checks public read-only mutations fail without clearing or replacing the real child collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyAssignmentsAndClearPreserveOwnedChildren()
    {
        var viewport = new Viewport3D();
        var children = viewport.Children;
        var child = new ModelVisual3D();
        children.Add(child);
        var rejectedSet = Throws<InvalidOperationException>(() => viewport.SetValue(Viewport3D.ChildrenProperty, null));
        var rejectedCurrent = Throws<InvalidOperationException>(() => viewport.SetCurrentValue(Viewport3D.ChildrenProperty, children));
        var rejectedClear = Throws<InvalidOperationException>(() => viewport.ClearValue(Viewport3D.ChildrenProperty));
        viewport.CoerceValue(Viewport3D.ChildrenProperty);
        var identities = ReferenceEquals(viewport.GetValue(Viewport3D.ChildrenProperty), children) &&
            ReferenceEquals(viewport.ReadLocalValue(Viewport3D.ChildrenProperty), children);
        var retainedChild = ReferenceEquals(children[0], child) && children.Count == 1;
        await Assert.That(rejectedSet && rejectedCurrent && rejectedClear).IsTrue();
        await Assert.That(identities && retainedChild).IsTrue();
    }

    /// <summary>Checks markup children use the actual scene tree and changes invalidate the arranged control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupChildAdditionOwnsTheVisualAndInvalidatesTheScene()
    {
        const int Extent = 120;
        var viewport = new Viewport3D();
        var invalidations = 0;
        viewport.Invalidated += (_, _) => invalidations++;
        var child = new ModelVisual3D();
        ((IAddChild)viewport).AddChild(child);
        viewport.Measure(new(Extent, Extent));
        viewport.Arrange(new(0, 0, Extent, Extent));
        var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(viewport, 0);
        var collection = (Visual3DCollection)viewport.GetValue(Viewport3D.ChildrenProperty)!;
        var identity = ReferenceEquals(collection[0], child) && ReferenceEquals(VisualTreeHelper.GetParent(child), bridge);
        var rectangle = bridge.Viewport;
        var desired = viewport.DesiredSize;
        await Assert.That(identity && invalidations > 0).IsTrue();
        await Assert.That(rectangle).IsEqualTo(new(0, 0, Extent, Extent));
        await Assert.That(desired).IsEqualTo(new(0, 0));
    }

    /// <summary>Checks invalid objects and already owned visuals fail before changing either parent's collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidMarkupChildrenPreserveTheExistingParents()
    {
        var first = new Viewport3D();
        var second = new Viewport3D();
        var child = new ModelVisual3D();
        ((IAddChild)first).AddChild(child);
        var rejectedParent = Throws<InvalidOperationException>(() => ((IAddChild)second).AddChild(child));
        var rejectedElement = Throws<ArgumentException>(() => ((IAddChild)second).AddChild(new Button()));
        var rejectedModel = Throws<ArgumentException>(() => ((IAddChild)second).AddChild(new GeometryModel3D()));
        var rejectedNull = Throws<ArgumentNullException>(() => ((IAddChild)second).AddChild(null!));
        var parent = VisualTreeHelper.GetChild(first, 0);
        var preserved = ReferenceEquals(VisualTreeHelper.GetParent(child), parent) && first.Children.Count == 1 && second.Children.Count == 0;
        await Assert.That(rejectedParent && rejectedElement && rejectedModel && rejectedNull).IsTrue();
        await Assert.That(preserved).IsTrue();
    }

    /// <summary>Checks whitespace nodes are ignored and text or null fails without altering the scene.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MarkupTextAcceptsOnlyWhitespaceNodes()
    {
        var viewport = new Viewport3D();
        var markup = (IAddChild)viewport;
        markup.AddText(string.Empty);
        markup.AddText(" \t\r\n");
        var rejectedText = Throws<ArgumentException>(() => markup.AddText(" scene "));
        var rejectedNull = Throws<ArgumentNullException>(() => markup.AddText(null!));
        var count = viewport.Children.Count;
        await Assert.That(rejectedText && rejectedNull).IsTrue();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Checks all supported child reads and markup commands still enforce owner-thread access.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadChildReadsAndMarkupCommandsAreRejected()
    {
        const int ExpectedRejections = 6;
        var viewport = new Viewport3D();
        var children = viewport.Children;
        var rejected = ForeignReadRejections(viewport, children);
        var count = children.Count;
        await Assert.That(rejected).IsEqualTo(ExpectedRejections);
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Checks a foreign-owned visual is rejected before its parent or the destination tree is changed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignOwnedChildIsRejectedBeforeParentMutation()
    {
        var viewport = new Viewport3D();
        var observation = ForeignChildRejection(viewport);
        var count = viewport.Children.Count;
        await Assert.That(observation.Rejected && observation.Unparented).IsTrue();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Checks local value installation precedes attachment callbacks and preserves initialized subclass fields.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorCallbacksObserveCoherentChildrenAndInitializedFields()
    {
        var viewport = new ObservedViewport();
        var attached = viewport.CoherentDuringAttach;
        var propertyChanged = viewport.CoherentDuringPropertyChange;
        var initializedField = viewport.MarkerDuringAttach is not null && ReferenceEquals(viewport.MarkerDuringAttach, viewport.Marker);
        await Assert.That(attached && propertyChanged && initializedField).IsTrue();
    }

    /// <summary>Checks genuine model cloning neither aliases child collections nor reparents an existing visual.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClonedSceneResourcesRemainIndependentOfChildCollectionOwnership()
    {
        const int ClonedPositionCount = 2;
        var mesh = new MeshGeometry3D { Positions = new Point3DCollection { new Point3D(0, 0, 0) } };
        var model = new GeometryModel3D(mesh, new DiffuseMaterial(Brushes.Red));
        model.Freeze();
        var clone = model.Clone();
        ((MeshGeometry3D)clone.Geometry).Positions.Add(new(1, 0, 0));
        var first = new Viewport3D();
        var second = new Viewport3D();
        var originalChild = new ModelVisual3D { Content = model };
        var clonedChild = new ModelVisual3D { Content = clone };
        ((IAddChild)first).AddChild(originalChild);
        ((IAddChild)second).AddChild(clonedChild);
        var distinctCollections = !ReferenceEquals(first.Children, second.Children);
        var originalParent = ReferenceEquals(VisualTreeHelper.GetParent(originalChild), VisualTreeHelper.GetChild(first, 0));
        var clonedParent = ReferenceEquals(VisualTreeHelper.GetParent(clonedChild), VisualTreeHelper.GetChild(second, 0));
        var originalPositions = mesh.Positions.Count;
        var clonedPositions = ((MeshGeometry3D)clone.Geometry).Positions.Count;
        await Assert.That(distinctCollections && originalParent && clonedParent).IsTrue();
        await Assert.That(originalPositions).IsEqualTo(1);
        await Assert.That(clonedPositions).IsEqualTo(ClonedPositionCount);
    }

    /// <summary>Returns whether the exact expected exception is thrown by the actual operation.</summary>
    /// <typeparam name="TException">The expected failure type.</typeparam>
    /// <param name="action">The actual operation to invoke.</param>
    /// <returns>Whether the expected failure was observed.</returns>
    private static bool Throws<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    /// <summary>Runs actual dependency reads and markup commands on a dedicated foreign thread.</summary>
    /// <param name="viewport">The original owner-thread control.</param>
    /// <param name="children">Its actual retained child collection.</param>
    /// <returns>The number of genuine affinity failures.</returns>
    private static int ForeignReadRejections(Viewport3D viewport, Visual3DCollection children)
    {
        var rejected = 0;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Action[] operations =
                [
                    () => _ = viewport.Children,
                    () => _ = viewport.GetValue(Viewport3D.ChildrenProperty),
                    () => _ = viewport.ReadLocalValue(Viewport3D.ChildrenProperty),
                    () => _ = children.Count,
                    () => ((IAddChild)viewport).AddChild(new ModelVisual3D()),
                    () => ((IAddChild)viewport).AddText(" \t"),
                ];
                foreach (var operation in operations)
                {
                    if (Throws<InvalidOperationException>(operation))
                    {
                        rejected++;
                    }
                }
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        thread.Start();
        Join(thread);
        if (failure is not null)
        {
            throw new InvalidOperationException("The foreign ownership probe failed unexpectedly.", failure);
        }

        return rejected;
    }

    /// <summary>Coordinates one foreign visual's owner so its parent can be inspected after rejected attachment.</summary>
    /// <param name="viewport">The attempted destination control.</param>
    /// <returns>The actual rejection and foreign-owner parent observation.</returns>
    private static (bool Rejected, bool Unparented) ForeignChildRejection(Viewport3D viewport)
    {
        using var ready = new ManualResetEventSlim();
        using var attempted = new ManualResetEventSlim();
        ModelVisual3D? child = null;
        var unparented = false;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                child = new();
                ready.Set();
                Wait(attempted);
                unparented = VisualTreeHelper.GetParent(child) is null;
            }
            catch (Exception error)
            {
                failure = error;
                ready.Set();
            }
        });
        thread.Start();
        bool rejected;
        try
        {
            Wait(ready);
            ArgumentNullException.ThrowIfNull(child);
            var requestedChild = child;
            rejected = Throws<InvalidOperationException>(() => ((IAddChild)viewport).AddChild(requestedChild));
        }
        finally
        {
            attempted.Set();
            Join(thread);
        }

        if (failure is not null)
        {
            throw new InvalidOperationException("The foreign visual probe failed unexpectedly.", failure);
        }

        return (rejected, unparented);
    }

    /// <summary>Waits for an actual dedicated ownership-test thread with a bounded timeout.</summary>
    /// <param name="thread">The running test thread.</param>
    private static void Join(Thread thread)
    {
        if (thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("The ownership test thread did not complete.");
    }

    /// <summary>Waits for the actual synchronization signal with a bounded timeout.</summary>
    /// <param name="signal">The signal established by the ownership test.</param>
    private static void Wait(ManualResetEventSlim signal)
    {
        if (signal.Wait(TimeSpan.FromSeconds(ThreadTimeoutSeconds)))
        {
            return;
        }

        throw new TimeoutException("The ownership test signal did not arrive.");
    }

    /// <summary>Observes the real base-constructor callbacks through a subclass's initialized field.</summary>
    private sealed class ObservedViewport : Viewport3D
    {
        /// <summary>The independently initialized subclass sentinel.</summary>
        private readonly object _marker = new();

        /// <summary>Gets the initialized subclass field.</summary>
        public object Marker => _marker;

        /// <summary>Gets the field identity observed while the bridge was attached.</summary>
        public object? MarkerDuringAttach { get; private set; }

        /// <summary>Gets whether attachment observed the actual local bridge collection.</summary>
        public bool CoherentDuringAttach { get; private set; }

        /// <summary>Gets whether the child property callback observed its installed local value.</summary>
        public bool CoherentDuringPropertyChange { get; private set; }

        /// <inheritdoc/>
        protected override void OnVisualChildrenChanged()
        {
            var bridge = (Viewport3DVisual)VisualTreeHelper.GetChild(this, 0);
            MarkerDuringAttach = _marker;
            CoherentDuringAttach = ReferenceEquals(Children, bridge.Children) &&
                ReferenceEquals(ReadLocalValue(ChildrenProperty), Children) &&
                ReferenceEquals(VisualTreeHelper.GetParent(bridge), this);
            base.OnVisualChildrenChanged();
        }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
        {
            if (ReferenceEquals(args.Property, ChildrenProperty))
            {
                CoherentDuringPropertyChange = ReferenceEquals(GetValue(ChildrenProperty), Children) &&
                    ReferenceEquals(ReadLocalValue(ChildrenProperty), Children);
            }

            base.OnPropertyChanged(args);
        }
    }
}
