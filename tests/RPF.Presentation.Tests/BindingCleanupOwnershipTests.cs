// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks actual retained target resources after a producer's removal callback fails.</summary>
public sealed class BindingCleanupOwnershipTests
{
    /// <summary>The transferred source value.</summary>
    private const double BoundOpacity = 0.6;

    /// <summary>Checks retirement attempts every owned release and severs state before producer callbacks.</summary>
    /// <param name="reenter">Whether the producer reenters public disposal before throwing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ThrowingProducerRemovalReleasesTargetObserversAndFocusHandlers(bool reenter)
    {
        var source = new Producer();
        var target = new Control();
        var observersBefore = CountPropertyObservers(target);
        var focusBefore = CountFocusHandlers(target);
        BindingBase definition = new Binding(nameof(Producer.Number))
        {
            Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus,
        };
        var expression = target.SetBinding(UIElement.OpacityProperty, definition);
        var transferred = target.Opacity;
        var observersAttached = CountPropertyObservers(target);
        var focusAttached = CountFocusHandlers(target);
        var severedBeforeCallback = false;
        source.OnRemove = () =>
        {
            severedBeforeCallback = typeof(BindingExpression).GetField("_targetSubscription", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(expression) is null;
            if (!reenter)
            {
                return;
            }

            expression.Dispose();
        };
        var failure = Capture(() => BindingOperations.ClearBinding(target, UIElement.OpacityProperty));
        var observersAfter = CountPropertyObservers(target);
        var focusAfter = CountFocusHandlers(target);
        var repeated = Capture(expression.Dispose);
        BindingOperations.ClearBinding(target, UIElement.OpacityProperty);
        await Assert.That(transferred).IsEqualTo(BoundOpacity);
        await Assert.That(observersAttached).IsEqualTo(observersBefore + 1);
        await Assert.That(focusAttached).IsEqualTo(focusBefore + 1);
        await Assert.That(failure).IsSameReferenceAs(source.Failure);
        await Assert.That(observersAfter).IsEqualTo(observersBefore);
        await Assert.That(focusAfter).IsEqualTo(focusBefore);
        await Assert.That(severedBeforeCallback).IsTrue();
        await Assert.That(repeated).IsNull();
        await Assert.That(source.Removes).IsEqualTo(1);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(target.GetBindingExpression(UIElement.OpacityProperty)).IsNull();
    }

    /// <summary>Counts genuinely registered property observers instead of relying on detached callback no-ops.</summary>
    /// <param name="target">The actual bound target.</param>
    /// <returns>The number of retained property-store subscriptions.</returns>
    private static int CountPropertyObservers(DependencyObject target)
    {
        var store = typeof(DependencyObject).GetField("_properties", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target);
        return store is null ? 0 : ((Array)store.GetType().GetField("_subscribers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!).Length;
    }

    /// <summary>Counts the actual typed routed-event registrations retained by the target.</summary>
    /// <param name="target">The actual bound target.</param>
    /// <returns>The number of retained LostFocus registrations.</returns>
    private static int CountFocusHandlers(UIElement target)
    {
        var handlers = (System.Collections.IDictionary)typeof(UIElement).GetField("_typedHandlers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(target)!;
        return handlers[UIElement.LostKeyboardFocusEvent] is System.Collections.ICollection registrations ? registrations.Count : 0;
    }

    /// <summary>Captures the original observable public failure.</summary>
    /// <param name="operation">The real public operation.</param>
    /// <returns>The same exception or null.</returns>
    private static Exception? Capture(Action operation)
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

    /// <summary>Removes its real source handler before invoking and throwing from application cleanup code.</summary>
    private sealed class Producer : INotifyPropertyChanged
    {
        /// <summary>The genuinely retained source handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove
            {
                _handlers -= value;
                Removes++;
                OnRemove?.Invoke();
                throw Failure;
            }
        }

        /// <summary>Gets the exact producer cleanup failure.</summary>
        public InvalidOperationException Failure { get; } = new("original binding producer removal failure");

        /// <summary>Gets or sets application code invoked during real source retirement.</summary>
        public Action? OnRemove { get; set; }

        /// <summary>Gets the actual retained producer subscription count.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the actual source removal count.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets or sets the bound source value.</summary>
        public double Number { get; set; } = BoundOpacity;
    }
}
