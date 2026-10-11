// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Themes/Generic.xaml.
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Windows.Themes;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Builds the default style of the tooltip, which WPF reads from its theme dictionary.</content>
public partial class RibbonToolTip
{
    /// <summary>The name of the chrome that draws the shadow.</summary>
    private const string ShadowName = "Shadow";

    /// <summary>The name of the outer border.</summary>
    private const string BorderName = "Border";

    /// <summary>The name of the border with the highlight.</summary>
    private const string InnerBorderName = "InnerBorder";

    /// <summary>The name of the grid with the title, the image and the description.</summary>
    private const string HeaderName = "Header";

    /// <summary>The name of the image beside the description.</summary>
    private const string ImageName = "Image";

    /// <summary>The name of the separator above the footer.</summary>
    private const string SeparatorName = "Separator";

    /// <summary>The name of the grid with the footer.</summary>
    private const string FooterName = "Footer";

    /// <summary>The name of the image in the footer.</summary>
    private const string FooterImageName = "FooterImage";

    /// <summary>The width of a tooltip with an image.</summary>
    private const double WidthWithImage = 318;

    /// <summary>The width of a tooltip without an image.</summary>
    private const double WidthWithoutImage = 210;

    /// <summary>The smallest height of a tooltip that has more than a title.</summary>
    private const double SmallestHeight = 50;

    /// <summary>The radius of the corners of the tooltip.</summary>
    private const double Corner = 2;

    /// <summary>The number of columns of the header, which the title and a description without an image span.</summary>
    private const int HeaderColumns = 2;

    /// <summary>The space the shadow takes on the right and below the tooltip.</summary>
    private const double ShadowSize = 5;

    /// <summary>The color of the shadow.</summary>
    private static readonly Color ShadowColor = Color.FromArgb(0x71, 0x00, 0x00, 0x00);

    /// <summary>The padding of the tooltip.</summary>
    private static readonly Thickness DefaultPadding = new(5, 5, 5, 4);

    /// <summary>The margin of the image beside the description.</summary>
    private static readonly Thickness ImageMargin = new(7, 9, 6, 4);

    /// <summary>The margin of the description.</summary>
    private static readonly Thickness DescriptionMargin = new(8, 8, 0, 0);

    /// <summary>The margin of the separator above the footer.</summary>
    private static readonly Thickness SeparatorMargin = new(0, 6, 0, 0);

    /// <summary>The margin of the footer.</summary>
    private static readonly Thickness FooterMargin = new(0, 4, 0, 0);

    /// <summary>The margin of the image in the footer.</summary>
    private static readonly Thickness FooterImageMargin = new(0, 0, 7, 0);

    /// <summary>The margin of the description in the footer.</summary>
    private static readonly Thickness FooterDescriptionMargin = new(0, 0, 6, 0);

