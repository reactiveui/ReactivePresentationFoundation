// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides control behavior.</summary>
public class Control : FrameworkElement
{
    /// <summary>Stores the template root.</summary>
    private FrameworkElement? _templateRoot;

    /// <summary>Gets or sets the font size.</summary>
    public double FontSize { get; set; } = 12;

    /// <summary>Gets or sets the foreground.</summary>
    public Brush Foreground { get; set; } = Brushes.Black;

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get; set; }

    /// <summary>Gets or sets the template.</summary>
    public ControlTemplate? Template
    {
        get => field;
        set
        {
            if (_templateRoot is not null)
            {
                RemoveChildVisual(_templateRoot);
            }

            _templateRoot = null;
            field = value;
            InvalidateVisual();
        }
    }

    /// <summary>Gets the template root.</summary>
    protected FrameworkElement? TemplateRoot => _templateRoot;

    /// <summary>Performs the apply template operation.</summary>
    /// <returns>The operation result.</returns>
    public bool ApplyTemplate()
    {
        if (_templateRoot is not null || Template?.Factory is null)
        {
            return false;
        }

        _templateRoot = Template.Factory(this);
        AssignOwner(_templateRoot);
        AddChildVisual(_templateRoot);
        return true;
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
