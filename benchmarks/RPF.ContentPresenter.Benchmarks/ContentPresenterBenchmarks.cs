// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;

namespace RPF.ContentPresenter.Benchmarks;

/// <summary>Measures a content control whose control template presents its content through a content presenter.</summary>
public class ContentPresenterBenchmarks
{
    /// <summary>The width and height of the layout slot.</summary>
    private const double Extent = 400;

    /// <summary>The smaller width used to force a new arrange.</summary>
    private const double Narrow = 300;

    /// <summary>The width of the first element content.</summary>
    private const double FirstElementWidth = 150;

    /// <summary>The width of the second element content.</summary>
    private const double SecondElementWidth = 75;

    /// <summary>The layout slot.</summary>
    private static readonly Size Slot = new(Extent, Extent);

    /// <summary>The template whose visual tree is a border around a content presenter.</summary>
    private static readonly ControlTemplate Template = CreateTemplate();

    /// <summary>The data template of the data content.</summary>
    private static readonly DataTemplate ItemTemplate = CreateItemTemplate();

    /// <summary>The content control measured in the steady state.</summary>
    private ContentControl _control = null!;

    /// <summary>The first content value.</summary>
    private object _first = null!;

    /// <summary>The second content value of the same kind.</summary>
    private object _second = null!;

    /// <summary>Whether the second content is shown.</summary>
    private bool _showsSecond;

    /// <summary>Whether the narrow width is used.</summary>
    private bool _narrow;

    /// <summary>Gets or sets the kind of the presented content.</summary>
    [Params(PresentedContent.Text, PresentedContent.Element, PresentedContent.Data)]
    public PresentedContent Content { get; set; }

    /// <summary>Creates the measured control and applies its template.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer ??= new FixedTextMeasurer();
        (_first, _second) = CreateContent(Content);
        _control = CreateControl(_first);
        _ = Layout(_control, Extent);
    }

    /// <summary>Invalidates the layout of the template and measures and arranges the control again.</summary>
    /// <returns>The desired width.</returns>
    [Benchmark]
    public double Relayout()
    {
        _narrow = !_narrow;
        return Layout(_control, _narrow ? Narrow : Extent);
    }

    /// <summary>Replaces the content with a value of the same kind and lays the control out.</summary>
    /// <returns>The desired width.</returns>
    [Benchmark]
    public double SwapContent()
    {
        _showsSecond = !_showsSecond;
        _control.Content = _showsSecond ? _second : _first;
        return Layout(_control, Extent);
    }

    /// <summary>Creates a control, applies its template and presents the content for the first time; element content is a new element, since an element has one parent.</summary>
    /// <returns>The desired width.</returns>
    [Benchmark]
    public double ApplyTemplate()
    {
        var control = CreateControl(Content == PresentedContent.Element ? new Border { Width = FirstElementWidth } : _first);
        var width = Layout(control, Extent);
        control.Content = null;
        return width;
    }

    /// <summary>Measures and arranges a control in a square slot of the given width.</summary>
    /// <param name="control">The control.</param>
    /// <param name="width">The width of the slot.</param>
    /// <returns>The desired width.</returns>
    private static double Layout(ContentControl control, double width)
    {
        control.Width = width;
        control.Measure(Slot);
        control.Arrange(new(0, 0, width, Extent));
        return control.DesiredSize.Width;
    }

    /// <summary>Creates a templated content control.</summary>
    /// <param name="content">The content.</param>
    /// <returns>The control.</returns>
    private static ContentControl CreateControl(object content) => new()
    {
        Template = Template,
        ContentTemplate = content is Item ? ItemTemplate : null,
        Content = content,
    };

    /// <summary>Creates two content values of one kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The values.</returns>
    private static (object First, object Second) CreateContent(PresentedContent kind) => kind switch
    {
        PresentedContent.Element => (new Border { Width = FirstElementWidth }, new Border { Width = SecondElementWidth }),
        PresentedContent.Data => (new Item("first"), new Item("second")),
        _ => ("First text", "Second text"),
    };

    /// <summary>Creates the control template.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateTemplate()
    {
        var border = new FrameworkElementFactory(typeof(Border));
        border.AppendChild(new(typeof(System.Windows.Controls.ContentPresenter)));
        var template = new ControlTemplate(typeof(ContentControl)) { VisualTree = border };
        template.Seal();
        return template;
    }

    /// <summary>Creates the data template of the data content.</summary>
    /// <returns>The template.</returns>
    private static DataTemplate CreateItemTemplate()
    {
        var text = new FrameworkElementFactory(typeof(TextBlock));
        text.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding(nameof(Item.Name)));
        var template = new DataTemplate(typeof(Item)) { VisualTree = text };
        template.Seal();
        return template;
    }

    /// <summary>Data shown through a data template.</summary>
    /// <param name="Name">The shown name.</param>
    public sealed record Item(string Name);
}
