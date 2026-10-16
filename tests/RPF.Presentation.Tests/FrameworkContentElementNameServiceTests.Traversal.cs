// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises actual public methods against finite adversarial and stable ancestry graphs.</summary>
public sealed partial class FrameworkContentElementNameServiceTests
{
    /// <summary>The stable depth exceeds the finite adversarial sentinel without imposing a product depth cap.</summary>
    private const int StableDepth = 256;

    /// <summary>The admitted rotating graph initially contains Run and three Spans.</summary>
    private const int RotationBudget = 4;

    /// <summary>Only three Span getters may run before the initial four-object budget is exhausted.</summary>
    private const int RotationSpanReads = 3;

    /// <summary>The RPF budget error distinguishes explicit exhaustion from a no-scope mutation failure.</summary>
    private const string BudgetErrorText = "traversal budget";

    /// <summary>Rotating acyclic parent chains terminate for all three public calls before the finite sentinel.</summary>
    /// <param name="operation">The public name service to invoke.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(FindOperation)]
    [Arguments(RegisterOperation)]
    [Arguments(UnregisterOperation)]
    public async Task RotatingAncestryThrowsExplicitBudgetErrorBeforeSentinel(int operation)
    {
        var scene = new RotationScene();
        var failure = Capture(() => InvokeNameOperation(scene.Receiver, operation));
        var stable = true;
        foreach (var read in scene.Reads)
        {
            stable &= read.Stable;
        }

        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(ReferenceEquals(failure, scene.Sentinel)).IsFalse();
        await Assert.That(failure?.Message.Contains(BudgetErrorText, StringComparison.Ordinal) == true).IsTrue();
        await Assert.That(scene.ScopeQueries).IsEqualTo(RotationBudget);
        await Assert.That(scene.Reads.Count).IsEqualTo(RotationSpanReads);
        await Assert.That(scene.Order.ToString()).IsEqualTo("ABC");
        await Assert.That(stable).IsTrue();
    }

    /// <summary>Stable content ancestry is not truncated at a small arbitrary maximum depth.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeepStableAncestryReachesItsActualRootScope()
    {
        var root = new Span();
        var current = root;
        for (var depth = 1; depth < StableDepth; depth++)
        {
            var next = new Span();
            current.Inlines.Add(next);
            current = next;
        }

        var target = new Run();
        current.Inlines.Add(target);
        var scope = new NameScope();
        var expected = new object();
        scope.RegisterName(ValueName, expected);
        NameScope.SetNameScope(root, scope);
        var found = target.FindName(ValueName);
        target.UnregisterName(ValueName);
        var removed = scope.FindName(ValueName);
        await Assert.That(ReferenceEquals(found, expected)).IsTrue();
        await Assert.That(removed).IsNull();
    }

    /// <summary>A newly inserted scope reached within the original budget is authoritative.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrowthWithScopeInsideBudgetUsesThatObservedScope()
    {
        var target = new Run();
        var current = new HookSpan();
        var parent = new Span();
        var root = new Span();
        current.Inlines.Add(target);
        parent.Inlines.Add(current);
        root.Inlines.Add(parent);
        var inserted = new Span();
        var scope = new NameScope();
        var expected = new object();
        scope.RegisterName(ValueName, expected);
        NameScope.SetNameScope(inserted, scope);
        var calls = 0;
        current.ScopeRead = () =>
        {
            current.ScopeRead = null;
            calls++;
            _ = parent.Inlines.Remove(current);
            inserted.Inlines.Add(current);
            parent.Inlines.Add(inserted);
        };
        var found = target.FindName(ValueName);
        var insertedParent = ReferenceEquals(current.Parent, inserted);
        await Assert.That(ReferenceEquals(found, expected)).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(insertedParent).IsTrue();
    }

    /// <summary>Growth beyond the initial budget explicitly fails, while a later call can use its new budget.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GrowthBeyondBudgetThrowsRatherThanReturningMissOrRetrying()
    {
        var target = new Run();
        var current = new HookSpan();
        current.Inlines.Add(target);
        var inserted = new Span();
        var root = new Span();
        var scope = new NameScope();
        var expected = new object();
        scope.RegisterName(ValueName, expected);
        NameScope.SetNameScope(root, scope);
        var calls = 0;
        current.ScopeRead = () =>
        {
            current.ScopeRead = null;
            calls++;
            inserted.Inlines.Add(current);
            root.Inlines.Add(inserted);
        };
        var failure = Capture(() => target.FindName(ValueName));
        var later = target.FindName(ValueName);
        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(failure?.Message.Contains(BudgetErrorText, StringComparison.Ordinal) == true).IsTrue();
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(later, expected)).IsTrue();
    }

    /// <summary>A shortened route ends without consulting a stale initial root.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortenedChainDoesNotFallBackToOldRoot()
    {
        var target = new Run();
        var current = new HookSpan();
        var parent = new Span();
        var root = new Span();
        current.Inlines.Add(target);
        parent.Inlines.Add(current);
        root.Inlines.Add(parent);
        var scope = new NameScope();
        scope.RegisterName(ValueName, new());
        NameScope.SetNameScope(root, scope);
        current.ScopeRead = () =>
        {
            current.ScopeRead = null;
            _ = parent.Inlines.Remove(current);
        };
        var found = target.FindName(ValueName);
        var detached = current.Parent is null;
        await Assert.That(found).IsNull();
        await Assert.That(detached).IsTrue();
    }

    /// <summary>Removal of the initial root scope is observed as a miss during the finite walk.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DescopeDuringGetterReturnsObservedMiss()
    {
        var target = new Run();
        var current = new HookSpan();
        var root = new Span();
        current.Inlines.Add(target);
        root.Inlines.Add(current);
        var scope = new NameScope();
        scope.RegisterName(ValueName, new());
        NameScope.SetNameScope(root, scope);
        current.ScopeRead = () =>
        {
            current.ScopeRead = null;
            NameScope.SetNameScope(root, null);
        };
        var found = target.FindName(ValueName);
        await Assert.That(found).IsNull();
    }

    /// <summary>A getter failure at the last budgeted object retains its identity instead of becoming exhaustion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterFailureAtBudgetBoundaryPreservesOriginalError()
    {
        var target = new Run();
        var current = new HookSpan();
        current.Inlines.Add(target);
        var expected = new InvalidOperationException("Original scope getter error.");
        current.ScopeRead = () => throw expected;
        var failure = Capture(() => target.FindName(ValueName));
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
    }

    /// <summary>The first nonnull effective scope returned by a reentrant getter is used once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstObservedScopeAfterGetterReplacementIsUsed()
    {
        var target = new Run();
        var current = new HookSpan();
        current.Inlines.Add(target);
        var oldScope = new NameScope();
        var nextScope = new NameScope();
        var oldValue = new object();
        var nextValue = new object();
        oldScope.RegisterName(ValueName, oldValue);
        nextScope.RegisterName(ValueName, nextValue);
        NameScope.SetNameScope(current, oldScope);
        current.ScopeRead = () =>
        {
            current.ScopeRead = null;
            NameScope.SetNameScope(current, nextScope);
        };
        var found = target.FindName(ValueName);
        var oldUnchanged = oldScope.FindName(ValueName);
        await Assert.That(ReferenceEquals(found, nextValue)).IsTrue();
        await Assert.That(ReferenceEquals(oldUnchanged, oldValue)).IsTrue();
    }
}
