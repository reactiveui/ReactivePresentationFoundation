// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Windows.Documents;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Checks fail-stop expansion and distinct nested transition admission.</summary>
public sealed partial class ForcedEnabledWalkTests
{
    /// <summary>Specifies the arranged button width used by actual input routing.</summary>
    private const double ButtonWidth = 100;

    /// <summary>Specifies the arranged button height used by actual input routing.</summary>
    private const double ButtonHeight = 30;

    /// <summary>Specifies the pointer's horizontal location inside the arranged button.</summary>
    private const double PointerX = 20;

    /// <summary>Specifies the pointer's vertical location inside the arranged button.</summary>
    private const double PointerY = 10;

    /// <summary>Keeps child acceptance and stops expansion after its enabled event throws.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingChildEventPreservesItsAcceptanceAndStopsItsDescendantsAndLaterSiblings()
    {
        var root = new VisualHost();
        var child = new VisualHost();
        var leaf = new UIElement();
        var sibling = new UIElement();
        child.Add(leaf);
        root.Add(child);
        root.Add(sibling);
        var failure = new InvalidOperationException("enabled event failure");
        child.IsEnabledChanged += (_, _) => throw failure;
        var thrown = CaptureFailure(() => root.IsEnabled = false);
        var rootValue = root.IsEnabled;
        var childValue = child.IsEnabled;
        var leafValue = leaf.IsEnabled;
        var siblingValue = sibling.IsEnabled;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(rootValue).IsFalse();
        await Assert.That(childValue).IsFalse();
        await Assert.That(leafValue).IsTrue();
        await Assert.That(siblingValue).IsTrue();
    }

    /// <summary>Stops real document descendants and later inlines after an event failure.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingRealContentEventStopsDocumentGrandchildrenAndLaterInlines()
    {
        var root = new TextBlock();
        var span = new Span();
        var leaf = new Run("first");
        var later = new Run("later");
        span.Inlines.Add(leaf);
        root.Inlines.Add(span);
        root.Inlines.Add(later);
        var failure = new InvalidOperationException("content event failure");
        span.IsEnabledChanged += (_, _) => throw failure;
        var thrown = CaptureFailure(() => root.IsEnabled = false);
        var accepted = span.GetValue(UIElement.IsEnabledProperty);
        var leafValue = leaf.IsEnabled;
        var laterValue = later.IsEnabled;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That((bool)accepted!).IsFalse();
        await Assert.That(leafValue).IsTrue();
        await Assert.That(laterValue).IsTrue();
    }

    /// <summary>Stops before node acceptance when its effective-value evaluator throws.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingEvaluatorStopsBeforeNodeAcceptanceAndOwnExpansion()
    {
        var root = new VisualHost();
        var child = new EvaluatedHost();
        var leaf = new UIElement();
        var later = new UIElement();
        child.Add(leaf);
        root.Add(child);
        root.Add(later);
        var failure = new InvalidOperationException("evaluation failed");
        child.Failure = failure;
        var thrown = CaptureFailure(() => root.IsEnabled = false);
        child.Failure = null;
        var rootValue = root.IsEnabled;
        var childValue = child.IsEnabled;
        var leafValue = leaf.IsEnabled;
        var laterValue = later.IsEnabled;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(rootValue).IsFalse();
        await Assert.That(childValue).IsTrue();
        await Assert.That(leafValue).IsTrue();
        await Assert.That(laterValue).IsTrue();
    }

    /// <summary>Rejects partial logical snapshots and visual fallback after enumeration fails.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task ThrowingLogicalEnumeratorDoesNotExpandPartialSnapshotOrVisualFallback()
    {
        var root = new FailingLogicalHost();
        var logical = new FrameworkElement();
        var physical = new UIElement();
        root.Add(logical);
        root.AddPhysical(physical);
        root.FailEnumeration = true;
        var thrown = CaptureFailure(() => root.IsEnabled = false);
        var rootValue = root.IsEnabled;
        var logicalValue = logical.IsEnabled;
        var physicalValue = physical.IsEnabled;
        var failure = root.EnumerationFailure;
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(rootValue).IsFalse();
        await Assert.That(logicalValue).IsTrue();
        await Assert.That(physicalValue).IsTrue();
    }

