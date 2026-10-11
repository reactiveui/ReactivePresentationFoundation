// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies captured custom-scope authority across callbacks and physical threads.</summary>
public sealed partial class FrameworkContentElementNameServiceTests
{
    /// <summary>A reparenting scope callback is invoked once while nested and later reads resolve the new owner.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FindCallbackKeepsOneCapturedResultAcrossReparenting()
    {
        var target = new Paragraph();
        var first = new ContentControl { Content = target };
        var second = new ContentControl();
        var originalValue = new object();
        var nextValue = new object();
        var next = new NameScope();
        next.RegisterName(ValueName, nextValue);
        NameScope.SetNameScope(second, next);
        var calls = 0;
        object? nested = null;
        var original = new ControlledScope
        {
            Find = _ =>
            {
                calls++;
                first.Content = null;
                second.Content = target;
                nested = target.FindName(ValueName);
                return originalValue;
            },
        };
        NameScope.SetNameScope(first, original);
        var found = target.FindName(ValueName);
        var later = target.FindName(ValueName);
        var nestedFound = Volatile.Read(ref nested);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(found, originalValue)).IsTrue();
        await Assert.That(ReferenceEquals(nestedFound, nextValue)).IsTrue();
        await Assert.That(ReferenceEquals(later, nextValue)).IsTrue();
    }

    /// <summary>Mutation callbacks do not replay stale requests into a newly authoritative scope.</summary>
    /// <param name="remove">Whether to remove instead of register.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MutationCallbackReparentingDoesNotReplayIntoNewScope(bool remove)
    {
        var target = new Paragraph();
        var first = new ContentControl { Content = target };
        var second = new ContentControl();
        var outerValue = new object();
        var nextValue = new object();
        var nestedValue = new object();
        var next = new NameScope();
        next.RegisterName(ValueName, nextValue);
        if (remove)
        {
            next.RegisterName(NestedName, nestedValue);
        }

        NameScope.SetNameScope(second, next);
        var calls = 0;
        void ChangeOwner()
        {
            calls++;
            first.Content = null;
            second.Content = target;
            if (remove)
            {
                target.UnregisterName(NestedName);
                return;
            }

            target.RegisterName(NestedName, nestedValue);
        }

        var original = new ControlledScope { Register = (_, _) => ChangeOwner(), Unregister = _ => ChangeOwner() };
        NameScope.SetNameScope(first, original);
        if (remove)
        {
            target.UnregisterName(ValueName);
        }
        else
        {
            target.RegisterName(ValueName, outerValue);
        }

        var current = target.FindName(ValueName);
        var nested = next.FindName(NestedName);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(current, nextValue)).IsTrue();
        await Assert.That(remove ? nested is null : ReferenceEquals(nested, nestedValue)).IsTrue();
    }

    /// <summary>Scope mutation and a later callback failure are not compensated or replaced by wrapper errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackErrorPreservesReplacementAndOriginalException()
    {
        var target = new Paragraph();
        var next = new NameScope();
        var nextValue = new object();
        next.RegisterName(ValueName, nextValue);
        var expected = new InvalidOperationException("Original callback after replacement.");
        var calls = 0;
        var original = new ControlledScope
        {
            Register = (_, _) =>
            {
                calls++;
                NameScope.SetNameScope(target, next);
                throw expected;
            },
        };
        NameScope.SetNameScope(target, original);
        var failure = Capture(() => target.RegisterName(ValueName, new()));
        var found = target.FindName(ValueName);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(ReferenceEquals(failure, expected)).IsTrue();
        await Assert.That(ReferenceEquals(found, nextValue)).IsTrue();
    }

    /// <summary>A foreign caller fails before lookup or custom scope argument validation for every operation.</summary>
    /// <param name="attached">Whether a custom scope is explicitly attached.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PhysicalForeignCallsRejectBeforeCustomScopeCallbacks(bool attached)
    {
        var target = new HookSpan();
        var callbackCalls = 0;
        var getterCalls = 0;
        var scope = new ControlledScope
        {
            Find = _ =>
            {
                callbackCalls++;
                return null;
            },
            Register = (_, _) => callbackCalls++,
            Unregister = _ => callbackCalls++,
        };
        if (attached)
        {
            NameScope.SetNameScope(target, scope);
        }

        target.ScopeRead = () => getterCalls++;
        Exception? findFailure = null;
        Exception? registerFailure = null;
        Exception? removeFailure = null;
        OnForeign(() =>
        {
            findFailure = Capture(() => target.FindName(null));
            registerFailure = Capture(() => target.RegisterName(null, null));
            removeFailure = Capture(() => target.UnregisterName(null));
        });
        await Assert.That(findFailure is InvalidOperationException).IsTrue();
        await Assert.That(registerFailure is InvalidOperationException).IsTrue();
        await Assert.That(removeFailure is InvalidOperationException).IsTrue();
        await Assert.That(callbackCalls).IsEqualTo(0);
        await Assert.That(getterCalls).IsEqualTo(0);
    }
}
