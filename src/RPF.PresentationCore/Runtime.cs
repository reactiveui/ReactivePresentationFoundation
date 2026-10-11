using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace System.Windows.Media
{
    public readonly record struct Color(byte A, byte R, byte G, byte B)
    {
        public static Color FromArgb(byte a, byte r, byte g, byte b) => new(a, r, g, b);
        public static Color FromRgb(byte r, byte g, byte b) => new(255, r, g, b);
        public static Color Parse(string value)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            if (!value.StartsWith('#')) return value.ToUpperInvariant() switch
            {
                "WHITE" => Colors.White, "BLACK" => Colors.Black, "RED" => Colors.Red, "TRANSPARENT" => Colors.Transparent,
                _ => throw new NotSupportedException($"Color '{value}' is not supported. Use #RRGGBB or #AARRGGBB."),
            };
            var hex = value.AsSpan(1);
            var number = uint.Parse(hex, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture);
            return hex.Length switch
            {
                6 => new(255, (byte)(number >> 16), (byte)(number >> 8), (byte)number),
                8 => new((byte)(number >> 24), (byte)(number >> 16), (byte)(number >> 8), (byte)number),
                _ => throw new FormatException("Use #RRGGBB or #AARRGGBB."),
            };
        }
    }
    public static class Colors
    {
        public static Color Transparent => new(0, 0, 0, 0);
        public static Color White => new(255, 255, 255, 255);
        public static Color Black => new(255, 0, 0, 0);
        public static Color Red => new(255, 255, 0, 0);
    }
    public abstract class Brush;
    public sealed class SolidColorBrush(Color color) : Brush { public Color Color { get; set; } = color; }
    public static class Brushes
    {
        public static SolidColorBrush Transparent => new(Colors.Transparent);
        public static SolidColorBrush White => new(Colors.White);
        public static SolidColorBrush Black => new(Colors.Black);
        public static SolidColorBrush Red => new(Colors.Red);
    }
    public sealed class Pen(Brush brush, double thickness)
    {
        public Brush Brush { get; } = brush;
        public double Thickness { get; } = thickness;
    }
    public abstract record DrawCommand;
    public sealed record RectangleDrawCommand(Brush? Brush, Pen? Pen, Rect Rect, double RadiusX, double RadiusY) : DrawCommand;
    public sealed record TextDrawCommand(string Text, Brush Foreground, double FontSize, Point Origin) : DrawCommand;
    public sealed class DrawingContext : IDisposable
    {
        private readonly List<DrawCommand> _commands = [];
        private readonly Action<IReadOnlyList<DrawCommand>>? _complete;
        private int _closed;
        public DrawingContext() { }
        internal DrawingContext(Action<IReadOnlyList<DrawCommand>> complete) { _complete = complete; }
        public IReadOnlyList<DrawCommand> Commands => _commands;
        public void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle) => DrawRoundedRectangle(brush, pen, rectangle, 0, 0);
        public void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
            _commands.Add(new RectangleDrawCommand(brush, pen, rectangle, radiusX, radiusY));
        }
        public void DrawText(string text, Brush foreground, double fontSize, Point origin)
        {
            ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(foreground);
            _commands.Add(new TextDrawCommand(text, foreground, fontSize, origin));
        }
        public void Close() => Dispose();
        public void Dispose() { if (Interlocked.Exchange(ref _closed, 1) != 0) return; _complete?.Invoke(_commands.ToArray()); }
    }
    public interface ITextMeasurer { Size Measure(string text, double fontSize); }
    /// <summary>Supplies registered font measurement for portable text layout.</summary>
    public static class TextServices
    {
        public static ITextMeasurer? Measurer { get; set; }
        public static Size Measure(string text, double fontSize) => (Measurer ?? throw new InvalidOperationException("Register a text measurer before measuring text.")).Measure(text, fontSize);
    }
    public class Visual : DependencyObject
    {
        private readonly List<Visual> _children = [];
        public IReadOnlyList<Visual> VisualChildren => _children;
        public Visual? VisualParent { get; private set; }
        public Rect Bounds { get; protected set; }
        public event EventHandler? Invalidated;
        protected void AttachVisual(Visual child)
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(child);
            child.VerifyAccess();
            if (child.VisualParent is not null) throw new InvalidOperationException("A visual already has a parent.");
            for (Visual? ancestor = this; ancestor is not null; ancestor = ancestor.VisualParent)
                if (ReferenceEquals(ancestor, child)) throw new InvalidOperationException("A visual cannot contain itself.");
            _children.Add(child);
            child.VisualParent = this;
            child.OnVisualParentChanged();
            InvalidateVisual();
        }
        protected void DetachVisual(Visual child)
        {
            VerifyAccess();
            if (_children.Remove(child)) { child.VisualParent = null; child.OnVisualParentChanged(); InvalidateVisual(); }
        }
        protected virtual void OnVisualParentChanged() { }
        public void InvalidateVisual() { VerifyAccess(); Invalidated?.Invoke(this, EventArgs.Empty); VisualParent?.InvalidateVisual(); }
        public virtual void RenderDrawing(DrawingContext context) { ArgumentNullException.ThrowIfNull(context); }
    }
    public static class VisualTreeHelper
    {
        public static int GetChildrenCount(DependencyObject reference) => reference is Visual visual ? visual.VisualChildren.Count : 0;
        public static DependencyObject GetChild(DependencyObject reference, int childIndex) => reference is Visual visual ? visual.VisualChildren[childIndex] : throw new ArgumentException("The object is not a visual.", nameof(reference));
        public static DependencyObject? GetParent(DependencyObject reference) => (reference as Visual)?.VisualParent;
    }
    public sealed class DrawingVisual : Visual
    {
        private IReadOnlyList<DrawCommand> _drawing = [];
        public DrawingContext RenderOpen() => new(commands => { _drawing = commands; InvalidateVisual(); });
        public override void RenderDrawing(DrawingContext context)
        {
            base.RenderDrawing(context);
            foreach (var command in _drawing)
            {
                switch (command)
                {
                    case RectangleDrawCommand rectangle: context.DrawRoundedRectangle(rectangle.Brush, rectangle.Pen, rectangle.Rect, rectangle.RadiusX, rectangle.RadiusY); break;
                    case TextDrawCommand text: context.DrawText(text.Text, text.Foreground, text.FontSize, text.Origin); break;
                }
            }
        }
    }
}
namespace System.Windows
{
    public sealed class RoutedEvent(string name) { public string Name { get; } = name; }
    public class RoutedEventArgs(RoutedEvent? routedEvent = null) : EventArgs
    {
        public RoutedEvent? RoutedEvent { get; set; } = routedEvent;
        public object? Source { get; set; }
        public bool Handled { get; set; }
    }

