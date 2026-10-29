// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies the shared dependency-property identity and derived content enabled contribution.</summary>
[NotInParallel]
public sealed class ContentEnabledDependencyTests
{
    /// <summary>The number of changes when a requested true is disabled and restored.</summary>
    private const int GateChangeCount = 2;

    /// <summary>The number of changes when clearing a requested false restores the default.</summary>
    private const int ClearChangeCount = 1;

    /// <summary>Bounds the sequential foreign-thread probes.</summary>
    private const int WorkerJoinSeconds = 5;

    /// <summary>The same dependency property serves both visual and content input elements.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SharedIdentityAndOwnerMetadataUseTheContentCore()
    {
        var defaultContent = new ContentElement();
        await Assert.That(defaultContent.IsEnabled).IsTrue();
        await Assert.That((bool)defaultContent.GetValue(UIElement.IsEnabledProperty)).IsTrue();
        var content = new GatedContent { IsEnabled = true };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        var senders = new List<object>();
        content.IsEnabledChanged += (sender, args) =>
        {
            senders.Add(sender);
            changes.Add(args);
        };
        content.Allow = false;
        await Assert.That(content.IsEnabled).IsFalse();
        await Assert.That((bool)content.GetValue(UIElement.IsEnabledProperty)).IsFalse();
        await Assert.That((bool)content.ReadLocalValue(ContentElement.IsEnabledProperty)).IsTrue();
        content.Allow = true;
        await Assert.That(ContentElement.IsEnabledProperty).IsSameReferenceAs(UIElement.IsEnabledProperty);
        await Assert.That(ContentElement.IsEnabledProperty.OwnerType).IsEqualTo(typeof(UIElement));
        await Assert.That(ContentElement.IsEnabledProperty.GetMetadata(typeof(ContentElement)).GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That(content.IsEnabled).IsTrue();
        await Assert.That((bool)content.GetValue(UIElement.IsEnabledProperty)).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(GateChangeCount);
        await AssertChange(changes[0], true, false);
        await AssertChange(changes[1], false, true);
        foreach (var sender in senders)
        {
            await Assert.That(sender).IsSameReferenceAs(content);
        }
    }

    /// <summary>Temporary derived coercion preserves a requested false and emits only effective changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitFalseSurvivesDerivedGateChangesAndClearRestoresDefault()
    {
        var content = new GatedContent { IsEnabled = false };
        var changes = new List<DependencyPropertyChangedEventArgs>();
        content.IsEnabledChanged += (_, args) => changes.Add(args);
        content.Allow = false;
        content.Allow = true;
        content.IsEnabled = false;
        await Assert.That(content.IsEnabled).IsFalse();
        await Assert.That((bool)content.GetValue(UIElement.IsEnabledProperty)).IsFalse();
        await Assert.That((bool)content.ReadLocalValue(ContentElement.IsEnabledProperty)).IsFalse();
        content.ClearValue(UIElement.IsEnabledProperty);
        await Assert.That(content.IsEnabled).IsTrue();
        await Assert.That((bool)content.GetValue(ContentElement.IsEnabledProperty)).IsTrue();
        await Assert.That(content.ReadLocalValue(ContentElement.IsEnabledProperty)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(changes.Count).IsEqualTo(ClearChangeCount);
        await AssertChange(changes[0], false, true);
    }

    /// <summary>False requests short-circuit the derived contribution and unchanged values do not notify.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FalseRequestsDoNotEvaluateTheDerivedCore()
    {
        var content = new GatedContent();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        content.IsEnabledChanged += (_, args) => changes.Add(args);
        content.IsEnabled = false;
        content.ResetCoreReadCount();
        content.Allow = false;
        content.Allow = true;
        content.IsEnabled = false;
        var readsWhileFalse = content.CoreReadCount;
        content.ClearValue(ContentElement.IsEnabledProperty);

        await Assert.That(readsWhileFalse).IsEqualTo(0);
        await Assert.That(content.CoreReadCount).IsGreaterThan(0);
        await Assert.That(content.IsEnabled).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(GateChangeCount);
        await AssertChange(changes[0], true, false);
        await AssertChange(changes[1], false, true);
    }

    /// <summary>Multicast removal removes the last sequence and dispatch retains the invocation snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MulticastRemovalAndMutationPreserveInvocationOrder()
    {
        var content = new ContentElement();
        var trace = new List<string>();
        DependencyPropertyChangedEventHandler first = (_, _) => trace.Add("first");
        DependencyPropertyChangedEventHandler second = (_, _) => trace.Add("second");
        var pair = CombineHandlers(first, second);
        content.IsEnabledChanged += pair;
        content.IsEnabledChanged += first;
        content.IsEnabledChanged += pair;
        content.IsEnabledChanged -= pair;
        content.IsEnabled = false;
        var afterRemoval = string.Join(",", trace);
        content.IsEnabledChanged -= first;
        content.IsEnabledChanged -= pair;
        trace.Clear();
        DependencyPropertyChangedEventHandler replacement = (_, _) => trace.Add("replacement");
        DependencyPropertyChangedEventHandler mutate = (_, _) =>
        {
            trace.Add("mutate");
            content.IsEnabledChanged -= second;
            content.IsEnabledChanged += replacement;
        };
        content.IsEnabledChanged += mutate;
        content.IsEnabledChanged += second;
        content.IsEnabled = true;
        var duringMutation = string.Join(",", trace);
        trace.Clear();
        content.IsEnabled = false;
        var afterMutation = string.Join(",", trace);
        trace.Clear();
        var separated = new ContentElement();
        separated.IsEnabledChanged += first;
        separated.IsEnabledChanged += (_, _) => trace.Add("separator");
        separated.IsEnabledChanged += second;
        separated.IsEnabledChanged -= pair;
        separated.IsEnabled = false;
        var afterUnmatchedRemoval = string.Join(",", trace);

        await Assert.That(afterRemoval).IsEqualTo("first,second,first");
        await Assert.That(duringMutation).IsEqualTo("mutate,second");
        await Assert.That(afterMutation).IsEqualTo("mutate,replacement");
        await Assert.That(afterUnmatchedRemoval).IsEqualTo("first,separator,second");
    }

    /// <summary>A throwing observer sees the committed effective state and stops the remaining invocation list.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ObserverFailuresPreserveTheCommittedValueAndOriginalException()
    {
        var content = new ContentElement();
        var failure = new InvalidOperationException("Enabled observer failed.");
        var observedDisabled = false;
        var laterCalled = false;
        DependencyPropertyChangedEventHandler throwing = (_, _) =>
        {
            observedDisabled = !content.IsEnabled;
            throw failure;
        };
        content.IsEnabledChanged += throwing;
        content.IsEnabledChanged += (_, _) => laterCalled = true;
        var observedFailure = CaptureFailure(() => content.IsEnabled = false);
        var committed = content.IsEnabled;
        var calledAfterFailure = laterCalled;
        content.IsEnabledChanged -= throwing;
        content.IsEnabled = true;

        await Assert.That(observedFailure).IsSameReferenceAs(failure);
        await Assert.That(observedDisabled).IsTrue();
        await Assert.That(committed).IsFalse();
        await Assert.That(calledAfterFailure).IsFalse();
        await Assert.That(laterCalled).IsTrue();
        await Assert.That(content.IsEnabled).IsTrue();
    }

    /// <summary>A derived-core change preserves the existing deferred keyboard eligibility repair.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DerivedCoreChangeSchedulesKeyboardFocusReevaluation()
    {
        var content = new GatedContent { Focusable = true };
        var eventSawCommittedValueAndFocus = false;
        content.IsEnabledChanged += (_, args) => eventSawCommittedValueAndFocus = args.NewValue is false && !content.IsEnabled && content.IsKeyboardFocused;
        bool acquired;
        bool focusedBeforePump;
        bool focusedAfterPump;
        try
        {
            acquired = content.Focus();
            content.Allow = false;
            focusedBeforePump = content.IsKeyboardFocused;
            content.Dispatcher.Pump();
            focusedAfterPump = content.IsKeyboardFocused;
        }
        finally
        {
            _ = System.Windows.Input.Keyboard.Focus(null);
            content.Dispatcher.Pump();
        }

        await Assert.That(acquired).IsTrue();
        await Assert.That(eventSawCommittedValueAndFocus).IsTrue();
        await Assert.That(focusedBeforePump).IsTrue();
        await Assert.That(focusedAfterPump).IsFalse();
    }

    /// <summary>Null validation reflects allocation and reclamation of the shared private/routed store.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnabledHandlersShareStorageWithFocusAndRoutedHandlers()
    {
        var content = new ContentElement();
        DependencyPropertyChangedEventHandler enabled = static (_, _) => { };
        DependencyPropertyChangedEventHandler focused = static (_, _) => { };
        RoutedEventHandler routed = static (_, _) => { };
        var freshRemove = CaptureFailure(() => content.IsEnabledChanged -= null!);
        var failedAdd = CaptureFailure(() => content.IsEnabledChanged += null!);
        var allocatedRemove = CaptureFailure(() => content.IsEnabledChanged -= null!);
        content.IsEnabledChanged += enabled;
        content.IsKeyboardFocusedChanged += focused;
        content.IsKeyboardFocusedChanged -= focused;
        var enabledKeepsStore = CaptureFailure(() => content.IsKeyboardFocusedChanged -= null!);
        content.IsKeyboardFocusedChanged += focused;
        content.IsEnabledChanged -= enabled;
        var focusKeepsStore = CaptureFailure(() => content.IsEnabledChanged -= null!);
        content.AddHandler(ContentElement.GotFocusEvent, routed);
        content.IsKeyboardFocusedChanged -= focused;
        var routedKeepsStore = CaptureFailure(() => content.IsEnabledChanged -= null!);
        content.RemoveHandler(ContentElement.GotFocusEvent, routed);
        var reclaimedRemove = CaptureFailure(() => content.IsEnabledChanged -= null!);

        await Assert.That(freshRemove).IsNull();
        await Assert.That(failedAdd).IsTypeOf<ArgumentNullException>();
        await Assert.That(allocatedRemove).IsTypeOf<ArgumentNullException>();
        await Assert.That(enabledKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(focusKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(routedKeepsStore).IsTypeOf<ArgumentNullException>();
        await Assert.That(reclaimedRemove).IsNull();
    }

    /// <summary>Private event accessors permit sequential foreign access while dependency-property access remains owned.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PrivateEventAccessorsAndDependencyPropertyKeepTheirThreadContracts()
    {
        var content = new ContentElement();
        var changes = new List<DependencyPropertyChangedEventArgs>();
        DependencyPropertyChangedEventHandler observer = (_, args) => changes.Add(args);
        Exception? readFailure = null;
        Exception? writeFailure = null;
        Exception? addFailure = null;
        Exception? removeFailure = null;
        Exception? nullAddFailure = null;
        Exception? nullRemoveFailure = null;
        var worker = new Thread(() =>
        {
            readFailure = CaptureFailure(() => _ = content.IsEnabled);
            writeFailure = CaptureFailure(() => content.IsEnabled = false);
            addFailure = CaptureFailure(() => content.IsEnabledChanged += observer);
            nullAddFailure = CaptureFailure(() => content.IsEnabledChanged += null!);
            nullRemoveFailure = CaptureFailure(() => content.IsEnabledChanged -= null!);
        }) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)))
        {
            throw new TimeoutException("The foreign-thread enabled registration probe did not finish.");
        }

        content.IsEnabled = false;
        worker = new(() => removeFailure = CaptureFailure(() => content.IsEnabledChanged -= observer)) { IsBackground = true };
        worker.Start();
        if (!worker.Join(TimeSpan.FromSeconds(WorkerJoinSeconds)))
        {
            throw new TimeoutException("The foreign-thread enabled removal probe did not finish.");
        }

        content.IsEnabled = true;

        await Assert.That(readFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(writeFailure).IsTypeOf<InvalidOperationException>();
        await Assert.That(addFailure).IsNull();
        await Assert.That(removeFailure).IsNull();
        await Assert.That(nullAddFailure).IsTypeOf<ArgumentNullException>();
        await Assert.That(nullRemoveFailure).IsTypeOf<ArgumentNullException>();
        await Assert.That(changes.Count).IsEqualTo(ClearChangeCount);
        await AssertChange(changes[0], true, false);
    }

    /// <summary>Captures a synchronous operation failure.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The original failure, or null.</returns>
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

    /// <summary>Creates a multicast fixture whose invocation sequence can be registered and removed as a unit.</summary>
    /// <param name="handlers">The ordered observer sequence.</param>
    /// <returns>The combined event observer.</returns>
    private static DependencyPropertyChangedEventHandler CombineHandlers(params DependencyPropertyChangedEventHandler[] handlers) =>
        (DependencyPropertyChangedEventHandler)Delegate.Combine(handlers)!;

    /// <summary>Checks the effective old/new values and shared property in an event.</summary>
    /// <param name="change">The emitted effective change.</param>
    /// <param name="oldValue">The previous effective value.</param>
    /// <param name="newValue">The current effective value.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertChange(DependencyPropertyChangedEventArgs change, bool oldValue, bool newValue)
    {
        await Assert.That(change.Property).IsSameReferenceAs(UIElement.IsEnabledProperty);
        await AssertBoolean((bool)change.OldValue, oldValue);
        await AssertBoolean((bool)change.NewValue, newValue);
    }

    /// <summary>Checks one boxed Boolean without weakening the expected effective value.</summary>
    /// <param name="actual">The unboxed effective value.</param>
    /// <param name="expected">The expected effective value.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertBoolean(bool actual, bool expected)
    {
        if (expected)
        {
            await Assert.That(actual).IsTrue();
        }
        else
        {
            await Assert.That(actual).IsFalse();
        }
    }

    /// <summary>Supplies an application contribution through the protected enabled hook.</summary>
    private sealed class GatedContent : ContentElement
    {
        /// <summary>Stores the requested contribution.</summary>
        private bool _allow = true;

        /// <summary>Gets the number of evaluations of the derived contribution.</summary>
        public int CoreReadCount { get; private set; }

        /// <summary>Gets or sets the derived contribution, requesting normal dependency property coercion after changes.</summary>
        public bool Allow
        {
            get => _allow;
            set
            {
                _allow = value;
                CoerceValue(IsEnabledProperty);
            }
        }

        /// <inheritdoc/>
        protected override bool IsEnabledCore
        {
            get
            {
                CoreReadCount++;
                return base.IsEnabledCore && _allow;
            }
        }

        /// <summary>Starts a new observation of derived contribution reads.</summary>
        public void ResetCoreReadCount() => CoreReadCount = 0;
    }
}
