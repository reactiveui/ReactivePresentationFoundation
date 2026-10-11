using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace RelativeSourceReparentingOracle;

public sealed class AncestorRetentionEdgeTests
{
    [Test]
    public async Task CanvasRebindingNeedsPendingDescendantLayoutProcessed()
    {
        var values = await OnSta(() =>
        {
            var target = new Border { Height = 20 };
            var first = new Canvas { Width = 20, Height = 64, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            first.Children.Add(target);
            var binding = new Binding(nameof(FrameworkElement.Width))
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Canvas), 1),
            };
            BindingOperations.SetBinding(target, FrameworkElement.WidthProperty, binding);
            Pump();
            first.Measure(new Size(64, 64));
            first.Arrange(new Rect(0, 0, 64, 64));
            first.Children.Remove(target);
            var second = new Canvas { Width = 40, Height = 64, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
            second.Children.Add(target);
            Pump();
            second.Measure(new Size(64, 64));
            second.Arrange(new Rect(0, 0, 64, 64));
            BindingOperations.ClearBinding(target, FrameworkElement.WidthProperty);
            BindingOperations.SetBinding(target, FrameworkElement.WidthProperty, binding);
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.DataBind, new Action(() => frame.Continue = false));
            Dispatcher.PushFrame(frame);
            second.Measure(new Size(64, 64));
            second.Arrange(new Rect(0, 0, 64, 64));
            var pending = (target.Width, target.RenderSize);
            second.UpdateLayout();
            var settled = target.RenderSize;
            BindingOperations.ClearBinding(target, FrameworkElement.WidthProperty);
            return (pending, settled);
        });
        await Assert.That(values.pending.Width).IsEqualTo(40);
        await Assert.That(values.pending.RenderSize).IsEqualTo(new Size(20, 20));
        await Assert.That(values.settled).IsEqualTo(new Size(40, 20));
    }

    [Test]
    public async Task RootRemovalKeepsSubscriptionsUntilClearAndRebind()
    {
        var values = await OnSta(() =>
        {
            var target = new Border();
            var original = new Node { Value = 17 };
            var winner = new Node { Value = 53 };
            var first = new NotifyingOwner { Node = original, Child = target };
            var second = new NotifyingOwner { Node = winner };
            var binding = new Binding("Node.Value")
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(NotifyingOwner), 1),
            };
            BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
            Pump();
            first.OnRemove = () => { first.Child = null; second.Child = target; };
            first.Child = null;
            Pump();
            var removed = (target.Height, root: first.Subscribers, leaf: original.Subscribers, winner: winner.Subscribers);
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
            Pump();
            var rebound = (target.Height, root: first.Subscribers, leaf: original.Subscribers, winner: winner.Subscribers);
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return (removed, rebound);
        });
        await Assert.That(values.removed.Height).IsEqualTo(17);
        await Assert.That(values.removed.root).IsEqualTo(1);
        await Assert.That(values.removed.leaf).IsEqualTo(1);
        await Assert.That(values.removed.winner).IsEqualTo(0);
        await Assert.That(values.rebound.Height).IsEqualTo(53);
        await Assert.That(values.rebound.root).IsEqualTo(0);
        await Assert.That(values.rebound.leaf).IsEqualTo(0);
        await Assert.That(values.rebound.winner).IsEqualTo(1);
    }

    [Test]
    public async Task DirectGetterReparentingRetainsDataItem()
    {
        var values = await OnSta(() =>
        {
            var target = new Border();
            var first = new Owner { Value = 17, Child = target };
            var second = new Owner { Value = 53 };
            var expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding(nameof(Owner.Value))
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Owner), 1),
            });
            Pump();
            first.OnRead = () => { first.Child = null; second.Child = target; };
            expression.UpdateTarget();
            Pump();
            var result = (target.Height, original: ReferenceEquals(((BindingExpression)expression).DataItem, first));
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return result;
        });
        await Assert.That(values.Height).IsEqualTo(17);
        await Assert.That(values.original).IsTrue();
    }

    [Test]
    public async Task AddAccessorReparentingRetainsOriginalReplacement()
    {
        var values = await OnSta(() =>
        {
            var target = new Border();
            var original = new Node { Value = 17 };
            var replacement = new Node { Value = 61 };
            var winner = new Node { Value = 53 };
            var first = new Owner { Node = original, Child = target };
            var second = new Owner { Node = winner };
            var expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding("Node.Value")
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Owner), 1),
            });
            Pump();
            first.Node = replacement;
            replacement.OnAdd = () => { first.Child = null; second.Child = target; };
            expression.UpdateTarget();
            Pump();
            var result = (target.Height, original: original.Subscribers, replacement: replacement.Subscribers, winner: winner.Subscribers);
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return result;
        });
        await Assert.That(values.Height).IsEqualTo(61);
        await Assert.That(values.original).IsEqualTo(0);
        await Assert.That(values.replacement).IsEqualTo(1);
        await Assert.That(values.winner).IsEqualTo(0);
    }

    [Test]
    [Arguments("intermediate")]
    [Arguments("logical")]
    [Arguments("visual")]
    [Arguments("converter")]
    public async Task TreeChangesRetainSelectedAncestor(string scenario)
    {
        var values = await OnSta(() =>
        {
            var target = new Border();
            var first = new Border { Width = 17 };
            var second = new Border { Width = 53 };
            FrameworkElement source = first;
            Action move;
            var level = 1;
            if (scenario == "intermediate")
            {
                var inner = new Border { Child = target };
                first.Child = inner;
                level = 2;
                move = () => { first.Child = null; second.Child = inner; };
            }
            else if (scenario == "logical")
            {
                var logical = new LogicalHost { Width = 17 };
                var replacement = new LogicalHost { Width = 53 };
                logical.Attach(target);
                source = logical;
                move = () => { logical.Detach(target); replacement.Attach(target); };
            }
            else if (scenario == "visual")
            {
                var logical = new LogicalHost { Width = 53 };
                logical.Attach(target);
                var visual = new VisualHost { Width = 17 };
                visual.Attach(target);
                source = visual;
                move = () => visual.Detach(target);
            }
            else
            {
                first.Child = target;
                move = () => { first.Child = null; second.Child = target; };
            }
            var converter = new CallbackConverter();
            var binding = new Binding(nameof(FrameworkElement.Width))
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(FrameworkElement), level),
                Converter = converter,
            };
            BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
            Pump();
            var initial = target.Height;
            if (scenario == "converter") { converter.Callback = move; source.Width = 23; }
            else move();
            Pump();
            var moved = target.Height;
            source.Width = 61;
            Pump();
            var originalChanged = target.Height;
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, binding);
            Pump();
            var rebound = target.Height;
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return (initial, moved, originalChanged, rebound);
        });
        await Assert.That(values.initial).IsEqualTo(17);
        await Assert.That(values.moved).IsEqualTo(scenario == "converter" ? 23 : 17);
        await Assert.That(values.originalChanged).IsEqualTo(61);
        await Assert.That(values.rebound).IsEqualTo(53);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CleanupReparentingRetainsOriginalReplacement(bool throws)
    {
        var values = await OnSta(() =>
        {
            var target = new Border();
            var leaf = new Node { Value = 17 };
            var branch = new Node { Next = leaf };
            var replacementLeaf = new Node { Value = 61 };
            var replacement = new Node { Next = replacementLeaf };
            var winnerLeaf = new Node { Value = 53 };
            var winner = new Node { Next = winnerLeaf };
            var first = new Owner { Node = branch, Child = target };
            var second = new Owner { Node = winner };
            var expression = BindingOperations.SetBinding(target, FrameworkElement.HeightProperty, new Binding("Node.Next.Value")
            {
                RelativeSource = new(RelativeSourceMode.FindAncestor, typeof(Owner), 1),
            });
            Pump();
            first.Node = replacement;
            var expected = new InvalidOperationException("original removal failure");
            branch.OnRemove = () => { first.Child = null; second.Child = target; if (throws) throw expected; };
            Exception? error = null;
            try { expression.UpdateTarget(); } catch (Exception caught) { error = caught; }
            Pump();
            var snapshot = (target.Height, branch: branch.Subscribers, leaf: leaf.Subscribers, winner: winner.Subscribers,
                winnerLeaf: winnerLeaf.Subscribers, replacement: replacement.Subscribers, replacementLeaf: replacementLeaf.Subscribers, sameError: ReferenceEquals(error, expected), noError: error is null);
            expression.UpdateTarget();
            Pump();
            var recovered = target.Height;
            var recoveredSubscribers = replacementLeaf.Subscribers;
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            return (snapshot, recovered, recoveredSubscribers);
        });
        await Assert.That(values.recovered).IsEqualTo(61);
        await Assert.That(values.recoveredSubscribers).IsEqualTo(1);
        await Assert.That(values.snapshot.winner).IsEqualTo(0);
        await Assert.That(values.snapshot.winnerLeaf).IsEqualTo(0);
        await Assert.That(values.snapshot.branch).IsEqualTo(0);
        await Assert.That(values.snapshot.sameError).IsEqualTo(throws);
        if (!throws)
        {
            await Assert.That(values.snapshot.Height).IsEqualTo(61);
            await Assert.That(values.snapshot.leaf).IsEqualTo(0);
            await Assert.That(values.snapshot.replacement).IsEqualTo(1);
            await Assert.That(values.snapshot.replacementLeaf).IsEqualTo(1);
        }
    }

    private static Task<T> OnSta<T>(Func<T> action)
    {
        var result = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => { try { result.SetResult(action()); } catch (Exception error) { result.SetException(error); } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }
    private static void Pump()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
    }
    private sealed class LogicalHost : FrameworkElement
    {
        internal void Attach(FrameworkElement child) => AddLogicalChild(child);
        internal void Detach(FrameworkElement child) => RemoveLogicalChild(child);
    }
    private sealed class VisualHost : FrameworkElement
    {
        internal void Attach(FrameworkElement child) => AddVisualChild(child);
        internal void Detach(FrameworkElement child) => RemoveVisualChild(child);
    }
    private sealed class CallbackConverter : IValueConverter
    {
        internal Action? Callback { get; set; }
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var callback = Callback;
            Callback = null;
            callback?.Invoke();
            return value;
        }
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
    }
    private sealed class Owner : Border
    {
        public Node Node { get; set; } = new();
        internal Action? OnRead { get; set; }
        public double Value
        {
            get { var captured = field; var callback = OnRead; OnRead = null; callback?.Invoke(); return captured; }
            set;
        }
    }
    private sealed class Node : INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _handlers;
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add { _handlers += value; var callback = OnAdd; OnAdd = null; callback?.Invoke(); }
            remove { _handlers -= value; var callback = OnRemove; OnRemove = null; callback?.Invoke(); }
        }
        public Node? Next { get; set; }
        public double Value { get; set; }
        internal int Subscribers => _handlers?.GetInvocationList().Length ?? 0;
        internal Action? OnRemove { get; set; }
        internal Action? OnAdd { get; set; }
    }
    private sealed class NotifyingOwner : Border, INotifyPropertyChanged
    {
        private PropertyChangedEventHandler? _handlers;
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add => _handlers += value;
            remove { _handlers -= value; var callback = OnRemove; OnRemove = null; callback?.Invoke(); }
        }
        public Node Node { get; set; } = new();
        internal int Subscribers => _handlers?.GetInvocationList().Length ?? 0;
        internal Action? OnRemove { get; set; }
    }
}
