// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks real collection scheduling and private relative-consumer reconciliation.</summary>
[NotInParallel]
public sealed class RelativeSourceNotificationTests
{
    /// <summary>The original source value.</summary>
    private const double OriginalValue = 17;

    /// <summary>The replacement source value.</summary>
    private const double WinnerValue = 53;

    /// <summary>The realization extent.</summary>
    private const double LayoutExtent = 200;

    /// <summary>The first consumer label.</summary>
    private const string First = "first";

    /// <summary>The second consumer label.</summary>
    private const string Second = "second";

    /// <summary>The external observer label.</summary>
    private const string External = "external";

    /// <summary>The bounded foreign-thread wait.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>The actual private registration type, rather than a name-only approximation.</summary>
    private static readonly Type RegistrationType = typeof(ItemsControl).GetNestedType("RelativeSourceRegistration", BindingFlags.NonPublic)!;

    /// <summary>The actual product registration entry point used by internal scheduling controls.</summary>
    private static readonly MethodInfo RegisterMethod = typeof(ItemsControl).GetMethod("RegisterRelativeSource", BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>The actual committed-realization delivery entry point.</summary>
    private static readonly MethodInfo NotifyMethod = typeof(ItemsControl).GetMethod("NotifyRelativeSourceContextChanged", BindingFlags.NonPublic | BindingFlags.Instance)!;

    /// <summary>Checks a real binding adds one public scheduling registration and disposal removes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedBindingHasPositiveRegistrationCountAndDetaches()
    {
        var owner = CreateOwner(out var target);
        var before = CountRegistrations(owner);
        var expression = Bind(target, FrameworkElement.HeightProperty, new RecordingConverter([], "attached"));
        await Assert.That(CountRegistrations(owner)).IsEqualTo(before + 1);
        expression.Dispose();
        await Assert.That(CountRegistrations(owner)).IsEqualTo(before);
    }

    /// <summary>Retains the external callback before a later relative failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuccessfulRelativeThenExternalThenFailurePreservesPublicOrder()
    {
        var owner = CreateOwner(out var target);
        var log = new List<string>();
        var first = new RecordingConverter(log, First);
        var firstBinding = Bind(target, FrameworkElement.WidthProperty, first);
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => log.Add(External);
        var expected = new InvalidOperationException("second relative failure");
        var second = new RecordingConverter(log, Second);
        var secondBinding = Bind(target, FrameworkElement.HeightProperty, second);
        log.Clear();
        second.Failure = expected;
        var actual = await Assert.That(() => owner.Items[0] = new Border { Width = WinnerValue }).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(string.Join(',', log)).IsEqualTo("first,external,second");
        await Assert.That(target.Width).IsEqualTo(WinnerValue);
        firstBinding.Dispose();
        secondBinding.Dispose();
    }

    /// <summary>Reconciles a later binding without resuming stopped public dispatch.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FirstFailureReconcilesLaterRelativeButStopsExternalCallback()
    {
        var owner = CreateOwner(out var target);
        var log = new List<string>();
        var first = new RecordingConverter(log, First);
        var firstBinding = Bind(target, FrameworkElement.WidthProperty, first);
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => log.Add(External);
        var secondBinding = Bind(target, FrameworkElement.HeightProperty, new RecordingConverter(log, Second));
        log.Clear();
        var expected = new InvalidOperationException("first relative failure");
        first.Failure = expected;
        var actual = await Assert.That(() => owner.Items[0] = new Border { Width = WinnerValue }).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(string.Join(',', log)).IsEqualTo("first,second");
        await Assert.That(target.Height).IsEqualTo(WinnerValue);
        firstBinding.Dispose();
        secondBinding.Dispose();
    }

    /// <summary>Preserves the original failure when independent private reconciliation also fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecondaryFailureCannotMaskOriginalOrPreventRemainingConsumer()
    {
        var owner = new ItemsControl();
        var log = new List<string>();
        var firstError = new InvalidOperationException("original");
        using var first = Register(owner, (_, _) =>
        {
            log.Add(First);
            throw firstError;
        });
        using var second = Register(owner, (_, _) =>
        {
            log.Add(Second);
            throw new InvalidOperationException("secondary");
        });
        using var third = Register(owner, (_, _) => log.Add("third"));
        var actual = await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(firstError);
        await Assert.That(string.Join(',', log)).IsEqualTo("first,second,third");
        await Assert.That(owner.Items.Count).IsEqualTo(1);
    }

    /// <summary>Excludes a subscription created by an earlier public callback from the entry snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryCutoffExcludesLateRegistrationFromFailureDrain()
    {
        var owner = new ItemsControl();
        var log = new List<string>();
        IDisposable? late = null;
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) => late ??= Register(owner, (_, _) => log.Add("late"));
        using var first = Register(owner, (_, _) =>
        {
            log.Add(First);
            throw new InvalidOperationException(First);
        });
        await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(string.Join(',', log)).IsEqualTo(First);
        late?.Dispose();
    }

