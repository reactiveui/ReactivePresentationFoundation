using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Xaml;

namespace ParityContinuation;

public static class Calls
{
    public static int ConstructorAndDispatch()
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var background = new DispatcherSynchronizationContext(dispatcher: dispatcher, priority: DispatcherPriority.Background);
        var normal = new DispatcherSynchronizationContext(dispatcher);
        _ = new DispatcherSynchronizationContext();
        var order = new List<int>();
        background.Send(state => order.Add((int)state!), 0);
        background.Post(state => order.Add((int)state!), 2);
        normal.Post(state => order.Add((int)state!), 1);
        background.CreateCopy().Post(state => order.Add((int)state!), 3);
        var frame = new DispatcherFrame();
        dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        return order.SequenceEqual(new[] { 0, 1, 2, 3 }) ? 31 : 1;
    }

    public static int DataContextPayload()
    {
        var root = new StackPanel();
        var child = new Border();
        root.Children.Add(child);
        var observations = new List<(object Sender, DependencyProperty Property, object? Old, object? New)>();
        DependencyPropertyChangedEventHandler handler = (sender, args) =>
            observations.Add((sender, args.Property, args.OldValue, args.NewValue));
        child.DataContextChanged += handler;
        var first = new object();
        var second = new object();
        root.DataContext = first;
        child.DataContext = second;
        child.ClearValue(FrameworkElement.DataContextProperty);
        child.DataContextChanged -= handler;
        root.DataContext = new object();
        return observations.Count == 3
            && observations.All(item => ReferenceEquals(item.Sender, child) && item.Property == FrameworkElement.DataContextProperty)
            && observations[0].Old is null && ReferenceEquals(observations[0].New, first)
            && ReferenceEquals(observations[1].Old, first) && ReferenceEquals(observations[1].New, second)
            && ReferenceEquals(observations[2].Old, second) && ReferenceEquals(observations[2].New, first) ? 31 : 1;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Maintainability", "CA1508", Justification = "The count changes through interface event callbacks, which are the behavior being observed.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1859", Justification = "The fixture intentionally calls the genuine reference interface contract.")]
    public static int NameResolverExchange()
    {
        var target = new object();
        var implementation = new UserResolver(target);
        IXamlNameResolver resolver = implementation;
        var notifications = 0;
        EventHandler handler = (_, _) => notifications++;
        resolver.OnNameScopeInitializationComplete += handler;
        implementation.Complete();
        resolver.OnNameScopeInitializationComplete -= handler;
        implementation.Complete();
        var first = resolver.Resolve(name: "target");
        var second = resolver.Resolve(name: "target", isFullyInitialized: out var initialized);
        var names = new[] { "target" };
        var token = resolver.GetFixupToken(names: names);
        var directToken = resolver.GetFixupToken(names: names, canAssignDirectly: true);
        var pair = resolver.GetAllNamesAndValuesInScope().Single();
        return notifications == 1 && resolver.IsFixupTokenAvailable && initialized
            && ReferenceEquals(first, target) && ReferenceEquals(second, target)
            && ReferenceEquals(token, names) && ReferenceEquals(directToken, target)
            && pair.Key == "target" && ReferenceEquals(pair.Value, target) ? 31 : 1;
    }
}

public sealed class UserResolver(object target) : IXamlNameResolver
{
    public bool IsFixupTokenAvailable => true;

    public event EventHandler? OnNameScopeInitializationComplete;

    public object Resolve(string name) => name == "target" ? target : null!;

    public object Resolve(string name, out bool isFullyInitialized)
    {
        isFullyInitialized = true;
        return Resolve(name);
    }

    public object GetFixupToken(IEnumerable<string> names) => names;

    public object GetFixupToken(IEnumerable<string> names, bool canAssignDirectly) => canAssignDirectly ? target : names;

    public IEnumerable<KeyValuePair<string, object>> GetAllNamesAndValuesInScope() =>
        new[] { new KeyValuePair<string, object>("target", target) };

    public void Complete() => OnNameScopeInitializationComplete?.Invoke(this, EventArgs.Empty);
}
