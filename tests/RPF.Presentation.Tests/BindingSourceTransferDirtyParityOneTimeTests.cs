// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks OneTime source observation and refresh behavior against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityOneTimeTests
{
    /// <summary>The number of reads and conversions after an explicit refresh.</summary>
    private const int ExplicitRefreshCount = 2;

    /// <summary>The initial assignment and getter each emit a notification.</summary>
    private const int GetterNotificationCount = 2;

    /// <summary>The first collection item value.</summary>
    private const string FirstItemValue = "item-one";

    /// <summary>The second collection item value.</summary>
    private const string SecondItemValue = "item-two";

    /// <summary>A OneTime binding snapshots without subscribing and refreshes only on explicit transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OneTimeSnapshotIgnoresNotificationsAndExplicitUpdateTargetRefreshes()
    {
        var result = await OnTargetThread(static () =>
        {
            var source = new NotifyingSource { Value = "initial" };
            var converter = new CountingConverter();
            var target = new TextBlock();
            var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(NotifyingSource.Value))
            {
                Source = source,
                Mode = BindingMode.OneTime,
                Converter = converter,
            });
            Settle();
            var initialized = (target.Text, source.Gets, source.Adds, source.Removes, converter.Calls);
            source.Value = "changed";
            Settle();
            var notified = (target.Text, source.Gets, source.Adds, source.Removes, converter.Calls);
            expression.UpdateTarget();
            Settle();
            return (initialized, notified, target.Text, source.Gets, source.Adds, source.Removes, converter.Calls);
        });

        await Assert.That(result.initialized.Text).IsEqualTo("initial|converted");
        await Assert.That(result.initialized.Gets).IsEqualTo(1);
        await Assert.That(result.initialized.Adds).IsEqualTo(0);
        await Assert.That(result.initialized.Removes).IsEqualTo(0);
        await Assert.That(result.notified.Text).IsEqualTo("initial|converted");
        await Assert.That(result.notified.Gets).IsEqualTo(1);
        await Assert.That(result.notified.Adds).IsEqualTo(0);
        await Assert.That(result.notified.Removes).IsEqualTo(0);
        await Assert.That(result.notified.Calls).IsEqualTo(1);
        await Assert.That(result.Text).IsEqualTo("changed|converted");
        await Assert.That(result.Gets).IsEqualTo(ExplicitRefreshCount);
        await Assert.That(result.Adds).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(0);
        await Assert.That(result.Calls).IsEqualTo(ExplicitRefreshCount);
    }

    /// <summary>A notification raised by a getter does not reenter a OneTime source transfer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GetterNotificationDoesNotCauseAnotherReadOrConversion()
    {
        var result = await OnTargetThread(static () =>
        {
            var source = new NotifyingSource { Value = "initial", RaiseDuringGet = true };
            var converter = new CountingConverter();
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(NotifyingSource.Value))
            {
                Source = source,
                Mode = BindingMode.OneTime,
                Converter = converter,
            });
            Settle();
            return (target.Text, source.Gets, source.Adds, source.Removes, source.Notifications, converter.Calls);
        });

        await Assert.That(result.Text).IsEqualTo("getter|converted");
        await Assert.That(result.Gets).IsEqualTo(1);
        await Assert.That(result.Adds).IsEqualTo(0);
        await Assert.That(result.Removes).IsEqualTo(0);
        await Assert.That(result.Notifications).IsEqualTo(GetterNotificationCount);
        await Assert.That(result.Calls).IsEqualTo(1);
    }

    /// <summary>OneTime nested paths snapshot once without subscribing to root or leaf changes.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedPathIgnoresRootAndLeafChangesWithoutSubscribing()
    {
        var result = await OnTargetThread(static () =>
        {
            var firstLeaf = new NestedLeaf("nested-initial");
            var root = new NestedRoot(firstLeaf);
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("Node.Value") { Source = root, Mode = BindingMode.OneTime });
            Settle();
            firstLeaf.Value = "leaf-changed";
            var replacementLeaf = new NestedLeaf("root-replaced");
            root.Node = replacementLeaf;
            Settle();
            return (target.Text, rootGets: root.Gets, rootAdds: root.Adds, rootRemoves: root.Removes,
                leafGets: firstLeaf.Gets, leafAdds: firstLeaf.Adds, leafRemoves: firstLeaf.Removes,
                replacementGets: replacementLeaf.Gets, replacementAdds: replacementLeaf.Adds, replacementRemoves: replacementLeaf.Removes);
        });

        await Assert.That(result.Text).IsEqualTo("nested-initial");
        await Assert.That(result.rootGets).IsEqualTo(1);
        await Assert.That(result.rootAdds).IsEqualTo(0);
        await Assert.That(result.rootRemoves).IsEqualTo(0);
        await Assert.That(result.leafGets).IsEqualTo(1);
        await Assert.That(result.leafAdds).IsEqualTo(0);
        await Assert.That(result.leafRemoves).IsEqualTo(0);
        await Assert.That(result.replacementGets).IsEqualTo(0);
        await Assert.That(result.replacementAdds).IsEqualTo(0);
        await Assert.That(result.replacementRemoves).IsEqualTo(0);
    }

    /// <summary>Replacing the inherited data context initiates a fresh OneTime snapshot.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DataContextReplacementRefreshesSnapshotWithoutSourceSubscriptions()
    {
        var result = await OnTargetThread(static () =>
        {
            var first = new NotifyingSource { Value = "first" };
            var second = new NotifyingSource { Value = "second" };
            var target = new TextBlock { DataContext = first };
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(NotifyingSource.Value)) { Mode = BindingMode.OneTime });
            Settle();
            var initial = target.Text;
            target.DataContext = second;
            Settle();
            return (initial, target.Text, firstGets: first.Gets, firstAdds: first.Adds, firstRemoves: first.Removes,
                secondGets: second.Gets, secondAdds: second.Adds, secondRemoves: second.Removes);
        });

        await Assert.That(result.initial).IsEqualTo("first");
        await Assert.That(result.Text).IsEqualTo("second");
        await Assert.That(result.firstGets).IsEqualTo(1);
        await Assert.That(result.firstAdds).IsEqualTo(0);
        await Assert.That(result.firstRemoves).IsEqualTo(0);
        await Assert.That(result.secondGets).IsEqualTo(1);
        await Assert.That(result.secondAdds).IsEqualTo(0);
        await Assert.That(result.secondRemoves).IsEqualTo(0);
    }

    /// <summary>Collection view currency movement refreshes a OneTime current-item path.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewCurrencyMovementRefreshesCurrentItemSnapshot()
    {
        var result = await OnTargetThread(static () =>
        {
            var items = new ObservableCollection<NestedLeaf> { new(FirstItemValue), new(SecondItemValue) };
            var view = CollectionViewSource.GetDefaultView(items);
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(NestedLeaf.Value)) { Source = view, Mode = BindingMode.OneTime });
            Settle();
            var initial = target.Text;
            var moved = view.MoveCurrentToPosition(1);
            Settle();
            return (initial, moved, target.Text, current: ((NestedLeaf)view.CurrentItem!).Value);
        });

        await Assert.That(result.initial).IsEqualTo(FirstItemValue);
        await Assert.That(result.moved).IsTrue();
        await Assert.That(result.Text).IsEqualTo(SecondItemValue);
        await Assert.That(result.current).IsEqualTo(SecondItemValue);
    }

    /// <summary>Currency movement refreshes a snapshot even when the current item does not notify.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollectionViewCurrencyMovementRefreshesPlainCurrentItem()
    {
        var result = await OnTargetThread(static () =>
        {
            var items = new ObservableCollection<PlainLeaf> { new(FirstItemValue), new(SecondItemValue) };
            var view = CollectionViewSource.GetDefaultView(items);
            var converter = new CountingConverter();
            var target = new TextBlock();
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(PlainLeaf.Value))
            {
                Source = view,
                Mode = BindingMode.OneTime,
                Converter = converter,
            });
            Settle();
            var initial = target.Text;
            var moved = view.MoveCurrentToPosition(1);
            Settle();
            return (initial, moved, target.Text, converter.Calls);
        });

        await Assert.That(result.initial).IsEqualTo("item-one|converted");
        await Assert.That(result.moved).IsTrue();
        await Assert.That(result.Text).IsEqualTo("item-two|converted");
        await Assert.That(result.Calls).IsEqualTo(ExplicitRefreshCount);
    }

    /// <summary>Completes deferred native binding setup; RPF setup is synchronous.</summary>
    private static void Settle()
    {
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#else
        // RPF binding setup is synchronous, so no dispatcher work is needed.
#endif
    }

    /// <summary>Runs native WPF operations on an STA; RPF operations run on the caller.</summary>
    /// <typeparam name="T">The operation result type.</typeparam>
    /// <param name="action">The operation to run.</param>
    /// <returns>The captured result.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action()); }
            catch (Exception exception) { completion.SetException(exception); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Counts source property getter and event subscription activity.</summary>
    private sealed class NotifyingSource : INotifyPropertyChanged
    {
        /// <summary>The subscribers receiving property changes.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _handlers += value;
            }
            remove
            {
                Removes++;
                _handlers -= value;
            }
        }

        /// <summary>Gets the number of value reads.</summary>
        public int Gets { get; private set; }

        /// <summary>Gets the number of event additions.</summary>
        public int Adds { get; private set; }

        /// <summary>Gets the number of event removals.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets the number of emitted notifications.</summary>
        public int Notifications { get; private set; }

        /// <summary>Gets or sets whether the getter emits one notification.</summary>
        public bool RaiseDuringGet { get; set; }

        /// <summary>Gets or sets the source value.</summary>
        public string Value
        {
            get
            {
                Gets++;
                if (RaiseDuringGet)
                {
                    RaiseDuringGet = false;
                    field = "getter";
                    Raise();
                }

                return field;
            }
            set
            {
                field = value;
                Raise();
            }
        } = string.Empty;

        /// <summary>Raises a value change notification.</summary>
        private void Raise()
        {
            Notifications++;
            _handlers?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    /// <summary>Counts value conversions.</summary>
    private sealed class CountingConverter : IValueConverter
    {
        /// <summary>Gets the number of forward conversions.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc />
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Calls++;
            return $"{value}|converted";
        }

        /// <inheritdoc />
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>A plain source item without change notification.</summary>
    /// <param name="value">The item value.</param>
    private sealed class PlainLeaf(string value)
    {
        /// <summary>Gets the item value.</summary>
        public string Value { get; } = value;
    }

    /// <summary>A notifying nested path root.</summary>
    /// <param name="node">The initial nested leaf.</param>
    private sealed class NestedRoot(NestedLeaf node) : INotifyPropertyChanged
    {
        /// <summary>The subscribers receiving property changes.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _handlers += value;
            }
            remove
            {
                Removes++;
                _handlers -= value;
            }
        }

        /// <summary>Gets path getter count.</summary>
        public int Gets { get; private set; }

        /// <summary>Gets event addition count.</summary>
        public int Adds { get; private set; }

        /// <summary>Gets event removal count.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets or sets the nested leaf.</summary>
        public NestedLeaf Node
        {
            get
            {
                Gets++;
                return field;
            }
            set
            {
                field = value;
                _handlers?.Invoke(this, new PropertyChangedEventArgs(nameof(Node)));
            }
        } = node;
    }

    /// <summary>A notifying nested path leaf.</summary>
    /// <param name="value">The initial leaf value.</param>
    private sealed class NestedLeaf(string value) : INotifyPropertyChanged
    {
        /// <summary>The subscribers receiving property changes.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                Adds++;
                _handlers += value;
            }
            remove
            {
                Removes++;
                _handlers -= value;
            }
        }

        /// <summary>Gets path getter count.</summary>
        public int Gets { get; private set; }

        /// <summary>Gets event addition count.</summary>
        public int Adds { get; private set; }

        /// <summary>Gets event removal count.</summary>
        public int Removes { get; private set; }

        /// <summary>Gets or sets the leaf value.</summary>
        public string Value
        {
            get
            {
                Gets++;
                return field;
            }
            set
            {
                field = value;
                _handlers?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = value;
    }
}