    /// <summary>Rejects a capturable logical child after Current or Dispose fails.</summary>
    /// <param name="failCurrent">Whether Current fails before the separate Dispose failure.</param>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LogicalCurrentOrDisposeFailureRejectsAnAlreadyCapturedChildAndVisualFallback(bool failCurrent)
    {
        const int ExpectedChildReads = 1;
        var root = new TerminalLogicalHost();
        var logical = new FrameworkElement();
        var physical = new UIElement();
        root.Add(logical);
        root.AddPhysical(physical);
        root.FailCurrent = failCurrent;
        root.DuringDispose = () => throw root.DisposeFailure;
        root.FailEnumeration = true;
        var thrown = CaptureFailure(() => root.IsEnabled = false);
        root.FailEnumeration = false;
        var rootValue = root.IsEnabled;
        var logicalValue = logical.IsEnabled;
        var physicalValue = physical.IsEnabled;
        var expected = failCurrent ? root.CurrentFailure : root.DisposeFailure;
        var reads = root.ChildReads;
        var disposed = root.Disposed;
        await Assert.That(thrown).IsSameReferenceAs(expected);
        await Assert.That(reads).IsEqualTo(ExpectedChildReads);
        await Assert.That(disposed).IsTrue();
        await Assert.That(rootValue).IsFalse();
        await Assert.That(logicalValue).IsTrue();
        await Assert.That(physicalValue).IsTrue();
    }

    /// <summary>Retains nested public source acceptance and existing input cleanup.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task NestedPublicTransitionGetsItsOwnEventsDescendantsAndInputCleanup()
    {
        var root = new VisualHost();
        var child = new VisualHost();
        var button = new Button { Focusable = true };
        root.Add(child);
        child.Add(button);
        button.Measure(new(ButtonWidth, ButtonHeight));
        button.Arrange(new(0, 0, ButtonWidth, ButtonHeight));
        _ = button.Focus();
        button.DispatchPointerPressed(new(PointerX, PointerY));
        var held = button.IsPressed;
        var nested = false;
        List<string> events = [];
        child.IsEnabledChanged += (_, args) =>
        {
            events.Add($"child:{args.NewValue}");
            if (nested)
            {
                return;
            }

            nested = true;

            // Parent remains disabled, so true is still constrained. A public false is a distinct source.
            child.IsEnabled = false;
        };
        root.IsEnabled = false;
        button.Dispatcher.Pump();
        var released = !button.IsPressed;
        var focused = ReferenceEquals(Keyboard.FocusedElement, button);
        var raw = child.ReadLocalValue(UIElement.IsEnabledProperty);
        var descendantValue = button.IsEnabled;
        var observed = string.Join(",", events);
        _ = Keyboard.Focus(null);
        await Assert.That(held).IsTrue();
        await Assert.That((bool)raw).IsFalse();
        await Assert.That(observed).IsEqualTo("child:False");

        // Equal nested acceptance retires the old frame. It cannot borrow that frame to expand descendants.
        await Assert.That(descendantValue).IsTrue();

        // Its ancestor effective state still makes the focused/held button ineligible through existing input routing.
        await Assert.That(released).IsTrue();
        await Assert.That(focused).IsFalse();
    }

    /// <summary>Delivers a later nested effective event independently of an older frame.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task LaterNestedPublicEffectiveEventIsNeverDeferredByAnOlderFrame()
    {
        var parent = new VisualHost();
        var child = new EvaluatedHost();
        var leaf = new UIElement();
        parent.Add(child);
        child.Add(leaf);
        var ran = false;
        List<string> events = [];
        child.IsEnabledChanged += (_, args) => events.Add($"child:{args.NewValue}");
        leaf.IsEnabledChanged += (_, args) => events.Add($"leaf:{args.NewValue}");
        child.DuringEvaluation = () =>
        {
            if (ran)
            {
                return;
            }

            ran = true;

            // The nested setter runs before the older forced operation reaches storage.
            child.IsEnabled = false;
        };
        parent.IsEnabled = false;
        child.DuringEvaluation = null;
        var observed = string.Join(",", events);
        var actual = child.IsEnabled;
        var leafValue = leaf.IsEnabled;
        var raw = child.ReadLocalValue(UIElement.IsEnabledProperty);
        await Assert.That(observed).IsEqualTo("child:False,leaf:False");
        await Assert.That(actual).IsFalse();
        await Assert.That(leafValue).IsFalse();
        await Assert.That((bool)raw).IsFalse();
    }

