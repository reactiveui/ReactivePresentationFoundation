// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Retains native range boundaries and callback-visible partial removals.</summary>
[NotInParallel]
public sealed class UIElementCollectionRangeTests
{
    /// <summary>The initial native range cohort size.</summary>
    private const int InitialCount = 3;

    /// <summary>The range shared by the callback controls.</summary>
    private const int RemovalCount = 2;

    /// <summary>The finite foreign-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Native ranges clamp positive counts and ignore nonpositive or past-end requests.</summary>
    /// <param name="index">The requested start.</param>
    /// <param name="count">The requested count.</param>
    /// <param name="remaining">The native final count.</param>
    /// <param name="invalidIndex">Whether native rejects the negative start.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-1, 0, 3, false)]
    [Arguments(-1, 1, 3, true)]
    [Arguments(0, -1, 3, false)]
    [Arguments(4, 0, 3, false)]
    [Arguments(4, 1, 3, false)]
    [Arguments(3, 0, 3, false)]
    [Arguments(3, 1, 3, false)]
    [Arguments(2, 20, 2, false)]
    [Arguments(1, int.MaxValue, 1, false)]
    [Arguments(0, 0, 3, false)]
    [Arguments(1, 1, 2, false)]
    public async Task BoundariesMatchNative(int index, int count, int remaining, bool invalidIndex)
    {
        var owner = new StackPanel();
        for (var offset = 0; offset < InitialCount; offset++)
        {
            _ = owner.Children.Add(new Border());
        }

        var error = Capture(() => owner.Children.RemoveRange(index, count));
        await Assert.That(invalidIndex ? error is ArgumentOutOfRangeException { ParamName: "index" } : error is null).IsTrue();
        await Assert.That(owner.Children.Count).IsEqualTo(remaining);
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(remaining);
    }

    /// <summary>Visual callbacks see empty slots before compaction and logical withdrawal.</summary>
    /// <param name="append">Whether the first callback appends a child.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CallbacksAndReentrantAppendMatchNative(bool append)
    {
        var owner = new StackPanel();
        var first = new ObservedChild();
        var second = new ObservedChild();
        var retained = new Border();
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        _ = owner.Children.Add(retained);
        List<string> observations = [];
        first.Removed = () =>
        {
            observations.Add($"{owner.Children.Count}:{ReferenceEquals(first.Parent, owner)}:{first.VisualParent is null}:{owner.Children[0] is null}:{owner.Children.Contains(first)}");
            if (!append)
            {
                return;
            }

            _ = owner.Children.Add(new Border());
        };
        second.Removed = () =>
        {
            var slotsMatch = owner.Children[0] is null && owner.Children[1] is null && ReferenceEquals(owner.Children[RemovalCount], retained);
            observations.Add($"{owner.Children.Count}:{ReferenceEquals(second.Parent, owner)}:{second.VisualParent is null}:{slotsMatch}:{owner.Children.Contains(second)}");
        };
        owner.Children.RemoveRange(0, RemovalCount);
        await Assert.That(string.Join(";", observations)).IsEqualTo(append ? "3:True:True:True:False;4:True:True:True:False" : "3:True:True:True:False;3:True:True:True:False");
        await Assert.That(owner.Children.Count).IsEqualTo(append ? RemovalCount : 1);
        await Assert.That(ReferenceEquals(owner.Children[0], retained)).IsTrue();
        await Assert.That(first.Parent is null && second.Parent is null).IsTrue();
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(owner.Children.Count);
    }

    /// <summary>A native callback exception leaves a null slot and retains logical ownership.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingCallbackRetainsNativePartialStateAndAllowsAppend()
    {
        var owner = new StackPanel();
        var first = new ObservedChild();
        var second = new ObservedChild();
        _ = owner.Children.Add(first);
        _ = owner.Children.Add(second);
        _ = owner.Children.Add(new Border());
        var original = new InvalidOperationException("range failure");
        var secondNotified = false;
        second.Removed = () => secondNotified = true;
        first.Removed = () => throw original;
        var error = Capture(() => owner.Children.RemoveRange(0, RemovalCount));
        var retainedPartial = owner.Children.Count == InitialCount && owner.Children[0] is null &&
            ReferenceEquals(first.Parent, owner) && first.VisualParent is null && ReferenceEquals(second.VisualParent, owner);
        var appended = new Border();
        var index = owner.Children.Add(appended);
        await Assert.That(ReferenceEquals(error, original)).IsTrue();
        await Assert.That(retainedPartial).IsTrue();
        await Assert.That(secondNotified).IsFalse();
        await Assert.That(index).IsEqualTo(InitialCount);
        await Assert.That(ReferenceEquals(owner.VisualChildren[^1], appended)).IsTrue();
        await Assert.That(owner.VisualChildren.Count).IsEqualTo(InitialCount);
    }

    /// <summary>The native method is declared public, virtual and void with canonical parameter names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DeclaredShapeMatchesNative()
    {
        var method = typeof(UIElementCollection).GetMethod(nameof(UIElementCollection.RemoveRange), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)!;
        await Assert.That(method is { IsVirtual: true, IsFinal: false } && method.ReturnType == typeof(void)).IsTrue();
        var parameters = method.GetParameters();
        await Assert.That(parameters[0].Name).IsEqualTo("index");
        await Assert.That(parameters[1].Name).IsEqualTo("count");
    }

    /// <summary>Even a no-op range verifies dispatcher access first.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignNoOpStillRejectsAccess()
    {
        var children = new StackPanel().Children;
        Exception? error = null;
        var thread = new Thread(() => error = Capture(() => children.RemoveRange(-1, 0))) { IsBackground = true };
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(TimeoutSeconds))).IsTrue();
        await Assert.That(error is InvalidOperationException).IsTrue();
    }

    /// <summary>Captures the original application failure.</summary>
    /// <param name="action">The actual operation.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Observes actual physical removal before logical withdrawal.</summary>
    private sealed class ObservedChild : Border
    {
        /// <summary>Gets or sets the application callback.</summary>
        internal Action? Removed { get; set; }

        /// <inheritdoc/>
        protected override void OnVisualParentChanged(DependencyObject? oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            if (VisualParent is not null)
            {
                return;
            }

            Removed?.Invoke();
        }
    }
}
