// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks retirement while an application's event add accessor is still running.</summary>
public sealed class BindingRegistrationReentryTests
{
    /// <summary>The valid source leaf value.</summary>
    private const string SourceText = "registered-value";

    /// <summary>Checks registration returns without retained INPC or dependency-property channels after retirement.</summary>
    /// <param name="storeAfterCallback">Whether the producer stores its handler after application reentry.</param>
    /// <param name="throwFromBoth">Whether the add and deferred remove accessors both throw.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RetiringRegistrationReleasesBothRealChannels(bool storeAfterCallback, bool throwFromBoth)
    {
        var original = new DualProducer();
        var source = new Root { Child = original };
        var target = new TextBlock();
        BindingBase definition = new Binding("Child.Text") { Source = source };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var initial = target.Text;
        var originalSubscribers = original.Subscribers;
        var callbackCalls = 0;
        var next = new DualProducer
        {
            StoreAfterCallback = storeAfterCallback,
            ThrowFromBoth = throwFromBoth,
            OnAdd = () =>
            {
                callbackCalls++;
                BindingOperations.ClearBinding(target, TextBlock.TextProperty);
            },
        };
        var failure = Capture(() => source.Child = next);
        var retained = next.Subscribers;
        var retainedPropertyObservers = next.PropertyObservers;
        var repeated = Capture(expression.Dispose);
        await Assert.That(initial).IsEqualTo(SourceText);
        await Assert.That(originalSubscribers).IsEqualTo(1);
        await Assert.That(callbackCalls).IsEqualTo(1);
        await Assert.That(next.Adds).IsEqualTo(1);
        await Assert.That(next.Removes).IsEqualTo(1);
        await Assert.That(retained).IsEqualTo(0);
        await Assert.That(retainedPropertyObservers).IsEqualTo(0);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(original.Subscribers).IsEqualTo(0);
        await Assert.That(repeated).IsNull();
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsNull();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
        await Assert.That(failure).IsSameReferenceAs(throwFromBoth ? next.AddFailure : null);
    }

    /// <summary>Captures the original observable application failure.</summary>
    /// <param name="operation">The real source notification operation.</param>
    /// <returns>The same original exception or null.</returns>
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

    /// <summary>Provides an actually notified intermediate owner replacement.</summary>
    private sealed class Root : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the observed child.</summary>
        public DualProducer Child
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Child)));
            }
        } = null!;

        /// <summary>Gets the actual retained root handler count.</summary>
        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;
    }

    /// <summary>Offers both notification channels and stores a real handler in either application-controlled order.</summary>
    private sealed class DualProducer : DependencyObject, INotifyPropertyChanged
    {
        /// <summary>Identifies the actual source dependency property.</summary>
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(DualProducer), new(SourceText));

        /// <summary>The genuinely retained notification handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                if (!StoreAfterCallback)
                {
                    _handlers += value;
                }

                OnAdd?.Invoke();
                if (StoreAfterCallback)
                {
                    _handlers += value;
                }

                if (!ThrowFromBoth)
                {
                    return;
                }

                throw AddFailure;
            }

            remove
            {
                _handlers -= value;
                Removes++;
                if (!ThrowFromBoth)
                {
                    return;
                }

                throw RemoveFailure;
            }
        }

        /// <summary>Gets the original producer add failure.</summary>
        public InvalidOperationException AddFailure { get; } = new("original registration failure");

        /// <summary>Gets the secondary deferred remove failure.</summary>
        public InvalidOperationException RemoveFailure { get; } = new("secondary deferred removal failure");

        /// <summary>Gets whether storage occurs after the application callback.</summary>
        public bool StoreAfterCallback { get; init; }

        /// <summary>Gets whether both application event accessors fail.</summary>
        public bool ThrowFromBoth { get; init; }

        /// <summary>Gets the actual application callback.</summary>
        public Action? OnAdd { get; init; }

        /// <summary>Gets the actual add accessor count.</summary>
        public int Adds { get; private set; }

        /// <summary>Gets the actual remove accessor count.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets the actual retained handler count.</summary>
        public int Subscribers => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets the source property value.</summary>
        public string Text => (string)GetValue(TextProperty)!;

        /// <summary>Gets the genuinely retained source dependency-property observers.</summary>
        public int PropertyObservers
        {
            get
            {
                var store = typeof(DependencyObject).GetField("_properties", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this);
                return store is null ? 0 : ((Array)store.GetType().GetField("_subscribers", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(store)!).Length;
            }
        }
    }
}