    /// <summary>Creates the default style: the colors of the ribbon, the status font of the system, and the template.</summary>
    /// <returns>The style.</returns>
    private static Style CreateDefaultStyle()
    {
        var style = new Style(typeof(RibbonToolTip));
        style.Setters.Add(new Setter(BackgroundProperty, TemplateTree.RibbonValue(BackgroundProperty)));
        style.Setters.Add(new Setter(BorderBrushProperty, TemplateTree.RibbonValue(BorderBrushProperty)));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(FontSizeProperty, new DynamicResourceExtension(SystemFonts.StatusFontSizeKey)));
        style.Setters.Add(new Setter(FontStyleProperty, new DynamicResourceExtension(SystemFonts.StatusFontStyleKey)));
        style.Setters.Add(new Setter(FontWeightProperty, new DynamicResourceExtension(SystemFonts.StatusFontWeightKey)));
        style.Setters.Add(new Setter(FontFamilyProperty, new DynamicResourceExtension(SystemFonts.StatusFontFamilyKey)));
        style.Setters.Add(new Setter(ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey)));
        style.Setters.Add(new Setter(HasDropShadowProperty, new DynamicResourceExtension(SystemParameters.DropShadowKey)));
        style.Setters.Add(new Setter(HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style.Setters.Add(new Setter(VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style.Setters.Add(new Setter(PaddingProperty, DefaultPadding));
        style.Setters.Add(new Setter(PlacementProperty, PlacementMode.Mouse));
        style.Setters.Add(new Setter(WidthProperty, WidthWithImage));
        style.Setters.Add(new Setter(TemplateProperty, CreateDefaultTemplate()));
        return style;
    }

    /// <summary>Creates the default template with the triggers that hide the parts the tooltip has no content for.</summary>
    /// <returns>The template.</returns>
    private static ControlTemplate CreateDefaultTemplate()
    {
        var template = new ControlTemplate(typeof(RibbonToolTip)) { Factory = CreateTemplateTree };
        AddTrigger(template, HasHeaderProperty, false, new Setter(VisibilityProperty, Visibility.Collapsed, HeaderName));
        AddTrigger(
            template,
            ImageSourceProperty,
            null,
            new Setter(VisibilityProperty, Visibility.Collapsed, ImageName),
            new Setter(Grid.ColumnProperty, 0, nameof(Description)),
            new Setter(Grid.ColumnSpanProperty, HeaderColumns, nameof(Description)),
            new Setter(WidthProperty, WidthWithoutImage));
        AddTrigger(template, HasFooterProperty, true, new Setter(VisibilityProperty, Visibility.Visible, SeparatorName), new Setter(VisibilityProperty, Visibility.Visible, FooterName));
        AddTrigger(template, FooterDescriptionProperty, null, new Setter(VisibilityProperty, Visibility.Collapsed, nameof(FooterDescription)));
        AddTrigger(
            template,
            HasDropShadowProperty,
            true,
            new Setter(MarginProperty, new Thickness(0, 0, ShadowSize, ShadowSize), ShadowName),
            new Setter(SystemDropShadowChrome.ColorProperty, ShadowColor, ShadowName));
        template.Triggers.Add(TemplateTree.CreateHighContrastTrigger(
            new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.InfoBrushKey), BorderName),
            new Setter(Documents.TextElement.ForegroundProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey), BorderName),
            new Setter(Border.BorderBrushProperty, new DynamicResourceExtension(SystemColors.InfoTextBrushKey), BorderName),
            new Setter(Border.BackgroundProperty, Brushes.Transparent, InnerBorderName),
            new Setter(SystemDropShadowChrome.ColorProperty, Colors.Transparent, ShadowName)));
        AddTrigger(template, IsPlacementTargetInRibbonGroupProperty, true, new Setter(PlacementProperty, PlacementMode.Custom));

        // A tooltip that only has a title is as small as its title.
        var titleOnly = new MultiTrigger();
        titleOnly.Conditions.Add(new(ImageSourceProperty, null));
        titleOnly.Conditions.Add(new(DescriptionProperty, null));
        titleOnly.Conditions.Add(new(HasFooterProperty, false));
        titleOnly.Setters.Add(new Setter(MinHeightProperty, 0.0, BorderName));
        titleOnly.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Normal, nameof(Title)));
        titleOnly.Setters.Add(new Setter(VisibilityProperty, Visibility.Collapsed, nameof(Description)));
        titleOnly.Setters.Add(new Setter(WidthProperty, double.NaN));
        template.Triggers.Add(titleOnly);
        return template;
    }

    /// <summary>Adds a trigger on a property of the tooltip to a template.</summary>
    /// <param name="template">The template.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value the trigger is active for.</param>
    /// <param name="setters">The setters of the trigger.</param>
    private static void AddTrigger(ControlTemplate template, DependencyProperty property, object value, params Setter[] setters)
    {
        var trigger = new Trigger { Property = property, Value = value };
        foreach (var setter in setters)
        {
            trigger.Setters.Add(setter);
        }

        template.Triggers.Add(trigger);
    }

    /// <summary>Builds the tree of the default template.</summary>
    /// <param name="owner">The tooltip.</param>
    /// <returns>The root of the tree.</returns>
    private static SystemDropShadowChrome CreateTemplateTree(Control owner)
    {
        var shadow = new SystemDropShadowChrome { SnapsToDevicePixels = true, CornerRadius = new(Corner) };
        shadow.SetTemplateValue(SystemDropShadowChrome.ColorProperty, Colors.Transparent);
        RenderOptions.SetClearTypeHint(shadow, ClearTypeHint.Enabled);
        var names = TemplateTree.CreateNames(shadow);
        _ = TemplateTree.Named(names, ShadowName, shadow);

        var border = TemplateTree.Named(names, BorderName, new Border { CornerRadius = new(Corner) });
        border.SetTemplateValue(MinHeightProperty, SmallestHeight);
        TemplateTree.Bind(border, Border.BackgroundProperty, owner, BackgroundProperty);
        TemplateTree.Bind(border, Border.BorderThicknessProperty, owner, BorderThicknessProperty);
        TemplateTree.Bind(border, Border.BorderBrushProperty, owner, BorderBrushProperty);
        shadow.Child = border;

        var innerBorder = TemplateTree.Named(names, InnerBorderName, new Border
        {
            BorderThickness = default,
            BorderBrush = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            CornerRadius = new(Corner),
        });
        innerBorder.SetTemplateValue(Border.BackgroundProperty, CreateHighlight());
        TemplateTree.Bind(innerBorder, Border.PaddingProperty, owner, PaddingProperty);
        border.Child = innerBorder;

        var separator = TemplateTree.Named(names, SeparatorName, new RibbonSeparator { Margin = SeparatorMargin });
        separator.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);
        TemplateTree.Bind(separator, BorderBrushProperty, owner, BorderBrushProperty);

        var panel = new StackPanel();
        _ = panel.Children.Add(CreateHeader(owner, names));
        _ = panel.Children.Add(separator);
        _ = panel.Children.Add(CreateFooter(owner, names));
        innerBorder.Child = panel;
        return shadow;
    }

    /// <summary>Creates the highlight that lies over the background of the tooltip.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateHighlight()
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = new(0, 1) };
        brush.GradientStops.Add(new(Color.FromArgb(0xCA, 0xFF, 0xFF, 0xFF), 0));
        brush.GradientStops.Add(new(Color.FromArgb(0x20, 0xFF, 0xFF, 0xFF), 1));
        brush.Freeze();
        return brush;
    }

    /// <summary>Builds the header: the title above the image and the description.</summary>
    /// <param name="owner">The tooltip.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The header.</returns>
    private static Grid CreateHeader(Control owner, NameScope names)
    {
        var header = TemplateTree.Named(names, HeaderName, CreateTwoByTwoGrid(GridLength.Auto));
        var title = TemplateTree.Named(names, nameof(Title), new TextBlock { TextWrapping = TextWrapping.Wrap });
        title.SetTemplateValue(TextBlock.FontWeightProperty, FontWeights.Bold);
        TemplateTree.Bind(title, TextBlock.TextProperty, owner, TitleProperty);
        Grid.SetColumnSpan(title, HeaderColumns);

        var image = TemplateTree.Named(names, ImageName, new Image { Margin = ImageMargin, Stretch = Stretch.None });
        TemplateTree.Bind(image, Image.SourceProperty, owner, ImageSourceProperty);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        Grid.SetRow(image, 1);

        var description = TemplateTree.Named(names, nameof(Description), new TextBlock { Margin = DescriptionMargin, TextWrapping = TextWrapping.Wrap });
        TemplateTree.Bind(description, TextBlock.TextProperty, owner, DescriptionProperty);
        TemplateTree.Bind(description, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);
        Grid.SetRow(description, 1);
        description.SetTemplateValue(Grid.ColumnProperty, 1);

        _ = header.Children.Add(title);
        _ = header.Children.Add(image);
        _ = header.Children.Add(description);
        return header;
    }

    /// <summary>Builds the footer: an image beside a title and a description.</summary>
    /// <param name="owner">The tooltip.</param>
    /// <param name="names">The name scope of the tree.</param>
    /// <returns>The footer.</returns>
    private static Grid CreateFooter(Control owner, NameScope names)
    {
        var footer = TemplateTree.Named(names, FooterName, CreateTwoByTwoGrid(new(1, GridUnitType.Star)));
        footer.Margin = FooterMargin;
        footer.SetTemplateValue(VisibilityProperty, Visibility.Collapsed);

        var image = TemplateTree.Named(names, FooterImageName, new Image { Margin = FooterImageMargin, Stretch = Stretch.None });
        TemplateTree.Bind(image, Image.SourceProperty, owner, FooterImageSourceProperty);
        TemplateTree.Bind(image, HorizontalAlignmentProperty, owner, HorizontalContentAlignmentProperty);

        var title = TemplateTree.Named(names, nameof(FooterTitle), new TextBlock { FontWeight = FontWeights.Bold, TextWrapping = TextWrapping.Wrap });
        TemplateTree.Bind(title, TextBlock.TextProperty, owner, FooterTitleProperty);
        Grid.SetColumn(title, 1);

        var description = TemplateTree.Named(names, nameof(FooterDescription), new TextBlock { Margin = FooterDescriptionMargin, TextWrapping = TextWrapping.Wrap });
        TemplateTree.Bind(description, TextBlock.TextProperty, owner, FooterDescriptionProperty);
        Grid.SetColumn(description, 1);
        Grid.SetRow(description, 1);

        _ = footer.Children.Add(image);
        _ = footer.Children.Add(title);
        _ = footer.Children.Add(description);
        return footer;
    }

    /// <summary>Creates a grid with a column as wide as its content beside one that takes the rest, and two rows.</summary>
    /// <param name="secondRowHeight">The height of the second row; the first is as high as its content.</param>
    /// <returns>The grid.</returns>
    private static Grid CreateTwoByTwoGrid(GridLength secondRowHeight)
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new() { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new());
        grid.RowDefinitions.Add(new() { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new() { Height = secondRowHeight });
        return grid;
    }
}