    /// <summary>Captures membership before the owner's virtual item-change hook executes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OwnerHookCannotAdmitLateRegistrationToCurrentFailureDrain()
    {
        var owner = new HookOwner();
        var lateCalls = 0;
        IDisposable? late = null;
        owner.OnChange = () => late ??= Register(owner, (_, _) => lateCalls++);
        using var first = Register(owner, static (_, _) => throw new InvalidOperationException(First));
        await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(lateCalls).IsEqualTo(0);
        late?.Dispose();
    }

    /// <summary>Does not let a stale multicast entry dispatch a replacement registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RemoveAndReaddReceiverDoesNotReviveOldDelegateIdentity()
    {
        var owner = new ItemsControl();
        var calls = 0;
        EventHandler receiver = (_, _) => calls++;
        IDisposable? current = null;
        var replace = true;
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) =>
        {
            if (!replace)
            {
                return;
            }

            replace = false;
            current?.Dispose();
            current = Register(owner, receiver);
        };
        current = Register(owner, receiver);
        _ = owner.Items.Add(new());
        await Assert.That(calls).IsEqualTo(0);
        _ = owner.Items.Add(new());
        await Assert.That(calls).IsEqualTo(1);
        current.Dispose();
    }

    /// <summary>Does not invoke a later subscription retired by the failing consumer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureDrainSkipsRetiredRegistration()
    {
        var owner = new ItemsControl();
        var calls = 0;
        IDisposable? later = null;
        using var first = Register(owner, (_, _) =>
        {
            later?.Dispose();
            throw new InvalidOperationException(First);
        });
        later = Register(owner, (_, _) => calls++);
        await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Does not replay a successful earlier registration during an error drain.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailureDrainDoesNotReplayEarlierSuccess()
    {
        var owner = new ItemsControl();
        var calls = 0;
        using var first = Register(owner, (_, _) => calls++);
        using var second = Register(owner, static (_, _) => throw new InvalidOperationException(Second));
        await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Restoring an outer frame does not restore its superseded revision authority.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedCommittedRevisionPreventsOuterListenerRevival()
    {
        var owner = new ItemsControl();
        var log = new List<string>();
        var nested = false;
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) =>
        {
            if (nested)
            {
                return;
            }

            nested = true;
            NotifyCommitted(owner);
        };
        using var first = Register(owner, (_, _) => log.Add(First));
        using var second = Register(owner, (_, _) => log.Add(Second));
        _ = owner.Items.Add(new());
        await Assert.That(string.Join(',', log)).IsEqualTo("first,second");
    }

    /// <summary>Restores the frame after an earlier public error without treating it as a relative failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EarlierPublicFailureStopsRelativeDeliveryAndNextNotificationRecovers()
    {
        var owner = new ItemsControl();
        var expected = new InvalidOperationException(External);
        var fail = true;
        var calls = 0;
        ((System.Collections.Specialized.INotifyCollectionChanged)owner.Items).CollectionChanged += (_, _) =>
        {
            if (!fail)
            {
                return;
            }

            throw expected;
        };
        using var registration = Register(owner, (_, _) => calls++);
        var actual = await Assert.That(() => owner.Items.Add(new())).Throws<InvalidOperationException>();
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(calls).IsEqualTo(0);
        fail = false;
        _ = owner.Items.Add(new());
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Checks private registration entry points retain owner affinity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ForeignThreadRegistrationAndDisposalPreserveOwnerState()
    {
        var owner = new ItemsControl();
        var calls = 0;
        using var registration = Register(owner, (_, _) => calls++);
        Exception? registerError = null;
        Exception? removeError = null;
        var thread = new Thread(() =>
        {
            try
            {
                _ = Register(owner, static (_, _) => { });
            }
            catch (Exception error)
            {
                registerError = error;
            }

            try
            {
                registration.Dispose();
            }
            catch (Exception error)
            {
                removeError = error;
            }
        });
        thread.Start();
        await Assert.That(thread.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds))).IsTrue();
        await Assert.That(registerError).IsTypeOf<InvalidOperationException>();
        await Assert.That(removeError).IsTypeOf<InvalidOperationException>();
        _ = owner.Items.Add(new());
        await Assert.That(calls).IsEqualTo(1);
    }

    /// <summary>Creates an actual realized previous-data relationship.</summary>
    /// <param name="target">The second occurrence container.</param>
    /// <returns>The realized owner.</returns>
    private static ItemsControl CreateOwner(out Border target)
    {
        target = new();
        var owner = new ItemsControl();
        _ = owner.Items.Add(new Border { Width = OriginalValue });
        _ = owner.Items.Add(target);
        owner.Measure(new(LayoutExtent, LayoutExtent));
        return owner;
    }

    /// <summary>Attaches an actual previous-data binding.</summary>
    /// <param name="target">The target container.</param>
    /// <param name="property">The bound target property.</param>
    /// <param name="converter">The application converter.</param>
    /// <returns>The live binding expression.</returns>
    private static BindingExpressionBase Bind(Border target, DependencyProperty property, IValueConverter converter) => target.SetBinding(property, new Binding(nameof(FrameworkElement.Width))
    {
        RelativeSource = RelativeSource.PreviousData, Converter = converter,
    });

    /// <summary>Counts the actual collection-view scheduling registrations, excluding ordinary owner observers.</summary>
    /// <param name="owner">The occurrence owner.</param>
    /// <returns>The number of registered relative consumers.</returns>
    private static int CountRegistrations(ItemsControl owner)
    {
        var handlers = (Delegate?)typeof(CollectionView).GetField("CollectionChanged", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(owner.Items);
        var count = 0;
        foreach (var handler in handlers?.GetInvocationList() ?? [])
        {
            if (handler.Target?.GetType() == RegistrationType)
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>Invokes the actual internal registration without changing product visibility.</summary>
    /// <param name="owner">The occurrence owner.</param>
    /// <param name="handler">The scheduling receiver.</param>
    /// <returns>The actual product registration.</returns>
    private static IDisposable Register(ItemsControl owner, EventHandler handler) => RegisterMethod.CreateDelegate<Func<EventHandler, IDisposable>>(owner)(handler);

    /// <summary>Invokes the actual post-realization producer for an internal nested-frame control.</summary>
    /// <param name="owner">The committed occurrence owner.</param>
    private static void NotifyCommitted(ItemsControl owner) => NotifyMethod.CreateDelegate<Action>(owner)();

    /// <summary>Exposes the actual owner hook that precedes public collection subscribers.</summary>
    private sealed class HookOwner : ItemsControl
    {
        /// <summary>Gets or sets the callback executed at owner notification time.</summary>
        internal Action? OnChange { get; set; }

        /// <inheritdoc/>
        protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            OnChange?.Invoke();
        }
    }

    /// <summary>Observes actual conversion order and optionally raises the original failure.</summary>
    /// <param name="log">The callback log.</param>
    /// <param name="name">The converter identity.</param>
    private sealed class RecordingConverter(List<string> log, string name) : IValueConverter
    {
        /// <summary>Gets or sets the original conversion failure.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            log.Add(name);
            return Failure is { } error ? throw error : value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }
}
