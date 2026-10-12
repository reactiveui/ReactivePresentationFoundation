// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Resolves and observes the members of a binding path.</summary>
internal sealed class BindingValueObserver : IDisposable
{
    /// <summary>Stores the target value.</summary>
    private readonly FrameworkElement _target;

    /// <summary>Stores the binding value.</summary>
    private readonly Binding _binding;

    /// <summary>Stores the changed value.</summary>
    private readonly Action _changed;

    /// <summary>Stores the subscriptions value.</summary>
    private readonly IDisposable?[] _notificationSubscriptions;

    /// <summary>Stores dependency property subscriptions by path segment.</summary>
    private readonly IDisposable?[] _dependencySubscriptions;

    /// <summary>Stores the observed owner of each path segment.</summary>
    private readonly object?[] _owners;

    /// <summary>Retains member identities while their path owners remain unchanged.</summary>
    private readonly Reflection.PropertyInfo?[] _pathProperties;

    /// <summary>Stores the properties value.</summary>
    private readonly Dictionary<(Type Type, string Name), Reflection.PropertyInfo> _properties = [];

    /// <summary>Stores the source path segments.</summary>
    private readonly string[] _segments;

    /// <summary>Stores the owner value.</summary>
    private object? _owner;

    /// <summary>Stores the leaf value.</summary>
    private Reflection.PropertyInfo? _leaf;

    /// <summary>Stores the disposed value.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="BindingValueObserver"/> class.</summary>
    /// <param name="target">The binding context.</param>
    /// <param name="binding">The binding definition.</param>
    /// <param name="changed">The change callback.</param>
    internal BindingValueObserver(FrameworkElement target, Binding binding, Action changed)
    {
        _target = target;
        _binding = binding;
        _changed = changed;
        _segments = binding.Path.Path is "" or "." ? [] : binding.Path.Path.Split('.');
        _owners = new object?[_segments.Length];
        _pathProperties = new Reflection.PropertyInfo?[_segments.Length];
        _notificationSubscriptions = new IDisposable?[_segments.Length];
        _dependencySubscriptions = new IDisposable?[_segments.Length];
        target.DataContextChanged += ContextChanged;
        Refresh();
    }

    /// <summary>Gets the resolved source value.</summary>
    internal object? Value { get; private set; }

    /// <summary>Gets the root source identity.</summary>
    internal object? Root { get; private set; }

    /// <summary>Gets the resolved property type.</summary>
    internal Type ValueType => _leaf?.PropertyType ?? typeof(object);

    /// <inheritdoc/>
    public void Dispose()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _target.DataContextChanged -= ContextChanged;
        ClearSubscriptions();
        _owner = null;
        _leaf = null;
        Value = null;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="type">The type value.</param>
    /// <param name="name">The property name.</param>
    /// <returns>The property identity.</returns>
    internal static DependencyProperty? FindDependencyProperty(Type type, string name) =>
        type.GetField($"{name}Property", Reflection.BindingFlags.Public | Reflection.BindingFlags.Static | Reflection.BindingFlags.FlattenHierarchy)?.GetValue(null) as DependencyProperty;

    /// <summary>Resolves the path and retains subscriptions for unchanged owners.</summary>
    internal void Refresh()
    {
        _target.VerifyAccess();
        if (_disposed)
        {
            return;
        }

        var current = _binding.Source ?? (_binding.RelativeSource is null ? _target.DataContext : _target.TemplatedParent);
        Root = current;
        _owner = null;
        _leaf = null;
        if (current is null)
        {
            ClearSubscriptions();
            Value = DependencyProperty.UnsetValue;
            return;
        }

        Value = ResolvePath(current);
    }

    /// <summary>Writes to the resolved leaf property.</summary>
    /// <param name="value">The source value.</param>
    internal void SetValue(object? value)
    {
        _target.VerifyAccess();
        if (_owner is null || _leaf is null)
        {
            return;
        }

        _leaf.SetValue(_owner, value);
    }

