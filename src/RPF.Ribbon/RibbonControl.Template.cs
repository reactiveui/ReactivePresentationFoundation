// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Globalization;
using System.Windows.Data;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the control, which WPF reads from its theme dictionary.</content>
public partial class RibbonControl
{
    /// <summary>The path from the control to one of the widths of its size.</summary>
    private const string SizeWidthPath = "(0).(1)";

    /// <summary>
    /// Creates the default style: the control presents its content, and takes its width, its smallest and its largest width from its
    /// size when they are given in pixels.
    /// </summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonControl));
        style.Setters.Add(new Setter(TemplateProperty, new ControlTemplate(typeof(RibbonControl)) { Factory = CreateTemplateTree }));
        style.Triggers.Add(CreatePixelWidthTrigger(MinWidthProperty, RibbonControlSizeDefinition.MinWidthProperty));
        style.Triggers.Add(CreatePixelWidthTrigger(MaxWidthProperty, RibbonControlSizeDefinition.MaxWidthProperty));
        style.Triggers.Add(CreatePixelWidthTrigger(WidthProperty, RibbonControlSizeDefinition.WidthProperty));
        var automatic = new DataTrigger { Binding = CreateWidthBinding(RibbonControlSizeDefinition.WidthProperty, WidthPart.Unit), Value = RibbonControlLengthUnitType.Auto };
        automatic.Setters.Add(new Setter(WidthProperty, double.NaN));
        style.Triggers.Add(automatic);
        return style;
    }

    /// <summary>Creates the trigger that gives the control one of the widths of its size while that width is given in pixels.</summary>
    /// <param name="target">The width property of the control.</param>
    /// <param name="source">The width property of the size.</param>
    /// <returns>The trigger.</returns>
    private static DataTrigger CreatePixelWidthTrigger(DependencyProperty target, DependencyProperty source)
    {
        var trigger = new DataTrigger { Binding = CreateWidthBinding(source, WidthPart.Unit), Value = RibbonControlLengthUnitType.Pixel };
        trigger.Setters.Add(new Setter(target, CreateWidthBinding(source, WidthPart.Value)));
        return trigger;
    }

    /// <summary>Creates a binding to the unit or to the value of one of the widths of the size of the control.</summary>
    /// <param name="source">The width property of the size.</param>
    /// <param name="part">The part of the width.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateWidthBinding(DependencyProperty source, WidthPart part) => new()
    {
        RelativeSource = new(RelativeSourceMode.Self),
        Path = new(SizeWidthPath, ControlSizeDefinitionProperty, source),
        Converter = part == WidthPart.Unit ? WidthPartConverter.Unit : WidthPartConverter.Value,
    };

    /// <summary>Builds the tree of the default template.</summary>
    /// <param name="owner">The control.</param>
    /// <returns>The content presenter, which is the whole tree.</returns>
    private static RibbonContentPresenter CreateTemplateTree(Control owner)
    {
        var presenter = new RibbonContentPresenter();
        return TemplateTree.Named(TemplateTree.CreateNames(presenter), ContentPresenterPart, presenter);
    }

    /// <summary>
    /// Takes one part of a width of the size. WPF's theme reads the part with a property path, which needs reflection over the width;
    /// a converter reads it directly.
    /// </summary>
    /// <param name="part">The part to take.</param>
    private sealed class WidthPartConverter(WidthPart part) : IValueConverter
    {
        /// <summary>Gets the converter that takes the unit.</summary>
        internal static WidthPartConverter Unit { get; } = new(WidthPart.Unit);

        /// <summary>Gets the converter that takes the value.</summary>
        internal static WidthPartConverter Value { get; } = new(WidthPart.Value);

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not RibbonControlLength length)
            {
                return DependencyProperty.UnsetValue;
            }

            return part == WidthPart.Unit ? length.RibbonControlLengthUnitType : length.Value;
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => DependencyProperty.UnsetValue;
    }
}
