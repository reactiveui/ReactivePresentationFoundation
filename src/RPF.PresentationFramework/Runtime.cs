using System.ComponentModel;
using System.Windows.Media;

namespace RPF.Presentation
{
    public interface IWindowHost : IDisposable
    {
        bool IsOpen { get; }
        bool Topmost { get; set; }
        void Show();
        void Pump();
        void Invalidate();
    }
    public interface IPresentationHostFactory { IWindowHost Create(System.Windows.Window window); }
    public static class PresentationRuntime { public static IPresentationHostFactory? HostFactory { get; set; } }
}
namespace System.Windows
{
    public enum HorizontalAlignment { Left, Center, Right, Stretch }
    public enum VerticalAlignment { Top, Center, Bottom, Stretch }
    public class FrameworkElement : UIElement
    {
        public static readonly DependencyProperty DataContextProperty = DependencyProperty.Register(nameof(DataContext), typeof(object), typeof(FrameworkElement));
        private readonly Dictionary<string, Data.BindingExpression> _bindings = [];
        public string Name { get; set; } = string.Empty;
        public Thickness Margin { get; set; }
        public double Width { get; set; } = double.NaN;
        public double Height { get; set; } = double.NaN;
        public double ActualWidth => RenderSize.Width;
        public double ActualHeight => RenderSize.Height;
        public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Stretch;
        public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Stretch;
        public object? DataContext
        {
            get => HasLocalValue(DataContextProperty) ? GetValue(DataContextProperty) : (VisualParent as FrameworkElement)?.DataContext;
            set { var previous = GetValue(DataContextProperty); SetValue(DataContextProperty, value); if (Equals(previous, value)) NotifyDataContextChanged(); }
        }
        public override void ClearValue(DependencyProperty dependencyProperty)
        {
            var previous = GetValue(dependencyProperty);
            var wasLocal = HasLocalValue(dependencyProperty);
            base.ClearValue(dependencyProperty);
            if (wasLocal && ReferenceEquals(dependencyProperty, DataContextProperty) && Equals(previous, GetValue(dependencyProperty))) NotifyDataContextChanged();
        }
        public event EventHandler? DataContextChanged;
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args) { base.OnPropertyChanged(args); if (ReferenceEquals(args.Property, DataContextProperty)) NotifyDataContextChanged(); }
        public Data.BindingExpression SetBinding(string property, Data.Binding binding)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(property);
            ArgumentNullException.ThrowIfNull(binding);
            if (_bindings.Remove(property, out var previous)) previous.Dispose();
            var expression = new Data.BindingExpression(this, property, binding);
            _bindings.Add(property, expression);
            expression.Refresh();
            return expression;
        }
        public Data.BindingExpression SetBinding(DependencyProperty property, Data.Binding binding) { ArgumentNullException.ThrowIfNull(property); return SetBinding(property.Name, binding); }
        public Controls.Control? TemplatedParent { get; internal set; }
        internal void RefreshBindings() { foreach (var binding in _bindings.Values) binding.Refresh(); }
        protected override void OnVisualParentChanged() { base.OnVisualParentChanged(); NotifyDataContextChanged(); }
        private void NotifyDataContextChanged()
        {
            DataContextChanged?.Invoke(this, EventArgs.Empty);
            foreach (var child in VisualChildren.OfType<FrameworkElement>()) if (!child.HasLocalValue(DataContextProperty)) child.NotifyDataContextChanged();
        }
        public override void Measure(Size availableSize)
        {
            var available = new Size(Math.Max(0, availableSize.Width - Margin.Left - Margin.Right), Math.Max(0, availableSize.Height - Margin.Top - Margin.Bottom));
            base.Measure(available);
            DesiredSize = new((double.IsNaN(Width) ? DesiredSize.Width : Width) + Margin.Left + Margin.Right, (double.IsNaN(Height) ? DesiredSize.Height : Height) + Margin.Top + Margin.Bottom);
        }
        public override void Arrange(Rect finalRect)
        {
            var width = Math.Max(0, finalRect.Width - Margin.Left - Margin.Right);
            var height = Math.Max(0, finalRect.Height - Margin.Top - Margin.Bottom);
            var desiredWidth = Math.Max(0, DesiredSize.Width - Margin.Left - Margin.Right);
            var desiredHeight = Math.Max(0, DesiredSize.Height - Margin.Top - Margin.Bottom);
            var w = double.IsNaN(Width) ? (HorizontalAlignment == HorizontalAlignment.Stretch ? width : Math.Min(width, desiredWidth)) : Math.Min(width, Width);
            var h = double.IsNaN(Height) ? (VerticalAlignment == VerticalAlignment.Stretch ? height : Math.Min(height, desiredHeight)) : Math.Min(height, Height);
            var x = finalRect.X + Margin.Left + (HorizontalAlignment == HorizontalAlignment.Center ? (width - w) / 2 : HorizontalAlignment == HorizontalAlignment.Right ? width - w : 0);
            var y = finalRect.Y + Margin.Top + (VerticalAlignment == VerticalAlignment.Center ? (height - h) / 2 : VerticalAlignment == VerticalAlignment.Bottom ? height - h : 0);
            base.Arrange(new(x, y, w, h));
        }
        public virtual void UpdateLayout()
        {
            if (VisualParent is FrameworkElement parent) parent.UpdateLayout();
            else { var size = new Size(double.IsNaN(Width) ? ActualWidth : Width, double.IsNaN(Height) ? ActualHeight : Height); Measure(size); Arrange(new(0, 0, size.Width, size.Height)); }
        }
        protected void AddChildVisual(Visual child) => AttachVisual(child);
        protected void RemoveChildVisual(Visual child) => DetachVisual(child);
    }
    public sealed class ResourceDictionary : Dictionary<object, object>;
    public class Application
    {
        private readonly Dictionary<string, Func<Window>> _pages = new(StringComparer.Ordinal);
        private Window? _mainWindow;
        private static Application? _current;
        public Application() { _current = this; }
        public static Application Current => _current ?? throw new InvalidOperationException("No application has been created.");
        public Window MainWindow { get => _mainWindow ?? throw new InvalidOperationException("No main window has been assigned."); set => _mainWindow = value; }
        public Uri? StartupUri { get; set; }
        public ResourceDictionary Resources { get; } = [];
        public void RegisterPage(string uri, Func<Window> factory) { ArgumentNullException.ThrowIfNull(factory); _pages.Add(uri, factory); }
        public int Run()
        {
            if (_mainWindow is null)
            {
                var key = StartupUri?.OriginalString ?? throw new InvalidOperationException("StartupUri or MainWindow is required.");
                MainWindow = _pages.TryGetValue(key, out var factory) ? factory() : throw new InvalidOperationException($"No compiled page is registered for '{key}'.");
            }
            MainWindow.Show();
            while (MainWindow.IsVisible)
            {
                Threading.Dispatcher.CurrentDispatcher.Pump();
                MainWindow.PumpHost();
                Thread.Sleep(1);
            }
            return 0;
        }
        public int Run(Window window) { MainWindow = window; return Run(); }
        public void Shutdown() => _mainWindow?.Close();
    }
    public class Window : Controls.ContentControl
    {
        private RPF.Presentation.IWindowHost? _host;
        private bool _topmost;
        public string Title { get; set; } = string.Empty;
        public bool Topmost { get => _topmost; set { _topmost = value; if (_host is not null) _host.Topmost = value; } }
        public object? NativeHost => _host;
        public bool IsVisible { get; private set; }
        public event EventHandler? Closed;
        public Window() { Width = 800; Height = 600; Invalidated += HandleInvalidated; }
        private void HandleInvalidated(object? sender, EventArgs args) => _host?.Invalidate();
        public void Show()
        {
            VerifyAccess();
            if (IsVisible) return;
            UpdateLayout();
            _host = (RPF.Presentation.PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Register a presentation host factory before showing a window.")).Create(this);
            _host.Topmost = Topmost;
            _host.Show();
            IsVisible = true;
            _host.Invalidate();
        }
        public void Close()
        {
            VerifyAccess();
            if (!IsVisible && _host is null) return;
            IsVisible = false;
            var host = _host;
            _host = null;
            host?.Dispose();
            Closed?.Invoke(this, EventArgs.Empty);
        }
        public void SetClientSize(Size size) { Width = size.Width; Height = size.Height; UpdateLayout(); }
        internal void PumpHost() { _host?.Pump(); if (_host is not null && !_host.IsOpen) Close(); }
    }
}
namespace System.Windows.Data
{
    public enum RelativeSourceMode { TemplatedParent }
    public sealed class RelativeSource(RelativeSourceMode mode) { public RelativeSourceMode Mode { get; } = mode; }
    public sealed class Binding(string path)
    {
        public string Path { get; } = path;
        public RelativeSource? RelativeSource { get; set; }
        public object? Source { get; set; }
    }
    public static class BindingOperations
    {
        public static BindingExpression SetBinding(FrameworkElement target, DependencyProperty property, Binding binding) { ArgumentNullException.ThrowIfNull(target); return target.SetBinding(property, binding); }
        public static BindingExpression SetBinding(FrameworkElement target, string property, Binding binding) { ArgumentNullException.ThrowIfNull(target); return target.SetBinding(property, binding); }
    }
    /// <summary>Updates a writable CLR property from one source property and follows source notifications.</summary>
    public sealed class BindingExpression : IDisposable
    {
        private readonly FrameworkElement _target;
        private readonly string _property;
        private readonly Binding _binding;
        private INotifyPropertyChanged? _source;
        private object? _observedSource;
        private IDisposable? _propertySubscription;
        private bool _disposed;
        internal BindingExpression(FrameworkElement target, string property, Binding binding) { _target = target; _property = property; _binding = binding; target.DataContextChanged += ContextChanged; }
        private void ContextChanged(object? sender, EventArgs e) => Refresh();
        private void SourceChanged(object? sender, PropertyChangedEventArgs e) { if (string.IsNullOrEmpty(e.PropertyName) || e.PropertyName == _binding.Path) RequestRefresh(); }
        private void RequestRefresh()
        {
            if (_target.CheckAccess()) Refresh();
            else _target.Dispatcher.BeginInvoke(Refresh);
        }
        public void Refresh()
        {
            _target.VerifyAccess();
            if (_disposed) return;
            var source = _binding.Source ?? (_binding.RelativeSource is null ? _target.DataContext : _target.TemplatedParent);
            if (!ReferenceEquals(_observedSource, source))
            {
                if (_source is not null) _source.PropertyChanged -= SourceChanged;
                _propertySubscription?.Dispose();
                _propertySubscription = null;
                _observedSource = source;
                _source = source as INotifyPropertyChanged;
                if (_source is not null) _source.PropertyChanged += SourceChanged;
                if (source is DependencyObject dependencyObject)
                {
                    var field = source.GetType().GetField(_binding.Path + "Property", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.FlattenHierarchy);
                    if (field?.GetValue(null) is DependencyProperty property)
                        _propertySubscription = dependencyObject.ObserveChanges(property).Subscribe(new PropertyObserver(this));
                }
            }
            if (source is null) return;
            var sourceProperty = source.GetType().GetProperty(_binding.Path) ?? throw new InvalidOperationException($"Binding path '{_binding.Path}' is not present on {source.GetType().Name}.");
            var targetProperty = _target.GetType().GetProperty(_property) ?? throw new InvalidOperationException($"Binding target '{_property}' does not exist.");
            targetProperty.SetValue(_target, sourceProperty.GetValue(source));
            _target.InvalidateVisual();
        }
        public void Dispose()
        {
            _target.VerifyAccess();
            if (_disposed) return;
            _disposed = true;
            _target.DataContextChanged -= ContextChanged;
            if (_source is not null) _source.PropertyChanged -= SourceChanged;
            _source = null;
            _observedSource = null;
            _propertySubscription?.Dispose();
            _propertySubscription = null;
        }
        private sealed class PropertyObserver(BindingExpression binding) : IObserver<RPF.Core.ReactivePropertyChange<object?>>
        {
            public void OnNext(RPF.Core.ReactivePropertyChange<object?> value) => binding.RequestRefresh();
            public void OnError(Exception error) { }
            public void OnCompleted() { }
        }
    }
}






