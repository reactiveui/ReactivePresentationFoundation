// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks focus property publication before routed delivery and RPF recovery.</summary>
/// <remarks>
/// Ordinary order follows WPF KeyboardDevice.ChangeFocus. Reentry and exception completion preserve the RPF contract; native WPF execution was not performed.
/// </remarks>
[NotInParallel]
public sealed class KeyboardFocusedParityOrderingTests
{
    /// <summary>The previous target's routed loss trace entry.</summary>
    private const string OldLost = "old-lost";

    /// <summary>The number of routed callbacks in a complete transfer.</summary>
    private const int TransferRouteCount = 2;

    /// <summary>Both cached properties are published before either routed keyboard notification.</summary>
    /// <param name="oldContent">Whether the previous target is content.</param>
    /// <param name="newContent">Whether the new target is content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task BothPropertiesPublishBeforeRoutedLossAndAcquisition(bool oldContent, bool newContent)
    {
        var first = CreateTarget(oldContent);
        var second = CreateTarget(newContent);
        var trace = new List<string>();
        var routedState = new List<(bool OldGetter, bool NewGetter, bool OldCached, bool NewCached)>();
        bool selected;
        try
        {
            _ = Keyboard.Focus(null);
            _ = Keyboard.Focus(first);
            AddChanged(first, (_, args) => AddIf(trace, !(bool)args.NewValue!, "old-property"));
            AddChanged(second, (_, args) => AddIf(trace, (bool)args.NewValue!, "new-property"));
            first.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) =>
            {
                trace.Add(OldLost);
                routedState.Add((first.IsKeyboardFocused, second.IsKeyboardFocused, Cached(first), Cached(second)));
            }));
            second.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) =>
            {
                trace.Add("new-got");
                routedState.Add((first.IsKeyboardFocused, second.IsKeyboardFocused, Cached(first), Cached(second)));
            }));
            selected = ReferenceEquals(Keyboard.Focus(second), second);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(selected).IsTrue();
        await Assert.That(string.Join(",", trace)).IsEqualTo("old-property,new-property,old-lost,new-got");
        await Assert.That(routedState.Count).IsEqualTo(TransferRouteCount);
        await Assert.That(routedState[0]).IsEqualTo((false, true, false, true));
        await Assert.That(routedState[1]).IsEqualTo((false, true, false, true));
    }

    /// <summary>Routing a redirect cannot deliver an orphan Lost for an unacquired pending target.</summary>
    /// <param name="pendingContent">Whether the pending target is content.</param>
    /// <param name="redirectOnGot">Whether acquisition rather than old loss redirects.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RoutedRedirectPreservesAcquisitionBoundary(bool pendingContent, bool redirectOnGot)
    {
        var first = CreateTarget(!pendingContent);
        var pending = CreateTarget(pendingContent);
        var last = CreateTarget(!pendingContent);
        var trace = new List<string>();
        var pendingPublishedAtLoss = false;
        IInputElement? selected;
        (bool First, bool Pending, bool Last) state;
        string observed;
        try
        {
            _ = Keyboard.Focus(null);
            _ = Keyboard.Focus(first);
            first.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) =>
            {
                pendingPublishedAtLoss = Cached(pending);
                trace.Add(OldLost);
                if (redirectOnGot)
                {
                    return;
                }

                _ = Keyboard.Focus(last);
            }));
            pending.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) =>
            {
                trace.Add("pending-got");
                if (!redirectOnGot)
                {
                    return;
                }

                _ = Keyboard.Focus(last);
            }));
            pending.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => trace.Add("pending-lost")));
            last.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => trace.Add("last-got")));
            selected = Keyboard.Focus(pending);
            state = (Cached(first), Cached(pending), Cached(last));
            observed = string.Join(",", trace);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(pendingPublishedAtLoss).IsTrue();
        await Assert.That(selected).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, false, true));
        await Assert.That(observed).IsEqualTo(redirectOnGot ? "old-lost,pending-got,pending-lost,last-got" : "old-lost,last-got");
    }

    /// <summary>A throwing incoming property callback can supersede all pending routed notifications.</summary>
    /// <param name="pendingContent">Whether the incoming target is content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task IncomingPropertyRedirectAndFailurePreserveNewerFocus(bool pendingContent)
    {
        var first = CreateTarget(!pendingContent);
        var pending = CreateTarget(pendingContent);
        var last = CreateTarget(!pendingContent);
        var expected = new InvalidOperationException("Incoming property callback failed.");
        var pendingRouted = 0;
        var oldLost = 0;
        Exception? failure;
        IInputElement? selected;
        (bool First, bool Pending, bool Last) state;
        try
        {
            _ = Keyboard.Focus(null);
            _ = Keyboard.Focus(first);
            first.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => oldLost++));
            pending.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => pendingRouted++));
            pending.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => pendingRouted++));
            AddChanged(pending, (_, args) =>
            {
                if (!(bool)args.NewValue!)
                {
                    return;
                }

                _ = Keyboard.Focus(last);
                throw expected;
            });
            failure = CaptureFailure(() => _ = Keyboard.Focus(pending));
            selected = Keyboard.FocusedElement;
            state = (Cached(first), Cached(pending), Cached(last));
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(selected).IsSameReferenceAs(last);
        await Assert.That(state).IsEqualTo((false, false, true));
        await Assert.That(oldLost).IsEqualTo(0);
        await Assert.That(pendingRouted).IsEqualTo(0);
    }

    /// <summary>The first property failure is retained while both properties and routes settle.</summary>
    /// <param name="oldContent">Whether the previous target is content.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyFailureCompletesPublicationAndPreservesFirstException(bool oldContent)
    {
        var first = CreateTarget(oldContent);
        var second = CreateTarget(!oldContent);
        var expected = new InvalidOperationException("Old property failed first.");
        var later = new InvalidOperationException("New property failed later.");
        var trace = new List<string>();
        Exception? failure;
        IInputElement? selected;
        (bool First, bool Second) state;
        string observed;
        try
        {
            _ = Keyboard.Focus(null);
            _ = Keyboard.Focus(first);
            AddChanged(first, (_, args) =>
            {
                if ((bool)args.NewValue!)
                {
                    return;
                }

                trace.Add("old-property");
                throw expected;
            });
            AddChanged(second, (_, args) =>
            {
                if (!(bool)args.NewValue!)
                {
                    return;
                }

                trace.Add("new-property");
                throw later;
            });
            first.AddHandler(Keyboard.LostKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => trace.Add(OldLost)));
            second.AddHandler(Keyboard.GotKeyboardFocusEvent, new KeyboardFocusChangedEventHandler((_, _) => trace.Add("new-got")));
            failure = CaptureFailure(() => _ = Keyboard.Focus(second));
            selected = Keyboard.FocusedElement;
            state = (Cached(first), Cached(second));
            observed = string.Join(",", trace);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(selected).IsSameReferenceAs(second);
        await Assert.That(state).IsEqualTo((false, true));
        await Assert.That(observed).IsEqualTo("old-property,new-property,old-lost,new-got");
    }

    /// <summary>A denied nested loss finishes the restored target's otherwise superseded acquisition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DeniedNestedLossCompletesRestoredPendingAcquisition()
    {
        var first = CreateTarget(true);
        var pending = new DenyingVisual { Focusable = true };
        var rejected = CreateTarget(true);
        var expected = new InvalidOperationException("Pending loss publication denied.");
        var got = 0;
        var lost = 0;
        var attempted = false;
        Exception? failure;
        IInputElement? restored;
        (bool First, bool Pending, bool Rejected) state;
        int gotObserved;
        int lostObserved;
        try
        {
            _ = Keyboard.Focus(null);
            _ = Keyboard.Focus(first);
            pending.GotKeyboardFocus += (_, _) => got++;
            pending.LostKeyboardFocus += (_, _) => lost++;
            pending.IsKeyboardFocusedChanged += (_, args) =>
            {
                if (!(bool)args.NewValue! || attempted)
                {
                    return;
                }

                attempted = true;
                pending.DeniedMutation = expected;
                try
                {
                    _ = Keyboard.Focus(rejected);
                }
                finally
                {
                    pending.DeniedMutation = null;
                }
            };
            failure = CaptureFailure(() => _ = Keyboard.Focus(pending));
            restored = Keyboard.FocusedElement;
            state = (Cached(first), Cached(pending), Cached(rejected));
            gotObserved = got;
            _ = Keyboard.Focus(rejected);
            lostObserved = lost;
        }
        finally
        {
            pending.DeniedMutation = null;
            _ = Keyboard.Focus(null);
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(restored).IsSameReferenceAs(pending);
        await Assert.That(state).IsEqualTo((false, true, false));
        await Assert.That(gotObserved).IsEqualTo(1);
        await Assert.That(lostObserved).IsEqualTo(1);
    }

    /// <summary>Creates a focusable element of the requested supported kind.</summary>
    /// <param name="content">Whether to create content.</param>
    /// <returns>The focus target.</returns>
    private static IInputElement CreateTarget(bool content) => content ? new ContentElement { Focusable = true } : new UIElement { Focusable = true };

    /// <summary>Reads the committed property independently of the identity getter.</summary>
    /// <param name="element">The focus target.</param>
    /// <returns>Its published focus value.</returns>
    private static bool Cached(IInputElement element) => (bool)((DependencyObject)element).GetValue(UIElement.IsKeyboardFocusedProperty)!;

    /// <summary>Registers a property observer on either supported owner.</summary>
    /// <param name="element">The focus target.</param>
    /// <param name="handler">The property observer.</param>
    private static void AddChanged(IInputElement element, DependencyPropertyChangedEventHandler handler)
    {
        if (element is ContentElement content)
        {
            content.IsKeyboardFocusedChanged += handler;
        }
        else
        {
            ((UIElement)element).IsKeyboardFocusedChanged += handler;
        }
    }

    /// <summary>Records a selected property transition.</summary>
    /// <param name="trace">The callback trace.</param>
    /// <param name="condition">Whether to append the entry.</param>
    /// <param name="entry">The callback name.</param>
    private static void AddIf(List<string> trace, bool condition, string entry)
    {
        if (!condition)
        {
            return;
        }

        trace.Add(entry);
    }

    /// <summary>Captures a synchronous callback exception for identity comparison.</summary>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The observed exception.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Denies an authorized property mutation before any value can be committed.</summary>
    private sealed class DenyingVisual : UIElement
    {
        /// <summary>Gets or sets the failure to throw at mutation admission.</summary>
        internal Exception? DeniedMutation { get; set; }

        /// <inheritdoc/>
        protected override void VerifyMutationAccess()
        {
            base.VerifyMutationAccess();
            if (DeniedMutation is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
