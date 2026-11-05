// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks bounded relative transfers against application getters and subscription accessors.</summary>
[NotInParallel]
public sealed class RelativeSourceGetterReentryTests
{
    /// <summary>The original source value.</summary>
    private const double OriginalValue = 17;

    /// <summary>The nested winner's source value.</summary>
    private const double WinnerValue = 53;

    /// <summary>A later notification proving the winner still owns its subscription.</summary>
    private const double LaterValue = 61;

    /// <summary>The existing defensive target-transfer pass limit.</summary>
    private const int TransferLimit = 32;

    /// <summary>The relative two-layer property path.</summary>
    private const string SourcePath = $"{nameof(SourceOwner.Node)}.{nameof(SourceNode.Value)}";

    /// <summary>Checks getter reparenting retains the attached ancestor and its subscription.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoLayerGetterReparentingRetainsAttachedAncestor()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        original.OnRead = () => Move(first, second, target);
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        await Assert.That(winner.ReadCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        await Assert.That(original.SubscriberCount).IsEqualTo(1);
        winner.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        original.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        expression.Dispose();
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Checks removal reparenting keeps the replacement leaf on the attached ancestor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemovalCallbackRetainsAttachedAncestorReplacementSubscription()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        var replacement = new SourceNode { Value = LaterValue };
        first.Node = replacement;
        original.OnRemove = () => Move(first, second, target);
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(replacement.SubscriberCount).IsEqualTo(1);
        winner.Write(WinnerValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        replacement.Write(OriginalValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        expression.Dispose();
        await Assert.That(replacement.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Checks replacing a binding inside its active getter cannot revive the retired expression.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterDisposalKeepsReplacementExpression()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var owner = new SourceOwner { Node = original, Child = target };
        var expression = Attach(target);
        BindingExpressionBase? replacement = null;
        original.OnRead = () =>
        {
            expression.Dispose();
            replacement = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(SourceNode.Value)) { Source = winner });
        };
        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(WinnerValue);
        await Assert.That(target.GetBindingExpression(FrameworkElement.HeightProperty)).IsSameReferenceAs(replacement);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        winner.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        target.GetBindingExpression(FrameworkElement.HeightProperty)?.Dispose();
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        GC.KeepAlive(owner);
    }

    /// <summary>A failed getter retains the original ancestor and recovers through its notification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GetterFailurePreservesOriginalAncestorSubscription()
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        var expected = new InvalidOperationException("original getter failure");
        original.OnRead = () =>
        {
            Move(first, second, target);
            throw expected;
        };
        expression.UpdateTarget();
        await Assert.That(double.IsNaN(target.Height)).IsTrue();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(original.SubscriberCount).IsEqualTo(1);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        winner.Write(LaterValue);
        await Assert.That(double.IsNaN(target.Height)).IsTrue();
        original.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        expression.Dispose();
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Tree changes preserve source identity until the binding is cleared and attached again.</summary>
    /// <param name="remove">Whether the target is removed instead of moved to the second ancestor.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task TreeChangesRetainAncestorUntilReattachment(bool remove)
    {
        var target = new Border();
        var original = new SourceNode { Value = OriginalValue };
        var winner = new SourceNode { Value = WinnerValue };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        var expression = Attach(target);
        first.Child = null;
        if (!remove)
        {
            second.Child = target;
        }

        expression.UpdateTarget();
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        await Assert.That(original.SubscriberCount).IsEqualTo(1);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        winner.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        original.Write(LaterValue);
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
        var replacement = Attach(target);
        await Assert.That(replacement.Status).IsEqualTo(remove ? BindingStatus.PathError : BindingStatus.Active);
        if (remove)
        {
            await Assert.That(double.IsNaN(target.Height)).IsTrue();
        }
        else
        {
            await Assert.That(target.Height).IsEqualTo(LaterValue);
            await Assert.That(winner.SubscriberCount).IsEqualTo(1);
        }

        replacement.Dispose();
        await Assert.That(original.SubscriberCount).IsEqualTo(0);
        await Assert.That(winner.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>A context property unrelated to the explicit ancestor cannot re-read its getter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataContextChangesDoNotRefreshExplicitAncestor()
    {
        var target = new Border();
        var source = new SourceNode { Value = OriginalValue };
        var owner = new SourceOwner { Node = source, Child = target };
        var expression = Attach(target);
        var reads = source.ReadCount;
        owner.DataContext = new();
        target.DataContext = new();
        await Assert.That(source.ReadCount).IsEqualTo(reads);
        await Assert.That(target.Height).IsEqualTo(OriginalValue);
        expression.Dispose();
        await Assert.That(source.SubscriberCount).IsEqualTo(0);
    }

    /// <summary>Retains the existing finite bound when conversion continuously requests another source transfer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContinuouslyRequeuedTransferRetainsExistingBound()
    {
        var target = new Border();
        var owner = new Border { Width = OriginalValue, Child = target };
        var converter = new RequeueConverter();
        var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(FrameworkElement.Width))
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Border), 1), Converter = converter,
        });
        converter.Calls = 0;
        converter.OnConvert = () => owner.Width++;
        await Assert.That(() => owner.Width = WinnerValue).Throws<InvalidOperationException>();
        await Assert.That(converter.Calls).IsEqualTo(TransferLimit);
        converter.OnConvert = null;
        owner.Width = LaterValue;
        await Assert.That(target.Height).IsEqualTo(LaterValue);
        expression.Dispose();
    }

    /// <summary>Attaches the same real ancestor path in each callback control.</summary>
    /// <param name="target">The target receiving the relative expression.</param>
    /// <returns>The attached expression.</returns>
    private static BindingExpressionBase Attach(Border target) => target.SetBinding(FrameworkElement.HeightProperty, new Binding(SourcePath)
    {
        RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceOwner), 1),
    });

    /// <summary>Moves through actual child ownership commits.</summary>
    /// <param name="first">The original ancestor.</param>
    /// <param name="second">The nested winner ancestor.</param>
    /// <param name="target">The child being moved.</param>
    private static void Move(SourceOwner first, SourceOwner second, Border target)
    {
        first.Child = null;
        second.Child = target;
    }

    /// <summary>Exposes the first ordinary CLR path segment on an actual ancestor.</summary>
    private sealed class SourceOwner : Border
    {
        /// <summary>Gets or sets the second path owner.</summary>
        public SourceNode Node { get; set; } = new();
    }

    /// <summary>Provides observable source accessors with application callbacks.</summary>
    private sealed class SourceNode : INotifyPropertyChanged
    {
        /// <summary>Stores the real path notification handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove
            {
                _handlers -= value;
                var callback = OnRemove;
                OnRemove = null;
                callback?.Invoke();
            }
        }

        /// <summary>Gets or sets the source value without introducing a synthetic notification.</summary>
        public double Value
        {
            get
            {
                ReadCount++;
                var captured = field;
                var callback = OnRead;
                OnRead = null;
                callback?.Invoke();
                return captured;
            }

            set;
        }

        /// <summary>Gets the number of real getter calls.</summary>
        internal int ReadCount { get; private set; }

        /// <summary>Gets the current application event subscription count.</summary>
        internal int SubscriberCount => _handlers?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the next getter callback.</summary>
        internal Action? OnRead { get; set; }

        /// <summary>Gets or sets the next removal callback.</summary>
        internal Action? OnRemove { get; set; }

        /// <summary>Raises a real source notification after updating its value.</summary>
        /// <param name="value">The new observable value.</param>
        internal void Write(double value)
        {
            Value = value;
            _handlers?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Uses real source writes to request another pass from target conversion.</summary>
    private sealed class RequeueConverter : IValueConverter
    {
        /// <summary>Gets or sets the invocation counter.</summary>
        internal int Calls { get; set; }

        /// <summary>Gets or sets the conversion callback.</summary>
        internal Action? OnConvert { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            Calls++;
            OnConvert?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}
