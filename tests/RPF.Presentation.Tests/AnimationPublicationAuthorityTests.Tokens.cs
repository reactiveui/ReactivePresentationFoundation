// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Presentation.Tests;

/// <summary>Checks the internal cross-assembly token protocol without adding a public bridge.</summary>
public sealed partial class AnimationPublicationAuthorityTests
{
    /// <summary>Names the actual internal begin protocol.</summary>
    private const string BeginMethod = "BeginAnimationPublication";

    /// <summary>Names the actual internal finish protocol.</summary>
    private const string EndMethod = "EndAnimationPublication";

    /// <summary>Names the actual internal current-authority check.</summary>
    private const string CurrentMethod = "IsAnimationPublicationCurrent";

    /// <summary>Names the existing-chain query used after callback-bearing animation evaluation.</summary>
    private const string EvaluationMethod = "IsAnimationEvaluationCurrent";

    /// <summary>The query skips unrelated heads and preserves sticky invalidation of its enclosing owner.</summary>
    [Test]
    public void EvaluationQueryUsesNewestMatchingLexicalPhase() => Run(static () =>
    {
        var owner = new Owner();
        var other = new Owner();
        Check((bool)Call(owner, EvaluationMethod, Owner.ValueProperty)!, "A protected extension outside a publication must retain its existing behavior.");
        var parent = Call(owner, BeginMethod, Owner.ValueProperty)!;
        var child = Call(other, BeginMethod, Owner.ValueProperty)!;
        try
        {
            owner.SetValue(Owner.ValueProperty, NewValue);
            Check(!(bool)Call(owner, EvaluationMethod, Owner.ValueProperty)!, "An unrelated TLS head must not hide the matching invalidated phase.");
            Check((bool)Call(other, EvaluationMethod, Owner.ValueProperty)!, "An unrelated accepted raw write must leave the other owner current.");
        }
        finally
        {
            _ = Call(other, EndMethod, Owner.ValueProperty, child);
            _ = Call(owner, EndMethod, Owner.ValueProperty, parent);
        }

        Check((bool)Call(owner, EvaluationMethod, Owner.ValueProperty)!, "Cleanup must restore the no-frame extension behavior.");
    });

    /// <summary>Rejected finish must not pop an ancestor, another owner or another property.</summary>
    [Test]
    public void InvalidFinishLeavesBothLiveFramesIntact() => Run(static () =>
    {
        var owner = new Owner();
        var other = new Owner();
        var parent = Call(owner, BeginMethod, Owner.ValueProperty)!;
        var child = Call(owner, BeginMethod, Owner.ValueProperty)!;
        try
        {
            Expect<InvalidOperationException>(() => Call(owner, EndMethod, Owner.ValueProperty, parent));
            Expect<InvalidOperationException>(() => Call(other, EndMethod, Owner.ValueProperty, child));
            Expect<InvalidOperationException>(() => Call(owner, EndMethod, FrameworkElement.WidthProperty, child));
            ((IDisposable)parent).Dispose();
            var parentCurrent = (bool)Call(owner, CurrentMethod, Owner.ValueProperty, parent)!;
            var childCurrent = (bool)Call(owner, CurrentMethod, Owner.ValueProperty, child)!;
            Check(parentCurrent && childCurrent, "Rejected finish and ancestor Dispose must leave both live frames intact.");
            owner.SetValue(Owner.ValueProperty, NewValue);
            Check(!(bool)Call(owner, CurrentMethod, Owner.ValueProperty, child)!, "An accepted raw mutation must invalidate the borrowed head.");
        }
        finally
        {
            _ = Call(owner, EndMethod, Owner.ValueProperty, child);
            _ = Call(owner, EndMethod, Owner.ValueProperty, parent);
        }

        Check(!HasActivePhase(), "Proper cleanup must remove even invalidated frames.");
    });

    /// <summary>A foreign finish cannot overwrite either thread's active chain.</summary>
    [Test]
    public void ForeignFinishDoesNotChangeEitherThread() => Run(static () =>
    {
        var owner = new Owner();
        var token = Call(owner, BeginMethod, Owner.ValueProperty)!;
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            var foreignOwner = new Owner();
            var foreignToken = Call(foreignOwner, BeginMethod, Owner.ValueProperty)!;
            try
            {
                Expect<InvalidOperationException>(() => Call(owner, EndMethod, Owner.ValueProperty, token));
                ((IDisposable)token).Dispose();
                Check((bool)Call(foreignOwner, CurrentMethod, Owner.ValueProperty, foreignToken)!, "A rejected foreign finish must leave its own thread's head intact.");
            }
            catch (Exception exception)
            {
                failure = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                _ = Call(foreignOwner, EndMethod, Owner.ValueProperty, foreignToken);
            }
        }) { IsBackground = true };
        try
        {
            thread.Start();
            Check(thread.Join(TimeSpan.FromSeconds(OwnerThreadSeconds)), "The foreign token observer must finish within its deadline.");
            failure?.Throw();
            Check((bool)Call(owner, CurrentMethod, Owner.ValueProperty, token)!, "The original owner's head must remain intact.");
        }
        finally
        {
            _ = Call(owner, EndMethod, Owner.ValueProperty, token);
        }
    });

    /// <summary>A detached binding or a clock mismatch cannot obsolete an unrelated live attempt.</summary>
    [Test]
    public void DetachedBindingAndWrongClockDoNotInvalidate() => Run(static () =>
    {
        var owner = new Owner();
        var first = Clock(OldValue);
        owner.ApplyAnimationClock(Owner.ValueProperty, first);
        var store = typeof(System.Windows.Media.Animation.Animatable).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(owner)!;
        var dictionary = (System.Collections.IDictionary)store.GetType().GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!;
        var storage = dictionary[Owner.ValueProperty]!;
        var bindings = (System.Collections.IList)storage.GetType().GetProperty("Clocks", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(storage)!;
        var binding = bindings[0]!;
        var accept = binding.GetType().GetMethod("AcceptTimingMutation", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var token = Call(owner, BeginMethod, Owner.ValueProperty)!;
        try
        {
            _ = accept.Invoke(binding, [Clock(NewValue)]);
            Check((bool)Call(owner, CurrentMethod, Owner.ValueProperty, token)!, "A different clock cannot certify this binding.");
        }
        finally
        {
            _ = Call(owner, EndMethod, Owner.ValueProperty, token);
        }

        owner.ApplyAnimationClock(Owner.ValueProperty, Clock(NewValue));
        token = Call(owner, BeginMethod, Owner.ValueProperty)!;
        try
        {
            _ = accept.Invoke(binding, [first]);
            Check((bool)Call(owner, CurrentMethod, Owner.ValueProperty, token)!, "A stale detached attachment must not invalidate a newer chain.");
        }
        finally
        {
            _ = Call(owner, EndMethod, Owner.ValueProperty, token);
        }
    });

    /// <summary>Invokes the actual internal friend protocol and unwraps only reflection transport.</summary>
    /// <param name="owner">The target owner.</param>
    /// <param name="method">The internal method name.</param>
    /// <param name="arguments">The original arguments.</param>
    /// <returns>The original result.</returns>
    private static object? Call(DependencyObject owner, string method, params object?[] arguments)
    {
        try
        {
            return typeof(DependencyObject).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(owner, arguments);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }

    /// <summary>Reads the callback-free empty-chain fast path.</summary>
    /// <returns>Whether the current thread owns any live publication.</returns>
    private static bool HasActivePhase() => (bool)typeof(DependencyObject).GetProperty("HasActiveValuePublication", BindingFlags.Static | BindingFlags.NonPublic)!.GetValue(null)!;
}
