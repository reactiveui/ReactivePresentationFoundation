using System.Collections.ObjectModel;
using System.Windows.Media;

namespace System.Windows.Controls
{
    public sealed class UIElementCollection : Collection<UIElement>
    {
        private readonly Action<UIElement> _attach;
        private readonly Action<UIElement> _detach;
        internal UIElementCollection(Action<UIElement> attach, Action<UIElement> detach) { _attach = attach; _detach = detach; }
        protected override void InsertItem(int index, UIElement item) { ArgumentNullException.ThrowIfNull(item); ArgumentOutOfRangeException.ThrowIfNegative(index); ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Count); _attach(item); base.InsertItem(index, item); }
        protected override void RemoveItem(int index) { _detach(this[index]); base.RemoveItem(index); }
        protected override void SetItem(int index, UIElement item) { ArgumentNullException.ThrowIfNull(item); _detach(this[index]); _attach(item); base.SetItem(index, item); }
        protected override void ClearItems() { foreach (var child in this) _detach(child); base.ClearItems(); }
    }
    public class Panel : FrameworkElement
    {
        public Panel() { Children = new(AddChildVisual, RemoveChildVisual); }
        public UIElementCollection Children { get; }
        public Brush? Background { get; set; }
        protected override void OnRender(DrawingContext drawingContext) { drawingContext.DrawRectangle(Background, null, new(0, 0, ActualWidth, ActualHeight)); }
    }
    public class Grid : Panel
    {
        protected override Size MeasureCore(Size availableSize)
        {
            double width = 0, height = 0;
            foreach (var child in Children) { child.Measure(availableSize); width = Math.Max(width, child.DesiredSize.Width); height = Math.Max(height, child.DesiredSize.Height); }
            return new(width, height);
        }
        protected override void ArrangeCore(Size finalSize) { foreach (var child in Children) child.Arrange(new(0, 0, finalSize.Width, finalSize.Height)); }
    }
    public enum Orientation { Horizontal, Vertical }
    public class StackPanel : Panel
    {
        public Orientation Orientation { get; set; } = Orientation.Vertical;
        protected override Size MeasureCore(Size availableSize)
        {
            double width = 0, height = 0;
            foreach (var child in Children)
            {
                child.Measure(Orientation == Orientation.Vertical ? new(availableSize.Width, double.PositiveInfinity) : new(double.PositiveInfinity, availableSize.Height));
                width = Orientation == Orientation.Vertical ? Math.Max(width, child.DesiredSize.Width) : width + child.DesiredSize.Width;
                height = Orientation == Orientation.Vertical ? height + child.DesiredSize.Height : Math.Max(height, child.DesiredSize.Height);
            }
            return new(width, height);
        }
        protected override void ArrangeCore(Size finalSize)
        {
            double offset = 0;
            foreach (var child in Children)
            {
                if (Orientation == Orientation.Vertical) { child.Arrange(new(0, offset, finalSize.Width, child.DesiredSize.Height)); offset += child.DesiredSize.Height; }
                else { child.Arrange(new(offset, 0, child.DesiredSize.Width, finalSize.Height)); offset += child.DesiredSize.Width; }
            }
        }
    }
    public class Border : FrameworkElement
    {
        private UIElement? _child;
        public UIElement? Child { get => _child; set { if (ReferenceEquals(_child, value)) return; if (_child is not null) RemoveChildVisual(_child); _child = value; if (value is not null) AddChildVisual(value); InvalidateVisual(); } }
        public Brush? Background { get; set; }
        public Brush? BorderBrush { get; set; }
        public Thickness BorderThickness { get; set; }
        public Thickness Padding { get; set; }
        public CornerRadius CornerRadius { get; set; }
        protected override Size MeasureCore(Size availableSize)
        {
            var horizontal = Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right;
            var vertical = Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
            Child?.Measure(new(Math.Max(0, availableSize.Width - horizontal), Math.Max(0, availableSize.Height - vertical)));
            return new((Child?.DesiredSize.Width ?? 0) + horizontal, (Child?.DesiredSize.Height ?? 0) + vertical);
        }
        protected override void ArrangeCore(Size finalSize) => Child?.Arrange(new(Padding.Left + BorderThickness.Left, Padding.Top + BorderThickness.Top, Math.Max(0, finalSize.Width - Padding.Left - Padding.Right - BorderThickness.Left - BorderThickness.Right), Math.Max(0, finalSize.Height - Padding.Top - Padding.Bottom - BorderThickness.Top - BorderThickness.Bottom)));
        protected override void OnRender(DrawingContext drawingContext)
        {
            if (CornerRadius.TopLeft != CornerRadius.TopRight || CornerRadius.TopLeft != CornerRadius.BottomLeft || CornerRadius.TopLeft != CornerRadius.BottomRight) throw new NotSupportedException("Only uniform corner radii are supported.");
            drawingContext.DrawRoundedRectangle(Background, BorderBrush is null ? null : new(BorderBrush, BorderThickness.Left), new(0, 0, ActualWidth, ActualHeight), CornerRadius.TopLeft, CornerRadius.TopLeft);
        }
    }
    public class TextBlock : FrameworkElement
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(TextBlock), new PropertyMetadata(string.Empty));
        public string Text { get => (string?)GetValue(TextProperty) ?? string.Empty; set { SetValue(TextProperty, value); InvalidateVisual(); } }
        public double FontSize { get; set; } = 12;
        public Brush Foreground { get; set; } = Brushes.Black;
        protected override Size MeasureCore(Size availableSize) => TextServices.Measure(Text, FontSize);
        protected override void OnRender(DrawingContext drawingContext) => drawingContext.DrawText(Text, Foreground, FontSize, new(0, 0));
    }
    public class Control : FrameworkElement
    {
        private FrameworkElement? _templateRoot;
        private ControlTemplate? _template;
        public double FontSize { get; set; } = 12;
        public Brush Foreground { get; set; } = Brushes.Black;
        public Brush? Background { get; set; }
        public ControlTemplate? Template
        {
            get => _template;
            set { if (_templateRoot is not null) RemoveChildVisual(_templateRoot); _templateRoot = null; _template = value; InvalidateVisual(); }
        }
        protected FrameworkElement? TemplateRoot => _templateRoot;
        public bool ApplyTemplate()
        {
            if (_templateRoot is not null || Template?.Factory is null) return false;
            _templateRoot = Template.Factory(this);
            AssignOwner(_templateRoot);
            AddChildVisual(_templateRoot);
            return true;
        }
        private void AssignOwner(FrameworkElement element)
        {
            element.TemplatedParent = this;
            element.RefreshBindings();
            if (element is ContentPresenter presenter) presenter.SetTemplateOwner(this);
            foreach (var child in element.VisualChildren.OfType<FrameworkElement>()) AssignOwner(child);
        }
        protected override Size MeasureCore(Size availableSize) { ApplyTemplate(); _templateRoot?.Measure(availableSize); return _templateRoot?.DesiredSize ?? new(); }
        protected override void ArrangeCore(Size finalSize) => _templateRoot?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));
    }
    public sealed class ControlTemplate
    {
        public ControlTemplate() { }
        public ControlTemplate(Type targetType) { TargetType = targetType; }
        public Type? TargetType { get; set; }
        public Func<Control, FrameworkElement>? Factory { get; set; }
    }
    public class ContentControl : Control
    {
        private object? _content;
        private UIElement? _contentVisual;
        public object? Content
        {
            get => _content;
            set
            {
                if (_contentVisual is not null) RemoveChildVisual(_contentVisual);
                _content = value;
                _contentVisual = value as UIElement;
                if (_contentVisual is not null) AddChildVisual(_contentVisual);
                InvalidateVisual();
            }
        }
        protected override Size MeasureCore(Size availableSize)
        {
            if (Template is not null) return base.MeasureCore(availableSize);
            if (_contentVisual is null && Content is not null) { _contentVisual = new TextBlock { Text = Content.ToString() ?? string.Empty, FontSize = FontSize, Foreground = Foreground }; AddChildVisual(_contentVisual); }
            _contentVisual?.Measure(availableSize);
            return _contentVisual?.DesiredSize ?? new();
        }
        protected override void ArrangeCore(Size finalSize) { if (Template is not null) base.ArrangeCore(finalSize); else _contentVisual?.Arrange(new(0, 0, finalSize.Width, finalSize.Height)); }
    }
    public class ContentPresenter : ContentControl
    {
        internal void SetTemplateOwner(Control owner) { FontSize = owner.FontSize; Foreground = owner.Foreground; if (Content is null && owner is ContentControl content) Content = content.Content; }
    }
    public class Button : Primitives.ButtonBase;
}
namespace System.Windows.Controls.Primitives
{
    public class ButtonBase : ContentControl
    {
        public static readonly RoutedEvent ClickEvent = new(nameof(Click));
        /// <summary>Observes click events using the routed-event subscription lifetime.</summary>
        public IObservable<RoutedEventArgs> ObserveClick() => ObserveEvent(ClickEvent);
        public event EventHandler<RoutedEventArgs> Click { add => AddHandler(ClickEvent, value); remove => RemoveHandler(ClickEvent, value); }
    }
}



