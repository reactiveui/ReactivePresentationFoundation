// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Windows;
using Operations = System.Windows.ContentOperations;

namespace RPF.Validation.ContentOperations.Focused;

/// <summary>Checks the nonvisual parent association and its ownership boundaries.</summary>
[NotInParallel]
public sealed class Contracts
{
    /// <summary>The canonical reference parameter name.</summary>
    private const string ReferenceParameter = "reference";

    /// <summary>Bounds isolated thread observations.</summary>
    private static readonly TimeSpan ThreadBound = TimeSpan.FromSeconds(10);

    /// <summary>Checks independent exact parent identity, replacement and detach.</summary>
    [Test]
    public void AssociationTracksIdentityReplacementAndDetach()
    {
        var child = new ContentElement();
        var sibling = new ContentElement();
        var first = new DependencyObject();
        var second = new ContentElement();
        Require(Operations.GetParent(child) is null);
        Operations.SetParent(child, first);
        Require(ReferenceEquals(Operations.GetParent(child), first));
        Require(Operations.GetParent(sibling) is null);
        Operations.SetParent(sibling, first);
        Operations.SetParent(child, first);
        Operations.SetParent(child, second);
        Require(ReferenceEquals(Operations.GetParent(child), second));
        Require(ReferenceEquals(Operations.GetParent(sibling), first));
        Operations.SetParent(child, null);
        Operations.SetParent(child, null);
        Require(Operations.GetParent(child) is null);
        Require(ReferenceEquals(Operations.GetParent(sibling), first));
    }

    /// <summary>Checks null argument names before dereferencing the reference.</summary>
    [Test]
    public void NullReferenceIsRejected()
    {
        RequireNullArgument(static () => Operations.GetParent(null), ReferenceParameter);
        RequireNullArgument(static () => Operations.SetParent(null, null), ReferenceParameter);
        RequireNullArgument(static () => Operations.SetParent(null, new()), ReferenceParameter);
    }

    /// <summary>Checks owner access and verifies rejected writes retain the previous identity.</summary>
    [Test]
    public void ForeignReferenceAccessFailsWithoutMutation()
    {
        var child = new ContentElement();
        var original = new DependencyObject();
        Operations.SetParent(child, original);
        OnThread(() =>
        {
            RequireAccessFailure(() => Operations.GetParent(child));
            RequireAccessFailure(() => Operations.SetParent(child, new()));
            RequireAccessFailure(() => Operations.SetParent(child, null));
            RequireNullArgument(static () => Operations.GetParent(null), ReferenceParameter);
        });
        Require(ReferenceEquals(Operations.GetParent(child), original));
    }

    /// <summary>Checks the deliberately unconstrained association policy without traversal.</summary>
    [Test]
    public void AssociationAcceptsArbitraryParentIdentity()
    {
        var child = new ContentElement();
        DependencyObject? foreign = null;
        OnThread(() => foreign = new());
        Operations.SetParent(child, foreign);
        Require(ReferenceEquals(Operations.GetParent(child), foreign));
        Operations.SetParent(child, child);
        Require(ReferenceEquals(Operations.GetParent(child), child));
        var second = new ContentElement();
        Operations.SetParent(child, second);
        Operations.SetParent(second, child);
        Require(ReferenceEquals(Operations.GetParent(child), second));
        Require(ReferenceEquals(Operations.GetParent(second), child));
        Operations.SetParent(child, null);
        Operations.SetParent(second, null);
    }

    /// <summary>Checks that a live child retains its parent and replacement/detach release old parents.</summary>
    [Test]
    public void LiveChildRetainsOnlyItsCurrentParent()
    {
        var child = new ContentElement();
        var first = AttachFreshParent(child);
        Collect();
        Require(first.IsAlive);
        var second = AttachFreshParent(child);
        Collect();
        Require(!first.IsAlive && second.IsAlive);
        Operations.SetParent(child, null);
        Collect();
        Require(!second.IsAlive);
        GC.KeepAlive(child);
    }

    /// <summary>Checks that dead children and association cycles are not statically rooted.</summary>
    [Test]
    public void ParentDoesNotRetainChildAndCyclesCanCollect()
    {
        var parent = new DependencyObject();
        var child = AttachFreshChild(parent);
        var cycle = CreateCycle();
        Collect();
        Require(!child.IsAlive && !cycle.First.IsAlive && !cycle.Second.IsAlive);
        GC.KeepAlive(parent);
    }

    /// <summary>Creates an association without retaining an extra parent local.</summary>
    /// <param name="child">The retained child.</param>
    /// <returns>The parent weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachFreshParent(ContentElement child)
    {
        var parent = new DependencyObject();
        Operations.SetParent(child, parent);
        return new(parent);
    }

    /// <summary>Creates a child with only a weak observation remaining.</summary>
    /// <param name="parent">The retained parent.</param>
    /// <returns>The child weak reference.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AttachFreshChild(DependencyObject parent)
    {
        var child = new ContentElement();
        Operations.SetParent(child, parent);
        return new(child);
    }

    /// <summary>Creates an otherwise unreachable content association cycle.</summary>
    /// <returns>Weak observations of the two elements.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference First, WeakReference Second) CreateCycle()
    {
        var first = new ContentElement();
        var second = new ContentElement();
        Operations.SetParent(first, second);
        Operations.SetParent(second, first);
        return (new WeakReference(first), new WeakReference(second));
    }

    /// <summary>Forces collection for the lifetime contract checks.</summary>
    [SuppressMessage("Performance", "PSH1021", Justification = "These lifetime tests must observe unreachable parent and child collection.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Runs an action on a bounded independent thread.</summary>
    /// <param name="action">The observation.</param>
    private static void OnThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Require(thread.Join(ThreadBound));
        if (failure is null)
        {
            return;
        }

        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Checks the canonical null argument name.</summary>
    /// <param name="action">The rejected call.</param>
    /// <param name="name">The expected argument.</param>
    private static void RequireNullArgument(Action action, string name)
    {
        try
        {
            action();
        }
        catch (ArgumentNullException error)
        {
            Require(error.ParamName == name);
            return;
        }

        throw new InvalidOperationException("Expected null reference rejection.");
    }

    /// <summary>Checks reference dispatcher ownership rejection.</summary>
    /// <param name="action">The rejected call.</param>
    private static void RequireAccessFailure(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Expected reference thread rejection.");
    }

    /// <summary>Checks a contract observation.</summary>
    /// <param name="condition">The expected condition.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Content parent contract failed.");
    }
}
