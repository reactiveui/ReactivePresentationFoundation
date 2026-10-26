// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks integer Add contracts against actual retained ownership and callbacks.</summary>
[NotInParallel]
public sealed class UIElementCollectionAddTests
{
    /// <summary>The finite foreign operation completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Checks the declared callable shape and preserves native untyped collection entry points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredAddReturnsIndicesAndPreservesUntypedEntryPoints()
    {
        var panel = new StackPanel();
        var first = new Border();
        var second = new Border();
        var firstIndex = panel.Children.Add(first);
        var secondIndex = panel.Children.Add(second);
        panel.Children.RemoveAt(0);
        var third = new Border();
        var thirdIndex = panel.Children.Add(third);
        var generic = new Border();
        _ = ((IList)panel.Children).Add(generic);
        var inherited = new Border();
        ((IList)panel.Children).Insert(panel.Children.Count, inherited);
        var coherent = panel.Children.Count == 4 && panel.VisualChildren.Count == 4 && first.VisualParent is null &&
            ReferenceEquals(panel.Children[0], second) && ReferenceEquals(panel.Children[1], third) &&
            ReferenceEquals(panel.Children[2], generic) && ReferenceEquals(panel.Children[3], inherited) &&
            ReferenceEquals(generic.VisualParent, panel) && ReferenceEquals(inherited.VisualParent, panel);
        var shape = HasAddContract();
        panel.Children.Clear();
        await Assert.That(firstIndex).IsEqualTo(0);
        await Assert.That(secondIndex).IsEqualTo(1);
        await Assert.That(thirdIndex).IsEqualTo(1);
        await Assert.That(coherent).IsTrue();
        await Assert.That(shape).IsTrue();
    }

