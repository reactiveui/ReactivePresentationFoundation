using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Threading;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RelativeSourceReparentingOracle;

/// <summary>Records genuine WPF behavior for ancestor source identity across tree changes.</summary>
public sealed class RelativeSourceReparentingTests
{
    [Test]
    public async Task DataContextChangesDoNotRefreshExplicitAncestor()
    {
        var result = await OnSta(() =>
        {
            var target = new Border();
            var source = new SourceNode { Value = 17 };
            var owner = new SourceOwner { Node = source, Child = target };
            BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding("Node.Value")
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceOwner), 1),
            });
            Pump();
            var reads = source.ReadCount;
            owner.DataContext = new object();
            target.DataContext = new object();
            Pump();
            var result = (reads, after: source.ReadCount, target.Height);
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return result;
        });
        await Assert.That(result.after).IsEqualTo(result.reads);
        await Assert.That(result.Height).IsEqualTo(17);
    }

    [Test]
    public async Task RemovalCallbackRetainsOriginalAncestorReplacementLeaf()
    {
        var result = await OnSta(() =>
        {
            var target = new Border();
            var original = new SourceNode { Value = 17 };
            var winner = new SourceNode { Value = 53 };
            var first = new SourceOwner { Node = original, Child = target };
            var second = new SourceOwner { Node = winner };
            var expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding("Node.Value")
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceOwner), 1),
            });
            Pump();
            var replacement = new SourceNode { Value = 61 };
            first.Node = replacement;
            original.OnRemove = () => { first.Child = null; second.Child = target; };
            expression.UpdateTarget();
            Pump();
            var initial = (target.Height, original: original.SubscriberCount, winner: winner.SubscriberCount, replacement: replacement.SubscriberCount);
            replacement.Write(17);
            Pump();
            var later = target.Height;
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return (initial, later, cleared: replacement.SubscriberCount);
        });
        await Assert.That(result.initial.Height).IsEqualTo(61);
        await Assert.That(result.initial.original).IsEqualTo(0);
        await Assert.That(result.initial.winner).IsEqualTo(0);
        await Assert.That(result.initial.replacement).IsEqualTo(1);
        await Assert.That(result.later).IsEqualTo(17);
        await Assert.That(result.cleared).IsEqualTo(0);
    }

    [Test]
    [Arguments(false, "getter-failure")]
    [Arguments(true, "getter-failure")]
    [Arguments(false, "getter-success")]
    [Arguments(true, "getter-success")]
    [Arguments(false, "reparent")]
    [Arguments(true, "reparent")]
    [Arguments(false, "remove-target")]
    [Arguments(true, "remove-target")]
    [Arguments(false, "missing-ancestor")]
    [Arguments(true, "missing-ancestor")]
    [Arguments(true, "remove-ancestor")]
    public async Task AncestorIdentityChangesOnlyAfterReattachment(bool attached, string scenario)
    {
        var result = await OnSta(() => Observe(attached, scenario));
        await Assert.That(result.Runtime).IsEqualTo(new Version(10, 0, 13));
        await Assert.That(result.WpfPath.Contains(@"Microsoft.WindowsDesktop.App\10.0.13\", StringComparison.Ordinal)).IsTrue();
        await Assert.That(result.Failure).IsNull();
        var missing = scenario == "missing-ancestor";
        await Assert.That(result.InitialAttached).IsEqualTo(attached && !missing);
        var failing = scenario == "getter-failure";
        var expectedStatus = missing ? BindingStatus.PathError : failing ? BindingStatus.UpdateTargetError : BindingStatus.Active;
        await Assert.That(result.AfterChange.Status).IsEqualTo(expectedStatus);
        await Assert.That(result.AfterChange.OriginalSubscribers).IsEqualTo(missing ? 0 : 1);
        await Assert.That(result.AfterChange.WinnerSubscribers).IsEqualTo(0);
        await Assert.That(result.AfterChange.Height).IsEqualTo(missing || failing ? double.NaN : 17);
        await Assert.That(result.AfterWinner).IsEqualTo(result.AfterChange);
        await Assert.That(result.AfterOriginal.Height).IsEqualTo(missing ? double.NaN : 71);
        await Assert.That(result.AfterOriginal.Status).IsEqualTo(missing ? BindingStatus.PathError : BindingStatus.Active);
        await Assert.That(result.AfterExplicitRefresh).IsEqualTo(result.AfterOriginal);
        await Assert.That(result.ClearedOriginal).IsEqualTo(0);
        await Assert.That(result.ClearedWinner).IsEqualTo(0);
        var removed = scenario == "remove-target";
        var retained = scenario == "remove-ancestor";
        await Assert.That(result.Reattached.Height).IsEqualTo(removed ? double.NaN : retained ? 71 : 61);
        await Assert.That(result.Reattached.Status).IsEqualTo(removed ? BindingStatus.PathError : BindingStatus.Active);
        await Assert.That(result.Reattached.OriginalSubscribers).IsEqualTo(retained ? 1 : 0);
        await Assert.That(result.Reattached.WinnerSubscribers).IsEqualTo(removed || retained ? 0 : 1);
        await Assert.That(result.FinalOriginal).IsEqualTo(0);
        await Assert.That(result.FinalWinner).IsEqualTo(0);
    }

    private static Receipt Observe(bool attached, string scenario)
    {
        var target = new Border();
        var original = new SourceNode { Value = 17 };
        var winner = new SourceNode { Value = 53 };
        var first = new SourceOwner { Node = original, Child = target };
        var second = new SourceOwner { Node = winner };
        if (scenario == "missing-ancestor") first.Child = null;
        using var host = attached ? new HwndSource(new HwndSourceParameters("RPF ancestor oracle")
        {
            Width = 200, Height = 200, WindowStyle = unchecked((int)0x80000000),
        }) : null;
        var root = new StackPanel();
        root.Children.Add(first);
        root.Children.Add(second);
        if (host is not null) host.RootVisual = root;
        root.Measure(new Size(200, 200));
        root.Arrange(new Rect(0, 0, 200, 200));
        Pump();
        var binding = new Binding("Node.Value")
        {
            RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(SourceOwner), 1),
        };
        var expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
        Pump();
        var initialAttached = target.IsLoaded && PresentationSource.FromVisual(target) is not null;
        void Move()
        {
            first.Child = null;
            second.Child = target;
        }

        switch (scenario)
        {
            case "getter-failure":
            case "getter-success":
                original.OnRead = () =>
                {
                    Move();
                    if (scenario == "getter-failure") throw new InvalidOperationException("original getter failure");
                };
                break;
            case "reparent": Move(); break;
            case "remove-target": first.Child = null; break;
            case "missing-ancestor": second.Child = target; break;
            case "remove-ancestor": root.Children.Remove(first); break;
        }

        Pump();
        Exception? failure = null;
        try { expression.UpdateTarget(); } catch (Exception exception) { failure = exception; }
        root.UpdateLayout();
        Pump();
        Snapshot Capture() => new(target.Height, expression.Status, original.SubscriberCount, winner.SubscriberCount);
        var afterChange = Capture();
        winner.Write(61);
        Pump();
        var afterWinner = Capture();
        original.Write(71);
        Pump();
        var afterOriginal = Capture();
        expression.UpdateTarget();
        Pump();
        var afterExplicitRefresh = Capture();
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        Pump();
        var clearedOriginal = original.SubscriberCount;
        var clearedWinner = winner.SubscriberCount;
        expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
        Pump();
        var reattached = Capture();
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        Pump();
        return new(Environment.Version, typeof(Binding).Assembly.Location, initialAttached, failure, afterChange, afterWinner,
            afterOriginal, afterExplicitRefresh, clearedOriginal, clearedWinner, reattached,
            original.SubscriberCount, winner.SubscriberCount);
    }

    private static Task<T> OnSta<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action()); }
            catch (Exception exception) { completion.SetException(exception); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }

    private sealed class SourceOwner : Border { public SourceNode Node { get; set; } = new(); }

    private sealed class SourceNode : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _handlers;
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

        public Action? OnRead { get; set; }
        public Action? OnRemove { get; set; }
        public int ReadCount { get; private set; }
        public int SubscriberCount => _handlers?.GetInvocationList().Length ?? 0;
        public void Write(double value) { Value = value; _handlers?.Invoke(this, new(nameof(Value))); }
    }

    private sealed record Snapshot(double Height, BindingStatus Status, int OriginalSubscribers, int WinnerSubscribers);
    private sealed record Receipt(Version Runtime, string WpfPath, bool InitialAttached, Exception? Failure, Snapshot AfterChange, Snapshot AfterWinner,
        Snapshot AfterOriginal, Snapshot AfterExplicitRefresh, int ClearedOriginal, int ClearedWinner,
        Snapshot Reattached, int FinalOriginal, int FinalWinner);
}
