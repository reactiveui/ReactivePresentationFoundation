// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides control behavior.</summary>
public class Control : FrameworkElement
{
    /// <summary>Identifies the font size.</summary>
    public static readonly DependencyProperty FontSizeProperty = DependencyProperty.Register(
        nameof(FontSize),
        typeof(double),
        typeof(Control),
        new FrameworkPropertyMetadata(12.0, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the foreground brush.</summary>
    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(
        nameof(Foreground),
        typeof(Brush),
        typeof(Control),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.Inherits));

    /// <summary>Identifies the background brush.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(Control));

    /// <summary>Identifies the default content inset.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Control),
        new(default(Thickness)),
        static value => value is Thickness padding && IsValidPadding(in padding));

    /// <summary>Identifies the control template.</summary>
    public static readonly DependencyProperty TemplateProperty = DependencyProperty.Register(nameof(Template), typeof(ControlTemplate), typeof(Control));

    /// <summary>Stores the template root.</summary>
    private FrameworkElement? _templateRoot;

    /// <summary>Stores the active template condition subscriptions.</summary>
    private TemplateTriggerEvaluator? _templateTriggers;

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize { get => (double?)GetValue(FontSizeProperty) ?? (double?)FontSizeProperty.DefaultMetadata.DefaultValue ?? double.NaN; set => SetValue(FontSizeProperty, value); }

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get => (Brush?)GetValue(ForegroundProperty) ?? Brushes.Black; set => SetValue(ForegroundProperty, value); }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Gets or sets the space between default content and its control boundary.</summary>
    public Thickness Padding { get => (Thickness?)GetValue(PaddingProperty) ?? default; set => SetValue(PaddingProperty, value); }

    /// <summary>Gets or sets the template.</summary>
    public ControlTemplate? Template { get => (ControlTemplate?)GetValue(TemplateProperty); set => SetValue(TemplateProperty, value); }

    /// <summary>Gets the template root.</summary>
    protected FrameworkElement? TemplateRoot => _templateRoot;

    /// <summary>Performs the apply template operation.</summary>
    /// <returns>The operation result.</returns>
    public bool ApplyTemplate()
    {
        var template = Template;
        if (_templateRoot is not null || template?.Factory is null)
        {
            return false;
        }

        _templateRoot = template.Factory(this);
        AssignOwner(_templateRoot);
        AddChildVisual(_templateRoot);
        if (template.Triggers.Count == 0)
        {
            return true;
        }

        _templateTriggers = new(this, template);

        return true;
    }

    /// <summary>Finds an element in the active template.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The named element or null.</returns>
    internal object? FindTemplateName(string name) => _templateRoot?.FindName(name);

    /// <summary>Finds an element in the active template.</summary>
    /// <param name="childName">The element name.</param>
    /// <returns>The named dependency object or null.</returns>
    protected DependencyObject? GetTemplateChild(string childName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(childName);
        return FindTemplateName(childName) as DependencyObject;
    }

    /// <summary>Performs the measure core operation.</summary>
    /// <param name = "availableSize">The availableSize value.</param>
    /// <returns>The operation result.</returns>
    protected override Size MeasureCore(Size availableSize)
    {
        _ = ApplyTemplate();
        _templateRoot?.Measure(availableSize);
        return _templateRoot?.DesiredSize ?? new();
    }

    /// <summary>Performs the arrange core operation.</summary>
    /// <param name = "finalSize">The finalSize value.</param>
    protected override void ArrangeCore(Size finalSize) => _templateRoot?.Arrange(new(0, 0, finalSize.Width, finalSize.Height));

    /// <summary>Invalidates the visual tree when appearance or template changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        if (args.Property == TemplateProperty && _templateRoot is not null)
        {
            _templateTriggers?.Detach();
            _templateTriggers = null;
            RemoveChildVisual(_templateRoot);
            _templateRoot = null;
        }

        if (_templateRoot is not null)
        {
            AssignOwner(_templateRoot);
        }

        InvalidateVisual();
    }

    /// <summary>Validates finite nonnegative content insets.</summary>
    /// <param name="padding">The requested insets.</param>
    /// <returns>Whether every inset is valid.</returns>
    private static bool IsValidPadding(in Thickness padding) =>
        double.IsFinite(padding.Left) && padding.Left >= 0
        && double.IsFinite(padding.Top) && padding.Top >= 0
        && double.IsFinite(padding.Right) && padding.Right >= 0
        && double.IsFinite(padding.Bottom) && padding.Bottom >= 0;

    /// <summary>Performs the assign owner operation.</summary>
    /// <param name = "element">The element value.</param>
    private void AssignOwner(FrameworkElement element)
    {
        element.TemplatedParent = this;
        element.RefreshBindings();
        if (element is ContentPresenter presenter)
        {
            presenter.SetTemplateOwner(this);
        }

        foreach (var visual in element.VisualChildren)
        {
            if (visual is FrameworkElement child)
            {
                AssignOwner(child);
            }
        }
    }
}