    /// <summary>Reads and observes each source property segment.</summary>
    /// <param name="current">The root source.</param>
    /// <returns>The resolved leaf value or the unavailable sentinel.</returns>
    private object? ResolvePath(object? current)
    {
        for (var index = 0; index < _segments.Length; index++)
        {
            if (current is null)
            {
                ClearSubscriptions(index);
                _owner = null;
                _leaf = null;
                return DependencyProperty.UnsetValue;
            }

            var name = _segments[index];
            var property = _pathProperties[index];
            if (!ReferenceEquals(_owners[index], current))
            {
                ClearSubscriptions(index);
                var key = (current.GetType(), name);
                ref var resolved = ref Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(_properties, key, out _);
                resolved ??= key.Item1.GetProperty(name) ?? throw new InvalidOperationException($"Binding path '{_binding.Path.Path}' is not present on {key.Item1.Name}.");
                property = resolved;
                _pathProperties[index] = property;
                _owners[index] = current;
                Observe(current, name, index);
            }

            ArgumentNullException.ThrowIfNull(property);
            _owner = current;
            _leaf = property;
            current = property.GetValue(current);
        }

        return current;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="start">The first segment to detach.</param>
    private void ClearSubscriptions(int start = 0)
    {
        for (var index = start; index < _segments.Length; index++)
        {
            _notificationSubscriptions[index]?.Dispose();
            _dependencySubscriptions[index]?.Dispose();
            _notificationSubscriptions[index] = null;
            _dependencySubscriptions[index] = null;
            _owners[index] = null;
            _pathProperties[index] = null;
        }
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="source">The source value.</param>
    /// <param name="name">The name value.</param>
    /// <param name="index">The path segment index.</param>
    private void Observe(object source, string name, int index)
    {
        if (source is INotifyPropertyChanged notifications)
        {
            PropertyChangedEventHandler handler = (_, args) =>
            {
                if (!string.IsNullOrEmpty(args.PropertyName) && args.PropertyName != name)
                {
                    return;
                }

                RequestChange();
            };
            notifications.PropertyChanged += handler;
            _notificationSubscriptions[index] = new NotificationSubscription(notifications, handler);
        }

        if (source is not DependencyObject dependencyObject || FindDependencyProperty(source.GetType(), name) is not { } property)
        {
            return;
        }

        _dependencySubscriptions[index] = dependencyObject.ObserveChanges(property).Subscribe(new ChangeObserver(RequestChange));
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="sender">The sender value.</param>
    /// <param name="args">The event arguments.</param>
    private void ContextChanged(object? sender, EventArgs args) => RequestChange();

    /// <summary>Processes binding property synchronization.</summary>
    private void RequestChange()
    {
        if (_target.CheckAccess())
        {
            PublishChange();
        }
        else
        {
            _ = _target.Dispatcher.BeginInvoke(PublishChange);
        }
    }

    /// <summary>Processes binding property synchronization.</summary>
    private void PublishChange()
    {
        if (_disposed)
        {
            return;
        }

        Refresh();
        _changed();
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="source">The source value.</param>
    /// <param name="handler">The handler value.</param>
    private sealed class NotificationSubscription(INotifyPropertyChanged source, PropertyChangedEventHandler handler) : IDisposable
    {
        /// <summary>Processes binding property synchronization.</summary>
        public void Dispose() => source.PropertyChanged -= handler;
    }

    /// <summary>Processes binding property synchronization.</summary>
    /// <param name="changed">The changed value.</param>
    private sealed class ChangeObserver(Action changed) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
    {
        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="value">The property change.</param>
        public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => changed();

        /// <summary>Processes binding property synchronization.</summary>
        /// <param name="error">The error value.</param>
        public void OnError(Exception error) { }

        /// <summary>Processes binding property synchronization.</summary>
        public void OnCompleted() { }
    }
}