    /// <summary>Cancels a real button gesture and focus despite an accepted event failure.</summary>
    /// <returns>The asynchronous assertions after synchronous observations.</returns>
    [Test]
    public async Task AcceptedButtonEventFailureStillCancelsItsHeldGestureAndFocus()
    {
        var parent = new VisualHost();
        var button = new Button { Focusable = true };
        parent.Add(button);
        button.Measure(new(ButtonWidth, ButtonHeight));
        button.Arrange(new(0, 0, ButtonWidth, ButtonHeight));
        _ = button.Focus();
        button.DispatchPointerPressed(new(PointerX, PointerY));
        var held = button.IsPressed;
        var failure = new InvalidOperationException("button event failure");
        button.IsEnabledChanged += (_, _) => throw failure;
        var thrown = CaptureFailure(() => parent.IsEnabled = false);
        button.Dispatcher.Pump();
        var released = !button.IsPressed;
        var eligible = ReferenceEquals(Keyboard.FocusedElement, button);
        var value = button.IsEnabled;
        _ = Keyboard.Focus(null);
        await Assert.That(held).IsTrue();
        await Assert.That(thrown).IsSameReferenceAs(failure);
        await Assert.That(released).IsTrue();
        await Assert.That(eligible).IsFalse();
        await Assert.That(value).IsFalse();
    }

    /// <summary>Exposes an actual logical enumerator that fails before capture completes.</summary>
    private sealed class FailingLogicalHost : LogicalHost
    {
        /// <summary>Gets or sets whether logical enumeration fails.</summary>
        public bool FailEnumeration { get; set; }

        /// <summary>Gets the exact logical enumeration failure.</summary>
        public InvalidOperationException EnumerationFailure { get; } = new("logical iterator failed");

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => FailEnumeration ? ThrowingChildren() : base.LogicalChildren;

        /// <summary>Attaches an actual physical fallback child.</summary>
        /// <param name="child">The child to attach.</param>
        public void AddPhysical(Visual child) => AddVisualChild(child);

        /// <summary>Yields an unrelated item before failing logical capture.</summary>
        /// <returns>The failing logical enumerator.</returns>
        private IEnumerator ThrowingChildren()
        {
            yield return new object();
            throw EnumerationFailure;
        }
    }

    /// <summary>Exposes failures after an actual retained logical child has been captured.</summary>
    private sealed class TerminalLogicalHost : LogicalHost
    {
        /// <summary>Gets or sets whether the terminal failure enumerator is active.</summary>
        public bool FailEnumeration { get; set; }

        /// <summary>Gets or sets whether Current fails before Dispose.</summary>
        public bool FailCurrent { get; set; }

        /// <summary>Gets or sets the number of actual child reads.</summary>
        public int ChildReads { get; set; }

        /// <summary>Gets or sets whether the enumerator was disposed.</summary>
        public bool Disposed { get; set; }

        /// <summary>Gets the exact failure from Current.</summary>
        public InvalidOperationException CurrentFailure { get; } = new("logical Current failed after capture");

        /// <summary>Gets the separate failure from Dispose.</summary>
        public InvalidOperationException DisposeFailure { get; } = new("logical Dispose failed after capture");

        /// <summary>Gets or sets the application callback invoked after actual enumerator disposal.</summary>
        public Action? DuringDispose { get; set; }

        /// <inheritdoc/>
        protected override IEnumerator LogicalChildren => FailEnumeration ? new TerminalChildren(this, base.LogicalChildren) : base.LogicalChildren;

        /// <summary>Attaches an actual physical fallback child.</summary>
        /// <param name="child">The child to attach.</param>
        public void AddPhysical(Visual child) => AddVisualChild(child);
    }

    /// <summary>Preserves a captured child while independently exercising terminal failures.</summary>
    /// <param name="owner">The owner recording reads and failures.</param>
    /// <param name="children">The actual retained logical enumerator.</param>
    private sealed class TerminalChildren(TerminalLogicalHost owner, IEnumerator children) : IEnumerator, IDisposable
    {
        /// <summary>Records whether Current is at its failing terminal item.</summary>
        private bool _terminal;

        /// <inheritdoc/>
        public object Current
        {
            get
            {
                if (_terminal)
                {
                    throw owner.CurrentFailure;
                }

                owner.ChildReads++;
                return children.Current;
            }
        }

        /// <inheritdoc/>
        public bool MoveNext()
        {
            if (children.MoveNext())
            {
                return true;
            }

            if (!owner.FailCurrent || _terminal)
            {
                return false;
            }

            _terminal = true;
            return true;
        }

        /// <inheritdoc/>
        public void Reset() => children.Reset();

        /// <inheritdoc/>
        public void Dispose()
        {
            owner.Disposed = true;
            (children as IDisposable)?.Dispose();
            owner.DuringDispose?.Invoke();
        }
    }
}