    public class UIElement : Media.Visual
    {
        private readonly Dictionary<RoutedEvent, EventHandler<RoutedEventArgs>> _handlers = [];
        public Size DesiredSize { get; protected set; }
        public Size RenderSize { get; private set; }
        public virtual void Measure(Size availableSize) { VerifyAccess(); DesiredSize = MeasureCore(availableSize); }
        protected virtual Size MeasureCore(Size availableSize) => new();
        public virtual void Arrange(Rect finalRect)
        {
            VerifyAccess();
            Bounds = finalRect;
            RenderSize = new(Math.Max(0, finalRect.Width), Math.Max(0, finalRect.Height));
            ArrangeCore(RenderSize);
        }
        protected virtual void ArrangeCore(Size finalSize) { }
        protected virtual void OnRender(Media.DrawingContext drawingContext) { }
        public override void RenderDrawing(Media.DrawingContext context) { base.RenderDrawing(context); OnRender(context); }
        public void AddHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(routedEvent);
            ArgumentNullException.ThrowIfNull(handler);
            _handlers[routedEvent] = _handlers.GetValueOrDefault(routedEvent) + handler;
        }
        public void RemoveHandler(RoutedEvent routedEvent, EventHandler<RoutedEventArgs> handler)
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(routedEvent);
            ArgumentNullException.ThrowIfNull(handler);
            if (_handlers.TryGetValue(routedEvent, out var handlers))
            {
                var remaining = handlers - handler;
                if (remaining is null) _handlers.Remove(routedEvent); else _handlers[routedEvent] = remaining;
            }
        }
        /// <summary>Observes routed events received by this element; disposal detaches the handler.</summary>
        public IObservable<RoutedEventArgs> ObserveEvent(RoutedEvent routedEvent)
        {
            ArgumentNullException.ThrowIfNull(routedEvent);
            VerifyAccess();
            return new AnonymousSignal<RoutedEventArgs>(observer =>
            {
                VerifyAccess();
                var gate = new object();
                var disposed = false;
                EventHandler<RoutedEventArgs> handler = (_, args) =>
                {
                    lock (gate) { if (!disposed) observer.OnNext(args); }
                };
                AddHandler(routedEvent, handler);
                return new ActionDisposable(() =>
                {
                    lock (gate) { disposed = true; }
                    if (CheckAccess()) RemoveHandler(routedEvent, handler);
                    else Dispatcher.BeginInvoke(() => RemoveHandler(routedEvent, handler));
                });
            });
        }
        public void RaiseEvent(RoutedEventArgs e)
        {
            VerifyAccess();
            ArgumentNullException.ThrowIfNull(e);
            e.Source ??= this;
            if (e.RoutedEvent is not null && _handlers.TryGetValue(e.RoutedEvent, out var handlers)) handlers(this, e);
            if (!e.Handled && VisualParent is UIElement parent) parent.RaiseEvent(e);
        }
    }
}




