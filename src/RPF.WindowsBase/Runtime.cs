using RPF.Core;

namespace System.Windows
{
    public readonly record struct Point(double X, double Y);
    public readonly record struct Size(double Width, double Height);
    public readonly record struct Rect(double X, double Y, double Width, double Height)
    {
        public Rect(Point location, Size size) : this(location.X, location.Y, size.Width, size.Height) { }
        public double Left => X;
        public double Top => Y;
        public double Right => X + Width;
        public double Bottom => Y + Height;
        public bool Contains(Point point) => point.X >= X && point.Y >= Y && point.X < Right && point.Y < Bottom;
    }
    public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
    {
        public Thickness(double uniformLength) : this(uniformLength, uniformLength, uniformLength, uniformLength) { }
    }
    public readonly record struct CornerRadius(double TopLeft, double TopRight, double BottomRight, double BottomLeft)
    {
        public CornerRadius(double uniformRadius) : this(uniformRadius, uniformRadius, uniformRadius, uniformRadius) { }
    }
    public delegate void PropertyChangedCallback(DependencyObject sender, DependencyPropertyChangedEventArgs args);
    public sealed class DependencyPropertyChangedEventArgs(DependencyProperty property, object? oldValue, object? newValue) : EventArgs { public DependencyProperty Property { get; } = property; public object? OldValue { get; } = oldValue; public object? NewValue { get; } = newValue; }
    public class PropertyMetadata(object? defaultValue = null, PropertyChangedCallback? propertyChangedCallback = null)
    {
        public object? DefaultValue { get; } = defaultValue;
        public PropertyChangedCallback? PropertyChangedCallback { get; } = propertyChangedCallback;
    }
    /// <summary>Identifies a typed local value with a default and synchronous change callback.</summary>
    public sealed class DependencyProperty
    {
        private DependencyProperty(string name, Type propertyType, Type ownerType, PropertyMetadata metadata)
        {
            Name = name;
            PropertyType = propertyType;
            OwnerType = ownerType;
            DefaultMetadata = metadata;
            Storage = new ReactiveProperty<object?>(name, metadata.DefaultValue);
        }
        public string Name { get; }
        public Type PropertyType { get; }
        public Type OwnerType { get; }
        public PropertyMetadata DefaultMetadata { get; }
        internal ReactiveProperty<object?> Storage { get; }
        public static DependencyProperty Register(string name, Type propertyType, Type ownerType, PropertyMetadata? typeMetadata = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);
            ArgumentNullException.ThrowIfNull(propertyType);
            ArgumentNullException.ThrowIfNull(ownerType);
            var metadata = typeMetadata ?? new PropertyMetadata(propertyType.IsValueType ? Activator.CreateInstance(propertyType) : null);
            if (metadata.DefaultValue is not null && !propertyType.IsInstanceOfType(metadata.DefaultValue)) throw new ArgumentException("The default value does not match the property type.", nameof(typeMetadata));
            return new(name, propertyType, ownerType, metadata);
        }
        public static DependencyProperty RegisterAttached(string name, Type propertyType, Type ownerType, PropertyMetadata? defaultMetadata = null) => Register(name, propertyType, ownerType, defaultMetadata);
    }
    /// <summary>Stores dependency-property values on its creating thread through RPF.Core.</summary>
    public class DependencyObject
    {
        private readonly ReactivePropertyStore _properties = new();
        public Threading.Dispatcher Dispatcher { get; } = Threading.Dispatcher.CurrentDispatcher;
        public bool CheckAccess() => _properties.CheckAccess();
        public void VerifyAccess() => _properties.VerifyAccess();
        public object? GetValue(DependencyProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);
            return _properties.GetValue(property.Storage);
        }
        public bool HasLocalValue(DependencyProperty property) { ArgumentNullException.ThrowIfNull(property); return _properties.HasLocalValue(property.Storage); }
        public void SetValue(DependencyProperty property, object? value)
        {
            ArgumentNullException.ThrowIfNull(property);
            if (value is not null && !property.PropertyType.IsInstanceOfType(value)) throw new ArgumentException("The value does not match the property type.", nameof(value));
            var previous = GetValue(property);
            _properties.SetValue(property.Storage, value);
            if (!Equals(previous, value))
            {
                var change = new DependencyPropertyChangedEventArgs(property, previous, value);
                property.DefaultMetadata.PropertyChangedCallback?.Invoke(this, change);
                OnPropertyChanged(change);
            }
        }
        public virtual void ClearValue(DependencyProperty dependencyProperty)
        {
            ArgumentNullException.ThrowIfNull(dependencyProperty);
            var previous = GetValue(dependencyProperty);
            _properties.ClearValue(dependencyProperty.Storage);
            var current = GetValue(dependencyProperty);
            if (!Equals(previous, current))
            {
                var change = new DependencyPropertyChangedEventArgs(dependencyProperty, previous, current);
                dependencyProperty.DefaultMetadata.PropertyChangedCallback?.Invoke(this, change);
                OnPropertyChanged(change);
            }
        }
        public IObservable<ReactivePropertyChange<object?>> ObserveChanges(DependencyProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);
            return _properties.ObserveChanges(property.Storage);
        }
        /// <summary>Observes the current effective value and subsequent changes on the owner thread.</summary>
        public IObservable<object?> ObserveValue(DependencyProperty property)
        {
            ArgumentNullException.ThrowIfNull(property);
            return _properties.ObserveValue(property.Storage);
        }
        protected virtual void OnPropertyChanged(DependencyPropertyChangedEventArgs args) { }
    }
}
namespace System.Windows.Threading
{
    public enum DispatcherPriority { Background, Normal, Send }
    public sealed class DispatcherOperation { internal DispatcherOperation() { } }
    /// <summary>Runs queued callbacks and timers when its owning thread calls Pump.</summary>
    public sealed class Dispatcher
    {
        [ThreadStatic] private static Dispatcher? _current;
        private readonly Thread _owner = Thread.CurrentThread;
        private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _queue = new();
        private readonly List<DispatcherTimer> _timers = [];
        public static Dispatcher CurrentDispatcher => _current ??= new();
        public bool CheckAccess() => ReferenceEquals(_owner, Thread.CurrentThread);
        public void VerifyAccess() { if (!CheckAccess()) throw new InvalidOperationException("Dispatcher access requires its owning thread."); }
        public DispatcherOperation BeginInvoke(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            _queue.Enqueue(action);
            return new();
        }
        public DispatcherOperation BeginInvoke(Delegate method, params object[] args)
        {
            ArgumentNullException.ThrowIfNull(method);
            return BeginInvoke(() => method.DynamicInvoke(args));
        }
        public void Pump()
        {
            VerifyAccess();
            foreach (var timer in _timers.ToArray()) timer.Pump(DateTime.UtcNow);
            while (_queue.TryDequeue(out var action)) action();
        }
        internal void Register(DispatcherTimer timer) { VerifyAccess(); if (!_timers.Contains(timer)) _timers.Add(timer); }
        internal void Unregister(DispatcherTimer timer) { VerifyAccess(); _timers.Remove(timer); }
    }
    public sealed class DispatcherTimer
    {
        private readonly Dispatcher _dispatcher;
        private DateTime _next;
        private TimeSpan _interval;
        public DispatcherTimer() : this(DispatcherPriority.Normal) { }
        public DispatcherTimer(DispatcherPriority priority) { _dispatcher = Dispatcher.CurrentDispatcher; }
        public TimeSpan Interval
        {
            get => _interval;
            set { if (value < TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(value)); _interval = value; }
        }
        public bool IsEnabled { get; private set; }
        public event EventHandler? Tick;
        public void Start() { _dispatcher.VerifyAccess(); IsEnabled = true; _next = DateTime.UtcNow + Interval; _dispatcher.Register(this); }
        public void Stop() { _dispatcher.VerifyAccess(); IsEnabled = false; _dispatcher.Unregister(this); }
        internal void Pump(DateTime now) { if (IsEnabled && now >= _next) { _next = now + Interval; Tick?.Invoke(this, EventArgs.Empty); } }
    }
}





