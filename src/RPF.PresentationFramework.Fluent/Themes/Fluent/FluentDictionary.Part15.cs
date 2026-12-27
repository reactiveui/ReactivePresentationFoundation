// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Microsoft.Windows.Themes;

/// <summary>Part 15 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Creates top level resource 144 of the dictionary (line 3331 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create311()
    {
        return new(typeof(Page), (Style)_resources[ResourceKeys.DefaultPageStyle]!);
    }

    /// <summary>Creates top level resource 146 of the dictionary (line 3346 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create313()
    {
        var style1 = new Style(typeof(PasswordBox));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, null));
        style1.Setters.Add(new Setter(FrameworkElement.ContextMenuProperty, new DynamicResourceExtension(ResourceKeys.DefaultPasswordBoxContextMenu)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(PasswordBox.CaretBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlForeground)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(ResourceKeys.TextControlBackground)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TextControlBorderBrush")));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.PasswordBoxBorderThemeThickness]!));
        style1.Setters.Add(new Setter(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Hidden));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.IBeam));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinHeight)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemeMinWidth)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, new DynamicResourceExtension(ResourceKeys.TextControlThemePadding)));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.AllowDropProperty, true));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.VerticalFirst));
        style1.Setters.Add(new Setter(PasswordBox.PasswordCharProperty, '\u25cf'));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(PasswordBox.SelectionBrushProperty, new DynamicResourceExtension(ResourceKeys.TextControlSelectionHighlightColor)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        var border4 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border4.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border4.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border4.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        Create314(border4);
        grid3.AppendChild(border4);
        Create67(grid3);
        var controlTemplate2 = new ControlTemplate(typeof(PasswordBox)) { VisualTree = grid3 };
        Create316(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 147 of the dictionary (line 3398 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create317()
    {
        return new(typeof(PasswordBox), (Style)_resources[ResourceKeys.DefaultPasswordBoxStyle]!);
    }

    /// <summary>Creates top level resource 149 of the dictionary (line 3470 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create323()
    {
        var style1 = new Style(typeof(RadioButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RadioButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RadioButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("RadioButtonBorderBrush")));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text4)));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.RadioButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Top));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double120));
        style1.Setters.Add(new Setter(KeyboardNavigation.IsTabStopProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextRootBorder);
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        border3.SetValue(VisualStateManager.VisualStateGroupsProperty, ThemeBuildSupport.Groups(Create324));
        var grid4 = new FrameworkElementFactory(typeof(Grid), TextRootGrid);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("20"));
        grid4.AppendChild(columnDefinition5);
        var columnDefinition6 = new FrameworkElementFactory(typeof(ColumnDefinition));
        Create56(columnDefinition6);
        grid4.AppendChild(columnDefinition6);
        Create326(grid4);
        border3.AppendChild(grid4);
        var controlTemplate2 = new ControlTemplate(typeof(RadioButton)) { VisualTree = border3 };
        Create331(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3519 of the XAML).</summary>
    /// <param name="grid4">The object to add to.</param>
    private void Create326(FrameworkElementFactory grid4)
    {
        var grid7 = new FrameworkElementFactory(typeof(Grid));
        grid7.SetValue(FrameworkElement.HeightProperty, Double32);
        grid7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var ellipse8 = new FrameworkElementFactory(typeof(Ellipse), TextOuterEllipse);
        ellipse8.SetValue(FrameworkElement.WidthProperty, Double20);
        ellipse8.SetValue(FrameworkElement.HeightProperty, Double20);
        ellipse8.SetResourceReference(Shape.FillProperty, "RadioButtonOuterEllipseFill");
        ellipse8.SetResourceReference(Shape.StrokeProperty, "RadioButtonOuterEllipseStroke");
        ellipse8.SetValue(Shape.StrokeThicknessProperty, (double)_resources[ResourceKeys.RadioButtonStrokeThickness]!);
        ellipse8.SetValue(FrameworkElement.UseLayoutRoundingProperty, false);
        grid7.AppendChild(ellipse8);
        var ellipse9 = new FrameworkElementFactory(typeof(Ellipse), TextCheckOuterEllipse);
        ellipse9.SetValue(FrameworkElement.WidthProperty, Double20);
        ellipse9.SetValue(FrameworkElement.HeightProperty, Double20);
        ellipse9.SetResourceReference(Shape.FillProperty, "RadioButtonOuterEllipseCheckedFill");
        ellipse9.SetValue(UIElement.OpacityProperty, 0.0);
        ellipse9.SetResourceReference(Shape.StrokeProperty, "RadioButtonOuterEllipseCheckedStroke");
        ellipse9.SetValue(Shape.StrokeThicknessProperty, (double)_resources[ResourceKeys.RadioButtonStrokeThickness]!);
        ellipse9.SetValue(FrameworkElement.UseLayoutRoundingProperty, false);
        grid7.AppendChild(ellipse9);
        var ellipse10 = new FrameworkElementFactory(typeof(Ellipse), TextCheckGlyph);
        ellipse10.SetValue(FrameworkElement.WidthProperty, (double)_resources[ResourceKeys.RadioButtonCheckGlyphSize]!);
        ellipse10.SetValue(FrameworkElement.HeightProperty, (double)_resources[ResourceKeys.RadioButtonCheckGlyphSize]!);
        ellipse10.SetResourceReference(Shape.FillProperty, "RadioButtonCheckGlyphFill");
        ellipse10.SetValue(UIElement.RenderTransformOriginProperty, ThemeBuildSupport.PointOf(Text05052));
        ellipse10.SetValue(UIElement.OpacityProperty, 0.0);
        ellipse10.SetResourceReference(Shape.StrokeProperty, "CircleElevationBorderBrush");
        ellipse10.SetValue(FrameworkElement.UseLayoutRoundingProperty, false);
        Create327(ellipse10);
        grid7.AppendChild(ellipse10);
        Create329(grid7);
        grid4.AppendChild(grid7);
        Create330(grid4);
    }

    /// <summary>Creates top level resource 150 of the dictionary (line 3619 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create334()
    {
        return new(typeof(RadioButton), (Style)_resources[ResourceKeys.DefaultRadioButtonStyle]!);
    }

    /// <summary>Creates top level resource 151 of the dictionary (line 3623 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create335()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("RepeatButtonBackground")));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("RepeatButtonForeground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension(ResourceKeys.ControlElevationBorderBrush)));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, (Thickness)_resources[ResourceKeys.RepeatButtonBorderThemeThickness]!));
        style1.Setters.Add(new Setter(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.RepeatButtonPadding]!));
        style1.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left));
        style1.Setters.Add(new Setter(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Center));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
        style1.Setters.Add(new Setter(Border.CornerRadiusProperty, new DynamicResourceExtension(ResourceKeys.ControlCornerRadius)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var border3 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        border3.SetValue(FrameworkElement.MinWidthProperty, new TemplateBindingExtension(FrameworkElement.MinWidthProperty));
        border3.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border3.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        border3.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.HorizontalAlignmentProperty));
        border3.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(FrameworkElement.VerticalAlignmentProperty));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border3.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border3.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border3.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter), TextContentPresenter);
        Create336(contentPresenter4);
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        Create337(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 152 of the dictionary (line 3663 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create338()
    {
        return new(typeof(RepeatButton), (Style)_resources[ResourceKeys.DefaultRepeatButtonStyle]!);
    }

    /// <summary>Creates top level resource 153 of the dictionary (line 3668 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create339()
    {
        var style1 = new Style(typeof(ResizeGrip));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(ResourceKeys.ResizeGripMinWidth)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(ResourceKeys.ResizeGripMinHeight)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var textBlock4 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock4.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock4.SetValue(TextBlock.TextProperty, (string)_resources[ResourceKeys.ResizeGripIconGlyph]!);
        textBlock4.SetResourceReference(TextBlock.FontSizeProperty, ResourceKeys.ResizeGripIconSize);
        textBlock4.SetResourceReference(TextBlock.ForegroundProperty, "ResizeGripForeground");
        grid3.AppendChild(textBlock4);
        var controlTemplate2 = new ControlTemplate(typeof(ResizeGrip)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 154 of the dictionary (line 3683 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create340()
    {
        return new(typeof(ResizeGrip), (Style)_resources[ResourceKeys.DefaultResizeGripStyle]!);
    }

    /// <summary>Creates top level resource 156 of the dictionary (line 3737 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create345()
    {
        return new(typeof(RichTextBox), (Style)_resources[ResourceKeys.DefaultRichTextBoxStyle]!);
    }

    /// <summary>Creates top level resource 157 of the dictionary (line 3747 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create346()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("ScrollBarButtonArrowForeground")));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, (double)_resources[ResourceKeys.LineButtonWidth]!));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, (double)_resources[ResourceKeys.LineButtonHeight]!));
        style1.Setters.Add(new Setter(Control.FontSizeProperty, (double)_resources[ResourceKeys.ScrollBarButtonArrowIconFontSize]!));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var border3 = new FrameworkElementFactory(typeof(Border), TextBorder);
        border3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        border3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        border3.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(FrameworkElement.MarginProperty));
        border3.SetResourceReference(Border.BackgroundProperty, "ScrollBarButtonBackground");
        border3.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        var textBlock4 = new FrameworkElementFactory(typeof(TextBlock));
        textBlock4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0000));
        textBlock4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        textBlock4.SetValue(TextBlock.FontSizeProperty, new TemplateBindingExtension(Control.FontSizeProperty));
        textBlock4.SetValue(TextBlock.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        textBlock4.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock4.SetBinding(
            TextBlock.TextProperty,
            new Binding { Path = new(ContentControl.ContentProperty), RelativeSource = RelativeSource.TemplatedParent, Mode = BindingMode.OneWay });
        border3.AppendChild(textBlock4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        var trigger5 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        Create347(trigger5);
        controlTemplate2.Triggers.Add(trigger5);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3765 of the XAML).</summary>
    /// <param name="trigger5">The object to add to.</param>
    private void Create347(Trigger trigger5)
    {
        var doubleAnimation8 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ButtonHoverAnimationDuration]! };
        doubleAnimation8.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation8.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, Brush.OpacityProperty));
        var storyboard7 = new Storyboard();
        storyboard7.Children.Add(doubleAnimation8);
        var beginStoryboard6 = new BeginStoryboard { Storyboard = storyboard7 };
        trigger5.EnterActions.Add(beginStoryboard6);
        var doubleAnimation11 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ButtonHoverAnimationDuration]! };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextBorder);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(Text01, Border.BackgroundProperty, Brush.OpacityProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger5.ExitActions.Add(beginStoryboard9);
    }

    /// <summary>Creates top level resource 160 of the dictionary (line 3812 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create350()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.MaxHeightProperty, Double14);
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid2.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.MaxHeightProperty, Double14);
        grid2.AppendChild(rowDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextPART_Border);
        border6.SetValue(Grid.RowSpanProperty, Int3);
        border6.SetValue(FrameworkElement.WidthProperty, Double12);
        border6.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        border6.SetValue(UIElement.OpacityProperty, 0.0);
        grid2.AppendChild(border6);
        var repeatButton7 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_ButtonScrollUp);
        repeatButton7.SetValue(Grid.RowProperty, 0);
        repeatButton7.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        repeatButton7.SetValue(ButtonBase.CommandProperty, ScrollBar.LineUpCommand);
        repeatButton7.SetValue(ContentControl.ContentProperty, _resources[ResourceKeys.ScrollBarCaretUpGlyph]!);
        repeatButton7.SetValue(UIElement.OpacityProperty, 0.0);
        repeatButton7.SetValue(AutomationProperties.NameProperty, "Scroll Up");
        repeatButton7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarLineButtonStyle]!);
        grid2.AppendChild(repeatButton7);
        Create351(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid2 };
        Create352(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3821 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create351(FrameworkElementFactory grid2)
    {
        var track8 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track8.SetValue(Grid.RowProperty, 1);
        track8.SetValue(FrameworkElement.WidthProperty, Double4);
        track8.SetValue(Track.IsDirectionReversedProperty, true);
        var repeatButton9 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton9.SetValue(ButtonBase.CommandProperty, ScrollBar.PageUpCommand);
        repeatButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarPageButtonStyle]!);
        var thumb10 = new FrameworkElementFactory(typeof(Thumb));
        thumb10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        thumb10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        thumb10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarThumbStyle]!);
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.PageDownCommand);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarPageButtonStyle]!);
        track8.AppendChild(repeatButton9);
        track8.AppendChild(repeatButton11);
        track8.AppendChild(thumb10);
        grid2.AppendChild(track8);
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_ButtonScrollDown);
        repeatButton12.SetValue(Grid.RowProperty, Int2);
        repeatButton12.SetValue(Control.HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        repeatButton12.SetValue(ButtonBase.CommandProperty, ScrollBar.LineDownCommand);
        repeatButton12.SetValue(ContentControl.ContentProperty, _resources[ResourceKeys.ScrollBarCaretDownGlyph]!);
        repeatButton12.SetValue(UIElement.OpacityProperty, 0.0);
        repeatButton12.SetValue(AutomationProperties.NameProperty, "Scroll Down");
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarLineButtonStyle]!);
        grid2.AppendChild(repeatButton12);
    }

    /// <summary>Adds more to an object of an earlier method (line 3838 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create352(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ScrollBarTrackFillPointerOver")));
        var doubleAnimation11 = new DoubleAnimation { From = Double4, To = Double8, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextPART_Track);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        var doubleAnimation12 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextPART_Border);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollUp);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation14 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollDown);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        storyboard10.Children.Add(doubleAnimation12);
        storyboard10.Children.Add(doubleAnimation13);
        storyboard10.Children.Add(doubleAnimation14);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger8.EnterActions.Add(beginStoryboard9);
        var doubleAnimation17 = new DoubleAnimation { From = Double8, To = Double4, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation17.SetValue(Storyboard.TargetNameProperty, TextPART_Track);
        doubleAnimation17.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.WidthProperty));
        var doubleAnimation18 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation18.SetValue(Storyboard.TargetNameProperty, TextPART_Border);
        doubleAnimation18.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation19 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation19.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollUp);
        doubleAnimation19.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation20 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation20.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollDown);
        doubleAnimation20.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard16 = new Storyboard();
        storyboard16.Children.Add(doubleAnimation17);
        storyboard16.Children.Add(doubleAnimation18);
        storyboard16.Children.Add(doubleAnimation19);
        storyboard16.Children.Add(doubleAnimation20);
        var beginStoryboard15 = new BeginStoryboard { Storyboard = storyboard16 };
        trigger8.ExitActions.Add(beginStoryboard15);
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 161 of the dictionary (line 3863 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create353()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.MaxWidthProperty, Double18);
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf("0.00001*"));
        grid2.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.MaxWidthProperty, Double18);
        grid2.AppendChild(columnDefinition5);
        var border6 = new FrameworkElementFactory(typeof(Border), TextPART_Border);
        border6.SetValue(Grid.ColumnSpanProperty, Int3);
        border6.SetValue(FrameworkElement.HeightProperty, Double12);
        border6.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border6.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border6.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border6.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text6));
        border6.SetValue(UIElement.OpacityProperty, 0.0);
        grid2.AppendChild(border6);
        var repeatButton7 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_ButtonScrollLeft);
        repeatButton7.SetValue(Grid.ColumnProperty, 0);
        repeatButton7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        repeatButton7.SetValue(ButtonBase.CommandProperty, ScrollBar.LineLeftCommand);
        repeatButton7.SetValue(ContentControl.ContentProperty, _resources[ResourceKeys.ScrollBarCaretLeftGlyph]!);
        repeatButton7.SetValue(UIElement.OpacityProperty, 0.0);
        repeatButton7.SetValue(AutomationProperties.NameProperty, "Scroll Left");
        repeatButton7.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarLineButtonStyle]!);
        grid2.AppendChild(repeatButton7);
        Create354(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(ScrollBar)) { VisualTree = grid2 };
        Create355(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 3872 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create354(FrameworkElementFactory grid2)
    {
        var track8 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track8.SetValue(Grid.ColumnProperty, 1);
        track8.SetValue(FrameworkElement.HeightProperty, Double4);
        track8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        track8.SetValue(Track.IsDirectionReversedProperty, false);
        var repeatButton9 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton9.SetValue(ButtonBase.CommandProperty, ScrollBar.PageLeftCommand);
        repeatButton9.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarPageButtonStyle]!);
        var thumb10 = new FrameworkElementFactory(typeof(Thumb));
        thumb10.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        thumb10.SetValue(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0));
        thumb10.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarThumbStyle]!);
        var repeatButton11 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton11.SetValue(ButtonBase.CommandProperty, ScrollBar.PageRightCommand);
        repeatButton11.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarPageButtonStyle]!);
        track8.AppendChild(repeatButton9);
        track8.AppendChild(repeatButton11);
        track8.AppendChild(thumb10);
        grid2.AppendChild(track8);
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton), TextPART_ButtonScrollRight);
        repeatButton12.SetValue(Grid.ColumnProperty, Int2);
        repeatButton12.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        repeatButton12.SetValue(ButtonBase.CommandProperty, ScrollBar.LineRightCommand);
        repeatButton12.SetValue(ContentControl.ContentProperty, _resources[ResourceKeys.ScrollBarCaretRightGlyph]!);
        repeatButton12.SetValue(UIElement.OpacityProperty, 0.0);
        repeatButton12.SetValue(AutomationProperties.NameProperty, "Scroll Right");
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.ScrollBarLineButtonStyle]!);
        grid2.AppendChild(repeatButton12);
    }

    /// <summary>Adds more to an object of an earlier method (line 3886 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private void Create355(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        trigger8.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ScrollBarTrackFillPointerOver")));
        var doubleAnimation11 = new DoubleAnimation { From = Double4, To = Double8, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation11.SetValue(Storyboard.TargetNameProperty, TextPART_Track);
        doubleAnimation11.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.HeightProperty));
        var doubleAnimation12 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation12.SetValue(Storyboard.TargetNameProperty, TextPART_Border);
        doubleAnimation12.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation13 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation13.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollLeft);
        doubleAnimation13.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation14 = new DoubleAnimation { From = 0.0, To = 1.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation14.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollRight);
        doubleAnimation14.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard10 = new Storyboard();
        storyboard10.Children.Add(doubleAnimation11);
        storyboard10.Children.Add(doubleAnimation12);
        storyboard10.Children.Add(doubleAnimation13);
        storyboard10.Children.Add(doubleAnimation14);
        var beginStoryboard9 = new BeginStoryboard { Storyboard = storyboard10 };
        trigger8.EnterActions.Add(beginStoryboard9);
        var doubleAnimation17 = new DoubleAnimation { From = Double8, To = Double4, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation17.SetValue(Storyboard.TargetNameProperty, TextPART_Track);
        doubleAnimation17.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(FrameworkElement.HeightProperty));
        var doubleAnimation18 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation18.SetValue(Storyboard.TargetNameProperty, TextPART_Border);
        doubleAnimation18.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation19 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation19.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollLeft);
        doubleAnimation19.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var doubleAnimation20 = new DoubleAnimation { From = 1.0, To = 0.0, Duration = (Duration)_resources[ResourceKeys.ScrollAnimationDuration]! };
        doubleAnimation20.SetValue(Storyboard.TargetNameProperty, TextPART_ButtonScrollRight);
        doubleAnimation20.SetValue(Storyboard.TargetPropertyProperty, new PropertyPath(UIElement.OpacityProperty));
        var storyboard16 = new Storyboard();
        storyboard16.Children.Add(doubleAnimation17);
        storyboard16.Children.Add(doubleAnimation18);
        storyboard16.Children.Add(doubleAnimation19);
        storyboard16.Children.Add(doubleAnimation20);
        var beginStoryboard15 = new BeginStoryboard { Storyboard = storyboard16 };
        trigger8.ExitActions.Add(beginStoryboard15);
        controlTemplate1.Triggers.Add(trigger8);
    }

    /// <summary>Creates top level resource 162 of the dictionary (line 3911 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create356()
    {
        var style1 = new Style(typeof(ScrollBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("ScrollBarTrackFill")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("ScrollBarTrackStroke")));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var trigger2 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Horizontal };
        trigger2.Setters.Add(new Setter(FrameworkElement.WidthProperty, double.NaN));
        trigger2.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double12));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.HorizontalScrollBarTemplate]!));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Vertical };
        trigger3.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double12));
        trigger3.Setters.Add(new Setter(FrameworkElement.HeightProperty, double.NaN));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.VerticalScrollBarTemplate]!));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 163 of the dictionary (line 3931 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create357()
    {
        return new(typeof(ScrollBar), (Style)_resources[ResourceKeys.DefaultScrollBarStyle]!);
    }

    /// <summary>Creates top level resource 165 of the dictionary (line 3976 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create359()
    {
        return new(typeof(Separator), (Style)_resources[ResourceKeys.DefaultSeparatorStyle]!);
    }

    /// <summary>Creates top level resource 168 of the dictionary (line 4034 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create364()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var rowDefinition3 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition3.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(rowDefinition3);
        var rowDefinition4 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition4.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(rowDefinition4);
        var rowDefinition5 = new FrameworkElementFactory(typeof(RowDefinition));
        rowDefinition5.SetValue(RowDefinition.HeightProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(rowDefinition5);
        var tickBar6 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar6.SetValue(Grid.RowProperty, 0);
        tickBar6.SetValue(FrameworkElement.HeightProperty, Double6);
        tickBar6.SetResourceReference(TickBar.FillProperty, ResourceKeys.SliderTickBarFill);
        tickBar6.SetValue(TickBar.PlacementProperty, TickBarPlacement.Top);
        tickBar6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        tickBar6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid2.AppendChild(tickBar6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border7.SetValue(Grid.RowProperty, 1);
        border7.SetValue(FrameworkElement.HeightProperty, Double4);
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border7.SetResourceReference(Border.BackgroundProperty, "SliderTrackFill");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border7.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var canvas8 = new FrameworkElementFactory(typeof(Canvas));
        canvas8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("-10,0"));
        var border9 = new FrameworkElementFactory(typeof(Border), TextPART_SelectionRange);
        Create365(border9);
        canvas8.AppendChild(border9);
        Create366(canvas8);
        border7.AppendChild(canvas8);
        grid2.AppendChild(border7);
        Create367(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = grid2 };
        Create368(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4048 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create367(FrameworkElementFactory grid2)
    {
        var tickBar10 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar10.SetValue(Grid.RowProperty, Int2);
        tickBar10.SetValue(FrameworkElement.HeightProperty, Double6);
        tickBar10.SetResourceReference(TickBar.FillProperty, ResourceKeys.SliderTickBarFill);
        tickBar10.SetValue(TickBar.PlacementProperty, TickBarPlacement.Bottom);
        tickBar10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        tickBar10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid2.AppendChild(tickBar10);
        var track11 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track11.SetValue(Grid.RowProperty, 0);
        track11.SetValue(Grid.RowSpanProperty, Int3);
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton12.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderButtonStyle]!);
        var thumb13 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderThumbStyle]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderButtonStyle]!);
        track11.AppendChild(repeatButton12);
        track11.AppendChild(repeatButton14);
        track11.AppendChild(thumb13);
        grid2.AppendChild(track11);
    }

    /// <summary>Creates top level resource 169 of the dictionary (line 4085 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create369()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var columnDefinition5 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition5.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text14));
        grid2.AppendChild(columnDefinition5);
        var tickBar6 = new FrameworkElementFactory(typeof(TickBar), TextTopTick);
        tickBar6.SetValue(FrameworkElement.WidthProperty, Double6);
        tickBar6.SetResourceReference(TickBar.FillProperty, ResourceKeys.SliderTickBarFill);
        tickBar6.SetValue(TickBar.PlacementProperty, TickBarPlacement.Left);
        tickBar6.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        tickBar6.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid2.AppendChild(tickBar6);
        var border7 = new FrameworkElementFactory(typeof(Border), TextTrackBackground);
        border7.SetValue(Grid.ColumnProperty, 1);
        border7.SetValue(FrameworkElement.WidthProperty, Double4);
        border7.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border7.SetResourceReference(Border.BackgroundProperty, "SliderTrackFill");
        border7.SetValue(Border.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text0));
        border7.SetValue(Border.CornerRadiusProperty, ThemeBuildSupport.CornerRadiusOf(Text2));
        var canvas8 = new FrameworkElementFactory(typeof(Canvas));
        canvas8.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,-10"));
        var border9 = new FrameworkElementFactory(typeof(Border), TextPART_SelectionRange);
        border9.SetValue(FrameworkElement.WidthProperty, Double4);
        Create370(border9);
        canvas8.AppendChild(border9);
        Create371(canvas8);
        border7.AppendChild(canvas8);
        grid2.AppendChild(border7);
        Create372(grid2);
        var controlTemplate1 = new ControlTemplate(typeof(Slider)) { VisualTree = grid2 };
        Create368(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4099 of the XAML).</summary>
    /// <param name="grid2">The object to add to.</param>
    private void Create372(FrameworkElementFactory grid2)
    {
        var tickBar10 = new FrameworkElementFactory(typeof(TickBar), TextBottomTick);
        tickBar10.SetValue(Grid.ColumnProperty, Int2);
        tickBar10.SetValue(FrameworkElement.WidthProperty, Double6);
        tickBar10.SetResourceReference(TickBar.FillProperty, ResourceKeys.SliderTickBarFill);
        tickBar10.SetValue(TickBar.PlacementProperty, TickBarPlacement.Right);
        tickBar10.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        tickBar10.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        grid2.AppendChild(tickBar10);
        var track11 = new FrameworkElementFactory(typeof(Track), TextPART_Track);
        track11.SetValue(Grid.ColumnProperty, 0);
        track11.SetValue(Grid.ColumnSpanProperty, Int3);
        var repeatButton12 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton12.SetValue(ButtonBase.CommandProperty, Slider.DecreaseLarge);
        repeatButton12.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderButtonStyle]!);
        var thumb13 = new FrameworkElementFactory(typeof(Thumb), TextThumb);
        thumb13.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderThumbStyle]!);
        var repeatButton14 = new FrameworkElementFactory(typeof(RepeatButton));
        repeatButton14.SetValue(ButtonBase.CommandProperty, Slider.IncreaseLarge);
        repeatButton14.SetValue(FrameworkElement.StyleProperty, (Style)_resources[ResourceKeys.SliderButtonStyle]!);
        track11.AppendChild(repeatButton12);
        track11.AppendChild(repeatButton14);
        track11.AppendChild(thumb13);
        grid2.AppendChild(track11);
    }

    /// <summary>Creates top level resource 170 of the dictionary (line 4135 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create374()
    {
        var style1 = new Style(typeof(Slider));
        style1.Setters.Add(new Setter(FrameworkElement.FocusVisualStyleProperty, new DynamicResourceExtension(ResourceKeys.DefaultControlFocusVisualStyle)));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        var trigger2 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Horizontal };
        trigger2.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double104));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.HorizontalSliderTemplate]!));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = Slider.OrientationProperty, Value = Orientation.Vertical };
        trigger3.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double104));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.VerticalSliderTemplate]!));
        style1.Triggers.Add(trigger3);
        return style1;
    }

    /// <summary>Creates top level resource 174 of the dictionary (line 4203 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create378()
    {
        return new(typeof(StatusBarItem), (Style)_resources[ResourceKeys.DefaultStatusBarItemStyle]!);
    }

    /// <summary>Creates top level resource 179 of the dictionary (line 4276 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create395()
    {
        var style1 = new Style(typeof(TabControl));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension("TabViewForeground")));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension("TabViewBackground")));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, new DynamicResourceExtension("TabViewBorderBrush")));
        style1.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,1,0,0")));
        style1.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0)));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true));
        style1.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultTopTabControlStyle]!));
        var trigger2 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Bottom };
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultBottomTabControlStyle]!));
        trigger2.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text00012)));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Left };
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultLeftTabControlStyle]!));
        trigger3.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("1,0,0,0")));
        style1.Triggers.Add(trigger3);
        var trigger4 = new Trigger { Property = TabControl.TabStripPlacementProperty, Value = Dock.Right };
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, (ControlTemplate)_resources[ResourceKeys.DefaultRightTabControlStyle]!));
        trigger4.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf("0,0,1,0")));
        style1.Triggers.Add(trigger4);
        return style1;
    }

    /// <summary>Creates top level resource 181 of the dictionary (line 4369 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create402()
    {
        return new(typeof(TabControl), (Style)_resources[ResourceKeys.DefaultTabControlStyle]!);
    }

    /// <summary>Creates top level resource 182 of the dictionary (line 4370 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create403()
    {
        return new(typeof(TabItem), (Style)_resources[ResourceKeys.DefaultTabItemStyle]!);
    }

    /// <summary>Creates top level resource 183 of the dictionary (line 4377 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create404()
    {
        var style1 = new Style(typeof(TextBlock));
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.BodyTextBlockFontSize]!));
        style1.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.SemiBold));
        style1.Setters.Add(new Setter(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis));
        style1.Setters.Add(new Setter(TextBlock.TextWrappingProperty, TextWrapping.Wrap));
        style1.Setters.Add(new Setter(TextBlock.LineStackingStrategyProperty, LineStackingStrategy.MaxHeight));
        return style1;
    }

    /// <summary>Creates top level resource 184 of the dictionary (line 4384 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create405()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.CaptionTextBlockFontSize]!));
        style1.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Normal));
        return style1;
    }

    /// <summary>Creates top level resource 185 of the dictionary (line 4388 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create406()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontWeightProperty, FontWeights.Normal));
        return style1;
    }

    /// <summary>Creates top level resource 186 of the dictionary (line 4391 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create407()
    {
        return new(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
    }

    /// <summary>Creates top level resource 187 of the dictionary (line 4392 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create408()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.SubtitleTextBlockFontSize]!));
        return style1;
    }

    /// <summary>Creates top level resource 188 of the dictionary (line 4395 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create409()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.TitleTextBlockFontSize]!));
        return style1;
    }

    /// <summary>Creates top level resource 189 of the dictionary (line 4398 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create410()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.TitleLargeTextBlockFontSize]!));
        return style1;
    }

    /// <summary>Creates top level resource 190 of the dictionary (line 4401 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private Style Create411()
    {
        var style1 = new Style(typeof(TextBlock), (Style)_resources[ResourceKeys.BaseTextBlockStyle]!);
        style1.Setters.Add(new Setter(TextBlock.FontSizeProperty, (double)_resources[ResourceKeys.DisplayTextBlockFontSize]!));
        return style1;
    }

    /// <summary>Creates top level resource 192 of the dictionary (line 4468 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private ControlTemplate Create416()
    {
        var grid2 = new FrameworkElementFactory(typeof(Grid));
        var columnDefinition3 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition3.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(Text147));
        grid2.AppendChild(columnDefinition3);
        var columnDefinition4 = new FrameworkElementFactory(typeof(ColumnDefinition));
        columnDefinition4.SetValue(ColumnDefinition.WidthProperty, ThemeBuildSupport.GridLengthOf(TextAuto));
        grid2.AppendChild(columnDefinition4);
        var border5 = new FrameworkElementFactory(typeof(Border), TextContentBorder);
        border5.SetValue(Grid.ColumnSpanProperty, Int2);
        border5.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border5.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border5.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        border5.SetValue(FrameworkElement.MinHeightProperty, new TemplateBindingExtension(FrameworkElement.MinHeightProperty));
        border5.SetValue(Border.CornerRadiusProperty, new TemplateBindingExtension(Border.CornerRadiusProperty));
        grid2.AppendChild(border5);
        var scrollViewer6 = new FrameworkElementFactory(typeof(ScrollViewer), TextPART_ContentHost);
        scrollViewer6.SetValue(ScrollViewer.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        scrollViewer6.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        scrollViewer6.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        scrollViewer6.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        scrollViewer6.SetValue(ScrollViewer.IsDeferredScrollingEnabledProperty, new TemplateBindingExtension(ScrollViewer.IsDeferredScrollingEnabledProperty));
        scrollViewer6.SetValue(Control.IsTabStopProperty, new TemplateBindingExtension(Control.IsTabStopProperty));
        scrollViewer6.SetValue(Control.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
        scrollViewer6.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        grid2.AppendChild(scrollViewer6);
        var button7 = new FrameworkElementFactory(typeof(Button), TextDeleteButton);
        button7.SetValue(Grid.ColumnProperty, 1);
        button7.SetValue(FrameworkElement.StyleProperty, Create417());
        Create419(button7);
        grid2.AppendChild(button7);
        var controlTemplate1 = new ControlTemplate(typeof(TextBox)) { VisualTree = grid2 };
        Create420(controlTemplate1);
        return controlTemplate1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4510 of the XAML).</summary>
    /// <param name="button7">The object to add to.</param>
    private void Create419(FrameworkElementFactory button7)
    {
        button7.SetValue(FrameworkElement.CursorProperty, Cursors.Arrow);
        button7.SetValue(Control.IsTabStopProperty, false);
        button7.SetValue(FrameworkElement.MinWidthProperty, Double30);
        button7.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        button7.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        button7.SetValue(Control.PaddingProperty, (Thickness)_resources[ResourceKeys.TextBoxClearButtonPadding]!);
        button7.SetBinding(ButtonBase.CommandProperty, new Binding { Path = new("TemplateButtonCommand"), RelativeSource = RelativeSource.TemplatedParent });
        var textBlock8 = new FrameworkElementFactory(typeof(TextBlock), TextGlyphElement);
        textBlock8.SetResourceReference(TextBlock.FontFamilyProperty, ResourceKeys.SymbolThemeFontFamily);
        textBlock8.SetResourceReference(TextBlock.FontSizeProperty, ResourceKeys.TextBoxIconFontSize);
        textBlock8.SetValue(TextBlock.TextProperty, Text926);
        textBlock8.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        textBlock8.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        button7.AppendChild(textBlock8);
    }
}