    /// <summary>Returns the insertion index even when initialization appends another child before Add returns.</summary>
    /// <param name="untyped">Whether insertion enters through nongeneric IList.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantInsertionReturnsItsOwnCommittedIndex(bool untyped)
    {
        var panel = new StackPanel();
        var child = new Border();
        var sibling = new Border();
        var coherentDuringCallback = false;
        var nestedIndex = -1;
        child.Initialized += (_, _) =>
        {
            coherentDuringCallback = panel.Children.Count == 0 && panel.VisualChildren.Count == 0 && ReferenceEquals(child.Parent, panel) && child.VisualParent is null;
            nestedIndex = panel.Children.Add(sibling);
        };
        var index = Add(panel.Children, child, untyped);
        var coherent = panel.Children.Count == 2 && panel.VisualChildren.Count == 2 && ReferenceEquals(panel.Children[0], sibling) &&
            ReferenceEquals(panel.Children[1], child) && ReferenceEquals(child.VisualParent, panel) && ReferenceEquals(sibling.VisualParent, panel);
        panel.Children.Clear();
        await Assert.That(index).IsEqualTo(1);
        await Assert.That(nestedIndex).IsEqualTo(0);
        await Assert.That(coherentDuringCallback).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Native pre-visual initialization rejects RemoveAt before an attempted reparent can execute.</summary>
    /// <param name="untyped">Whether insertion enters through nongeneric IList.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitializedRemoveAtRejectsBeforeVisualInsertion(bool untyped)
    {
        var first = new StackPanel();
        var second = new StackPanel();
        var child = new Border();
        child.Initialized += (_, _) =>
        {
            first.Children.RemoveAt(0);
            _ = second.Children.Add(child);
        };
        var error = CaptureFailure(() => Add(first.Children, child, untyped));
        var coherent = first.Children.Count == 0 && first.VisualChildren.Count == 0 && second.Children.Count == 0 &&
            second.VisualChildren.Count == 0 && child.VisualParent is null && ReferenceEquals(child.Parent, first) && child.IsInitialized;
        await Assert.That(error is ArgumentOutOfRangeException { ParamName: "index" }).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Native initialization failure retains logical ownership without a visual slot and allows subsequent insertion.</summary>
    /// <param name="untyped">Whether insertion enters through nongeneric IList.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingInitializationRetainsLogicalMembershipAndOriginalError(bool untyped)
    {
        var panel = new StackPanel();
        var child = new Border();
        var original = new InvalidOperationException("The real child initialization failed.");
        child.Initialized += (_, _) => throw original;
        var error = CaptureFailure(() => Add(panel.Children, child, untyped));
        var coherent = panel.Children.Count == 0 && panel.VisualChildren.Count == 0 && ReferenceEquals(child.Parent, panel) &&
            child.VisualParent is null && child.IsInitialized;
        var nextIndex = Add(panel.Children, new Border(), untyped);
        panel.Children.Clear();
        await Assert.That(ReferenceEquals(error, original)).IsTrue();
        await Assert.That(coherent).IsTrue();
        await Assert.That(nextIndex).IsEqualTo(0);
    }

    /// <summary>Rejects invalid additions before either retained structure changes.</summary>
    /// <param name="untyped">Whether insertion enters through nongeneric IList.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidAdditionsLeaveRetainedOwnershipUnchanged(bool untyped)
    {
        var owner = new StackPanel();
        var target = new StackPanel();
        var owned = new Border();
        _ = owner.Children.Add(owned);
        var nullError = CaptureFailure(() => Add(target.Children, null!, untyped));
        var ownedError = CaptureFailure(() => Add(target.Children, owned, untyped));
        var cycleError = CaptureFailure(() => Add(target.Children, target, untyped));
        var wrongTypeError = CaptureFailure(() => ((IList)target.Children).Add(new()));
        var coherent = target.Children.Count == 0 && target.VisualChildren.Count == 0 && owner.Children.Count == 1 &&
            owner.VisualChildren.Count == 1 && ReferenceEquals(owned.VisualParent, owner);
        owner.Children.Clear();
        await Assert.That(nullError?.GetType()).IsEqualTo(untyped ? typeof(ArgumentException) : typeof(ArgumentNullException));
        await Assert.That(ownedError is InvalidOperationException).IsTrue();
        await Assert.That(cycleError is InvalidOperationException).IsTrue();
        await Assert.That(wrongTypeError is ArgumentException).IsTrue();
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Rejects foreign collection and foreign child ownership before initialization or membership changes.</summary>
    /// <param name="untyped">Whether insertion enters through nongeneric IList.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ForeignAccessAndForeignChildCannotMutateTheOwner(bool untyped)
    {
        var panel = new StackPanel();
        var collection = panel.Children;
        var ownerChild = new Border();
        Border? foreignChild = null;
        Exception? foreignError = null;
        var callbacks = 0;
        ownerChild.Initialized += (_, _) => callbacks++;
        var thread = new Thread(() =>
        {
            foreignChild = new();
            foreignError = CaptureFailure(() => Add(collection, ownerChild, untyped));
        }) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The rejected collection Add did not complete.");
        }

        var childError = CaptureFailure(() => Add(collection, foreignChild!, untyped));
        var wrongTypeForeignError = CaptureFailureOnForeignThread(() => ((IList)collection).Add(new()));
        var coherent = collection.Count == 0 && panel.VisualChildren.Count == 0 && ownerChild.VisualParent is null && callbacks == 0;
        await Assert.That(foreignError is InvalidOperationException).IsTrue();
        await Assert.That(childError is InvalidOperationException).IsTrue();
        await Assert.That(wrongTypeForeignError?.GetType()).IsEqualTo(typeof(ArgumentException));
        await Assert.That(coherent).IsTrue();
    }

    /// <summary>Invokes only the actual selected public collection interface.</summary>
    /// <param name="collection">The panel collection.</param>
    /// <param name="child">The proposed child.</param>
    /// <param name="untyped">Whether insertion enters through IList.</param>
    /// <returns>The observed return value.</returns>
    private static int Add(UIElementCollection collection, UIElement child, bool untyped) => untyped ? ((IList)collection).Add(child) : collection.Add(child);

    /// <summary>Checks the actual declared shape rather than relying on inherited generic methods.</summary>
    /// <returns>Whether the callable integer-returning virtual declaration has the expected shape.</returns>
    private static bool HasAddContract()
    {
        var method = typeof(UIElementCollection).GetMethod(nameof(UIElementCollection.Add), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly, [typeof(UIElement)]);
        return method is { IsVirtual: true, IsFinal: false, ReturnType: { } returns } && returns == typeof(int) && !typeof(UIElementCollection).IsSealed;
    }

    /// <summary>Captures an actual thrown exception without changing state.</summary>
    /// <param name="operation">The actual call.</param>
    /// <returns>The original exception or null.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Waits a finite time for an actual foreign-thread rejection.</summary>
    /// <param name="operation">The actual foreign call.</param>
    /// <returns>The observed exception.</returns>
    private static Exception? CaptureFailureOnForeignThread(Action operation)
    {
        Exception? error = null;
        var thread = new Thread(() => error = CaptureFailure(operation)) { IsBackground = true };
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(TimeoutSeconds)))
        {
            throw new TimeoutException("The rejected untyped collection Add did not complete.");
        }

        return error;
    }
}
