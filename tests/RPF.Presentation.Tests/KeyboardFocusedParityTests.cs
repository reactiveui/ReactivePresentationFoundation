// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF keyboard-focus property and notification contract.</summary>
/// <remarks>Expected behavior follows the WPF UIElement and ContentElement generated property callbacks and KeyboardDevice focus transition. Native WPF execution was not performed.</remarks>
[NotInParallel]
public sealed class KeyboardFocusedParityTests
{
    /// <summary>The maximum time allowed for a sequential worker read.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The visual and content owners expose the same read-only Boolean identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadOnlyPropertyIsSharedAndRejectsPublicWrites()
    {
        var visual = new UIElement();
        var content = new ContentElement();
        var property = UIElement.IsKeyboardFocusedProperty;
        var contentProperty = ContentElement.IsKeyboardFocusedProperty;
        var visualMetadata = property.GetMetadata(typeof(UIElement));
        var contentMetadata = property.GetMetadata(typeof(ContentElement));
        var visualSet = CaptureFailure(() => visual.SetValue(property, true));
        var visualCurrent = CaptureFailure(() => visual.SetCurrentValue(property, true));
        var visualClear = CaptureFailure(() => visual.ClearValue(property));
        var contentSet = CaptureFailure(() => content.SetValue(contentProperty, true));
        var contentCurrent = CaptureFailure(() => content.SetCurrentValue(contentProperty, true));
        var contentClear = CaptureFailure(() => content.ClearValue(contentProperty));
        var visualValue = visual.IsKeyboardFocused;
        var contentValue = content.IsKeyboardFocused;

        await Assert.That(contentProperty).IsSameReferenceAs(property);
        await Assert.That(property.Name).IsEqualTo(nameof(UIElement.IsKeyboardFocused));
        await Assert.That(property.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(property.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That(property.ReadOnly).IsTrue();
        await Assert.That(visualMetadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That(contentMetadata.GetType()).IsEqualTo(typeof(System.Windows.PropertyMetadata));
        await Assert.That((bool)visualMetadata.DefaultValue!).IsFalse();
        await Assert.That((bool)contentMetadata.DefaultValue!).IsFalse();
        await Assert.That(visualMetadata.PropertyChangedCallback?.Method.Name).IsEqualTo("IsKeyboardFocused_Changed");
        await Assert.That(contentMetadata.PropertyChangedCallback?.Method.Name).IsEqualTo("IsKeyboardFocused_Changed");
        await Assert.That(visualSet).IsTypeOf<InvalidOperationException>();
        await Assert.That(visualCurrent).IsTypeOf<InvalidOperationException>();
        await Assert.That(visualClear).IsTypeOf<InvalidOperationException>();
        await Assert.That(contentSet).IsTypeOf<InvalidOperationException>();
        await Assert.That(contentCurrent).IsTypeOf<InvalidOperationException>();
        await Assert.That(contentClear).IsTypeOf<InvalidOperationException>();
        await Assert.That(visualValue || contentValue).IsFalse();
    }

    /// <summary>The CLR getters reflect the selected target while the incoming cached value is not yet published.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusTransferUpdatesIdentityBeforeOldPropertyNotification()
    {
        var first = new VisualProbe { Focusable = true };
        var second = new ContentProbe { Focusable = true };
        var trace = new List<string>();
        var oldGetter = true;
        var newGetter = false;
        var oldCached = true;
        var newCached = true;
        first.Changed = args =>
        {
            if ((bool)args.NewValue!)
            {
                return;
            }

            oldGetter = first.IsKeyboardFocused;
            newGetter = second.IsKeyboardFocused;
            oldCached = (bool)first.GetValue(UIElement.IsKeyboardFocusedProperty)!;
            newCached = (bool)second.GetValue(ContentElement.IsKeyboardFocusedProperty)!;
            trace.Add("old-hook");
        };
        first.IsKeyboardFocusedChanged += (_, args) => AddTraceIf(trace, !(bool)args.NewValue!, "old-event");
        second.Changed = args => AddTraceIf(trace, (bool)args.NewValue!, "new-hook");
        second.IsKeyboardFocusedChanged += (_, args) => AddTraceIf(trace, (bool)args.NewValue!, "new-event");

        bool selected;
        try
        {
            _ = Keyboard.Focus(null);
            _ = first.Focus();
            _ = second.Focus();
            selected = ReferenceEquals(Keyboard.FocusedElement, second);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(selected).IsTrue();
        await Assert.That(oldGetter).IsFalse();
        await Assert.That(newGetter).IsTrue();
        await Assert.That(oldCached).IsFalse();
        await Assert.That(newCached).IsFalse();
        await Assert.That(string.Join(",", trace)).IsEqualTo("old-hook,old-event,new-hook,new-event");
    }

    /// <summary>The virtual hook can change the handlers that receive the same notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HookChangesHandlersBeforeEventDelegateIsCaptured()
    {
        var element = new VisualProbe { Focusable = true };
        var trace = new List<string>();
        DependencyPropertyChangedEventHandler removed = (_, _) => trace.Add("removed");
        DependencyPropertyChangedEventHandler added = (_, _) => trace.Add("added");
        element.IsKeyboardFocusedChanged += removed;
        element.Changed = args =>
        {
            if (!(bool)args.NewValue!)
            {
                return;
            }

            trace.Add("hook");
            element.IsKeyboardFocusedChanged -= removed;
            element.IsKeyboardFocusedChanged += added;
        };

        string observed;
        try
        {
            _ = Keyboard.Focus(null);
            _ = element.Focus();
            observed = string.Join(",", trace);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(observed).IsEqualTo("hook,added");
    }

    /// <summary>A focus-property callback can redirect before the pending element is notified.</summary>
    /// <param name="redirectFromHook">Whether the hook rather than its event redirects focus.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PropertyNotificationRedirectDoesNotPublishStalePendingFocus(bool redirectFromHook)
    {
        var first = new VisualProbe { Focusable = true };
        var pending = new ContentProbe { Focusable = true };
        var last = new VisualProbe { Focusable = true };
        var pendingNotifications = 0;
        var lastNotifications = 0;
        first.Changed = args => RedirectIf(!(bool)args.NewValue! && redirectFromHook, last);
        first.IsKeyboardFocusedChanged += (_, args) => RedirectIf(!(bool)args.NewValue! && !redirectFromHook, last);
        pending.IsKeyboardFocusedChanged += (_, _) => pendingNotifications++;
        last.IsKeyboardFocusedChanged += (_, args) => lastNotifications += (bool)args.NewValue! ? 1 : 0;

        IInputElement? result;
        (bool First, bool Pending, bool Last) getters;
        (bool First, bool Pending, bool Last) cached;
        int pendingObserved;
        int lastObserved;
        try
        {
            _ = Keyboard.Focus(null);
            _ = first.Focus();
            result = Keyboard.Focus(pending);
            getters = (first.IsKeyboardFocused, pending.IsKeyboardFocused, last.IsKeyboardFocused);
            cached = (
                (bool)first.GetValue(UIElement.IsKeyboardFocusedProperty)!,
                (bool)pending.GetValue(ContentElement.IsKeyboardFocusedProperty)!,
                (bool)last.GetValue(UIElement.IsKeyboardFocusedProperty)!);
            pendingObserved = pendingNotifications;
            lastObserved = lastNotifications;
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(result).IsSameReferenceAs(last);
        await Assert.That(getters).IsEqualTo((false, false, true));
        await Assert.That(cached).IsEqualTo((false, false, true));
        await Assert.That(pendingObserved).IsEqualTo(0);
        await Assert.That(lastObserved).IsEqualTo(1);
    }

    /// <summary>A joined foreign thread sees its own keyboard focus rather than the owner's cached flag.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadGetterUsesItsOwnKeyboardFocus()
    {
        var visual = new UIElement { Focusable = true };
        var content = new ContentElement { Focusable = true };
        var foreignVisual = true;
        var foreignContent = true;
        Exception? workerFailure = null;
        bool joined;
        bool ownerFocused;
        try
        {
            _ = Keyboard.Focus(null);
            _ = visual.Focus();
            var worker = new Thread(() =>
            {
                try
                {
                    foreignVisual = visual.IsKeyboardFocused;
                    foreignContent = content.IsKeyboardFocused;
                }
                catch (Exception exception)
                {
                    workerFailure = exception;
                }
            }) { IsBackground = true };
            worker.Start();
            joined = worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds));
            ownerFocused = visual.IsKeyboardFocused && ReferenceEquals(Keyboard.FocusedElement, visual);
        }
        finally
        {
            _ = Keyboard.Focus(null);
        }

        await Assert.That(joined).IsTrue();
        await Assert.That(workerFailure).IsNull();
        await Assert.That(foreignVisual || foreignContent).IsFalse();
        await Assert.That(ownerFocused).IsTrue();
    }

    /// <summary>Visual private events share allocation and reclamation with the other CLR event keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisualEventStorePreservesOtherPrivateHandlers()
    {
        var element = new UIElement();
        DependencyPropertyChangedEventHandler focused = static (_, _) => { };
        DependencyPropertyChangedEventHandler visible = static (_, _) => { };
        var freshRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);
        var failedAdd = CaptureFailure(() => element.IsKeyboardFocusedChanged += null!);
        var allocatedRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);
        element.IsVisibleChanged += visible;
        element.IsKeyboardFocusedChanged += focused;
        element.IsKeyboardFocusedChanged -= focused;
        var otherKeyRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);
        element.IsVisibleChanged -= visible;
        var reclaimedRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(allocatedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(otherKeyRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimedRemove).IsNull();
    }

    /// <summary>Content private focus handlers share their store with routed registrations.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentEventStorePreservesRoutedHandlers()
    {
        var element = new ContentElement();
        RoutedEventHandler routed = static (_, _) => { };
        DependencyPropertyChangedEventHandler focused = static (_, _) => { };
        var freshRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);
        element.AddHandler(UIElement.GotFocusEvent, routed);
        element.IsKeyboardFocusedChanged += focused;
        element.IsKeyboardFocusedChanged -= focused;
        var otherKeyRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);
        element.RemoveHandler(UIElement.GotFocusEvent, routed);
        var reclaimedRemove = CaptureFailure(() => element.IsKeyboardFocusedChanged -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(otherKeyRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimedRemove).IsNull();
    }

    /// <summary>Appends a trace entry when its condition holds.</summary>
    /// <param name="trace">The observed callback sequence.</param>
    /// <param name="condition">Whether to add the entry.</param>
    /// <param name="entry">The entry to add.</param>
    private static void AddTraceIf(List<string> trace, bool condition, string entry)
    {
        if (!condition)
        {
            return;
        }

        trace.Add(entry);
    }

    /// <summary>Redirects focus when the callback condition holds.</summary>
    /// <param name="condition">Whether to redirect.</param>
    /// <param name="target">The replacement focus target.</param>
    private static void RedirectIf(bool condition, UIElement target)
    {
        if (!condition)
        {
            return;
        }

        _ = target.Focus();
    }

    /// <summary>Captures a synchronous exception without changing its identity.</summary>
    /// <param name="action">The operation to observe.</param>
    /// <returns>The exception, or null if the operation succeeds.</returns>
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

    /// <summary>Observes the visual virtual hook before its event.</summary>
    private sealed class VisualProbe : UIElement
    {
        /// <summary>Gets or sets the callback invoked by the hook.</summary>
        internal Action<DependencyPropertyChangedEventArgs>? Changed { get; set; }

        /// <inheritdoc/>
        protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e) => Changed?.Invoke(e);
    }

    /// <summary>Observes the content virtual hook before its event.</summary>
    private sealed class ContentProbe : ContentElement
    {
        /// <summary>Gets or sets the callback invoked by the hook.</summary>
        internal Action<DependencyPropertyChangedEventArgs>? Changed { get; set; }

        /// <inheritdoc/>
        protected override void OnIsKeyboardFocusedChanged(DependencyPropertyChangedEventArgs e) => Changed?.Invoke(e);
    }
}
