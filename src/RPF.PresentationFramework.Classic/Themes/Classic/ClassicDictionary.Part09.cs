// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Themes/Classic.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Navigation;
using System.Windows.Shapes;
using ShapePath = System.Windows.Shapes.Path;

namespace Microsoft.Windows.Themes;

/// <summary>Part 9 of the theme dictionary themes/classic: static methods that create its resources.</summary>
internal sealed partial class ClassicDictionary
{
    /// <summary>Adds more to an object of an earlier method (line 4334 of the XAML).</summary>
    /// <param name="itemsPresenter14">The object to add to.</param>
    private static void Create245(FrameworkElementFactory itemsPresenter14)
    {
        itemsPresenter14.SetValue(Grid.IsSharedSizeScopeProperty, true);
    }

    /// <summary>Adds more to an object of an earlier method (line 4345 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create246(ControlTemplate controlTemplate1)
    {
        var trigger8 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger8.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger8);
        var trigger9 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger9.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinRaised, TextClassicBorder));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsKeyboardFocusedProperty, Value = true };
        trigger12.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextClassicBorder));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsSubmenuOpenProperty, Value = true };
        trigger13.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed, TextClassicBorder));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger14.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger15);
        var trigger16 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger16.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        Create247(trigger16);
        controlTemplate1.Triggers.Add(trigger16);
    }

    /// <summary>Adds more to an object of an earlier method (line 4405 of the XAML).</summary>
    /// <param name="trigger16">The object to add to.</param>
    private static void Create247(Trigger trigger16)
    {
        trigger16.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
    }

    /// <summary>Adds more to an object of an earlier method (line 4439 of the XAML).</summary>
    /// <param name="grid3">The object to add to.</param>
    private static void Create250(FrameworkElementFactory grid3)
    {
        var contentPresenter10 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter10.SetValue(Grid.ColumnProperty, 1);
        contentPresenter10.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter10.SetValue(FrameworkElement.MarginProperty, new TemplateBindingExtension(Control.PaddingProperty));
        contentPresenter10.SetValue(ContentPresenter.RecognizesAccessKeyProperty, true);
        grid3.AppendChild(contentPresenter10);
        var textBlock11 = new FrameworkElementFactory(typeof(TextBlock), "InputGestureText");
        textBlock11.SetValue(Grid.ColumnProperty, Int2);
        textBlock11.SetValue(TextBlock.TextProperty, new TemplateBindingExtension(MenuItem.InputGestureTextProperty));
        textBlock11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("5,2,0,2"));
        textBlock11.SetValue(DockPanel.DockProperty, Dock.Right);
        grid3.AppendChild(textBlock11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4452 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create251(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger10.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger12.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger12.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger13);
    }

    /// <summary>Adds more to an object of an earlier method (line 4536 of the XAML).</summary>
    /// <param name="classicBorderDecorator14">The object to add to.</param>
    private static void Create255(FrameworkElementFactory classicBorderDecorator14)
    {
        var scrollViewer15 = new FrameworkElementFactory(typeof(ScrollViewer), TextSubMenuScrollViewer);
        scrollViewer15.SetResourceReference(FrameworkElement.StyleProperty, new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer));
        var grid16 = new FrameworkElementFactory(typeof(Grid));
        grid16.SetValue(RenderOptions.ClearTypeHintProperty, ClearTypeHint.Enabled);
        var canvas17 = new FrameworkElementFactory(typeof(Canvas));
        canvas17.SetValue(FrameworkElement.HeightProperty, 0.0);
        canvas17.SetValue(FrameworkElement.WidthProperty, 0.0);
        canvas17.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        canvas17.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Top);
        var rectangle18 = new FrameworkElementFactory(typeof(Rectangle), TextOpaqueRect);
        rectangle18.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle18.SetBinding(Shape.FillProperty, new Binding { Path = new(ClassicBorderDecorator.BackgroundProperty), ElementName = TextSubMenuBorder });
        canvas17.AppendChild(rectangle18);
        grid16.AppendChild(canvas17);
        var itemsPresenter19 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter19.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter19.SetValue(Grid.IsSharedSizeScopeProperty, true);
        grid16.AppendChild(itemsPresenter19);
        scrollViewer15.AppendChild(grid16);
        classicBorderDecorator14.AppendChild(scrollViewer15);
    }

    /// <summary>Adds more to an object of an earlier method (line 4557 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create256(ControlTemplate controlTemplate1)
    {
        var trigger10 = new Trigger { Property = MenuItem.IsSuspendingPopupAnimationProperty, Value = true };
        trigger10.Setters.Add(new Setter(Popup.PopupAnimationProperty, PopupAnimation.None, TextPART_Popup));
        controlTemplate1.Triggers.Add(trigger10);
        var trigger11 = new Trigger { Property = MenuItem.IconProperty, Value = null };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = MenuItem.IsCheckedProperty, Value = true };
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextGlyphPanel));
        trigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, TextIcon));
        controlTemplate1.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger13.Setters.Add(new Setter(Border.BackgroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey), TextBd));
        trigger13.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger14.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger14.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate1.Triggers.Add(trigger14);
        var trigger15 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger15.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        controlTemplate1.Triggers.Add(trigger15);
        var trigger16 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger16.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger16.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate1.Triggers.Add(trigger16);
    }

    /// <summary>Creates top level resource 104 of the dictionary (line 4613 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create257()
    {
        var style1 = new Style(typeof(MenuItem));
        style1.Setters.Add(
            new Setter(
                Control.HorizontalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.HorizontalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(
            new Setter(
                Control.VerticalContentAlignmentProperty,
                new Binding
                {
                    Path = new(Control.VerticalContentAlignmentProperty),
                    RelativeSource = new(RelativeSourceMode.FindAncestor) { AncestorType = typeof(ItemsControl) }
                }));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.MenuTextBrushKey)));
        style1.Setters.Add(new Setter(ScrollViewer.PanningModeProperty, PanningMode.Both));
        style1.Setters.Add(new Setter(Stylus.IsFlicksEnabledProperty, false));
        style1.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey))));
        var trigger2 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelHeader };
        trigger2.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger2.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,1,5,2")));
        trigger2.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey))));
        style1.Triggers.Add(trigger2);
        var trigger3 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.TopLevelItem };
        Create258(trigger3);
        style1.Triggers.Add(trigger3);
        Create259(style1);
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4641 of the XAML).</summary>
    /// <param name="trigger3">The object to add to.</param>
    private static void Create258(Trigger trigger3)
    {
        trigger3.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0101)));
        trigger3.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf("4,1,5,2")));
        trigger3.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey))));
    }

    /// <summary>Adds more to an object of an earlier method (line 4648 of the XAML).</summary>
    /// <param name="style1">The object to add to.</param>
    private static void Create259(Style style1)
    {
        var trigger4 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuHeader };
        trigger4.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger4.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        trigger4.Setters.Add(new Setter(Control.TemplateProperty, new DynamicResourceExtension(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey))));
        style1.Triggers.Add(trigger4);
        var trigger5 = new Trigger { Property = MenuItem.RoleProperty, Value = MenuItemRole.SubmenuItem };
        trigger5.Setters.Add(new Setter(DockPanel.DockProperty, Dock.Top));
        trigger5.Setters.Add(new Setter(Control.PaddingProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        style1.Triggers.Add(trigger5);
    }

    /// <summary>Creates top level resource 105 of the dictionary (line 4673 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static JournalEntryUnifiedViewConverter Create260()
    {
        return new();
    }

    /// <summary>Creates top level resource 106 of the dictionary (line 4675 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create261()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CCD4E9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#4881D2"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#001A5A"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#007BD6"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#54DAFF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#86FFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 107 of the dictionary (line 4692 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create262()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFEDF9"), Offset = Double0_1 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#3086E1"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#003B91"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1793EF"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5AD4FF"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#BDFFFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var gradientStop9 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop9);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        linearGradientBrush1.GradientStops.Add(gradientStop9);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 108 of the dictionary (line 4709 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create263()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#C0D2F5"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#5E7A9C"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#00062D"), Offset = Double0_47 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#005F9F"), Offset = Double0_7 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var gradientStop6 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#1FA4E2"), Offset = Double0_85 };
        ThemeBuildSupport.Freeze(gradientStop6);
        var gradientStop7 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#61DAFF"), Offset = Double0_95 };
        ThemeBuildSupport.Freeze(gradientStop7);
        var gradientStop8 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#48CFFF"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop8);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        linearGradientBrush1.GradientStops.Add(gradientStop6);
        linearGradientBrush1.GradientStops.Add(gradientStop7);
        linearGradientBrush1.GradientStops.Add(gradientStop8);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 109 of the dictionary (line 4725 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create264()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EBEEF5"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#D8DDEB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#DFE2F0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text0500), EndPoint = ThemeBuildSupport.PointOf(Text0510) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 110 of the dictionary (line 4738 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create265()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#6C90C4"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#315BB4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002091"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#08377C"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 111 of the dictionary (line 4751 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create266()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#8AB1FB"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#002874"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 112 of the dictionary (line 4760 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create267()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#EEEEEE"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#B0B0B0"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 113 of the dictionary (line 4772 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create268()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#33B5DA"), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#335799"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 114 of the dictionary (line 4783 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static LinearGradientBrush Create269()
    {
        var gradientStop2 = new GradientStop { Color = ThemeBuildSupport.ColorOf(TextFFFFFF), Offset = 0.0 };
        ThemeBuildSupport.Freeze(gradientStop2);
        var gradientStop3 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E3E8F4"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop3);
        var gradientStop4 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#CFD7EB"), Offset = Double0_5 };
        ThemeBuildSupport.Freeze(gradientStop4);
        var gradientStop5 = new GradientStop { Color = ThemeBuildSupport.ColorOf("#E9ECFA"), Offset = 1.0 };
        ThemeBuildSupport.Freeze(gradientStop5);
        var linearGradientBrush1 = new LinearGradientBrush { StartPoint = ThemeBuildSupport.PointOf(Text00), EndPoint = ThemeBuildSupport.PointOf(Text01) };
        linearGradientBrush1.GradientStops.Add(gradientStop2);
        linearGradientBrush1.GradientStops.Add(gradientStop3);
        linearGradientBrush1.GradientStops.Add(gradientStop4);
        linearGradientBrush1.GradientStops.Add(gradientStop5);
        ThemeBuildSupport.Freeze(linearGradientBrush1);
        return linearGradientBrush1;
    }

    /// <summary>Creates top level resource 115 of the dictionary (line 4794 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create270()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = SystemColors.HighlightColor, Opacity = Double0_25 };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Adds more to an object of an earlier method (line 4831 of the XAML).</summary>
    /// <param name="contentPresenter5">The object to add to.</param>
    private static void Create272(FrameworkElementFactory contentPresenter5)
    {
        contentPresenter5.SetValue(ContentPresenter.ContentSourceProperty, TextHeader);
        contentPresenter5.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("24,5,21,5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 4923 of the XAML).</summary>
    /// <param name="rectangle10">The object to add to.</param>
    private static void Create275(FrameworkElementFactory rectangle10)
    {
        rectangle10.SetBinding(FrameworkElement.HeightProperty, new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(FrameworkElement.WidthProperty, new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextSubMenuBorder });
        rectangle10.SetBinding(Shape.FillProperty, new Binding { Path = new(Border.BackgroundProperty), ElementName = TextSubMenuBorder });
    }

    /// <summary>Adds more to an object of an earlier method (line 4929 of the XAML).</summary>
    /// <param name="grid8">The object to add to.</param>
    private static void Create276(FrameworkElementFactory grid8)
    {
        var itemsPresenter11 = new FrameworkElementFactory(typeof(ItemsPresenter), TextItemsPresenter);
        itemsPresenter11.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text2));
        itemsPresenter11.SetValue(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.Cycle);
        itemsPresenter11.SetValue(KeyboardNavigation.DirectionalNavigationProperty, KeyboardNavigationMode.Cycle);
        grid8.AppendChild(itemsPresenter11);
    }

    /// <summary>Adds more to an object of an earlier method (line 4974 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create279(ControlTemplate controlTemplate2)
    {
        var trigger11 = new Trigger { Property = MenuItem.IsHighlightedProperty, Value = true };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, "HighlightBorder"));
        controlTemplate2.Triggers.Add(trigger11);
        var trigger12 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger12.Setters.Add(new Setter(Shape.FillProperty, ThemeBuildSupport.BrushOf("#A5AABE"), TextArrow));
        controlTemplate2.Triggers.Add(trigger12);
        var trigger13 = new Trigger { Property = Popup.HasDropShadowProperty, Value = true, SourceName = TextPART_Popup };
        trigger13.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0055), TextShdw));
        trigger13.Setters.Add(new Setter(UIElement.SnapsToDevicePixelsProperty, true, TextShdw));
        trigger13.Setters.Add(new Setter(SystemDropShadowChrome.ColorProperty, ThemeBuildSupport.ColorOf(Text71000000), TextShdw));
        controlTemplate2.Triggers.Add(trigger13);
        var trigger14 = new Trigger { Property = ScrollViewer.CanContentScrollProperty, Value = false, SourceName = TextSubMenuScrollViewer };
        trigger14.Setters.Add(
            new Setter(Canvas.TopProperty, new Binding { Path = new(ScrollViewer.VerticalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        trigger14.Setters.Add(
            new Setter(Canvas.LeftProperty, new Binding { Path = new(ScrollViewer.HorizontalOffsetProperty), ElementName = TextSubMenuScrollViewer }, TextOpaqueRect));
        controlTemplate2.Triggers.Add(trigger14);
    }

    /// <summary>Creates top level resource 118 of the dictionary (line 5013 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create280()
    {
        var style1 = new Style(typeof(Menu));
        var dockPanel3 = new FrameworkElementFactory(typeof(DockPanel));
        var itemsPanelTemplate2 = new ItemsPanelTemplate { VisualTree = dockPanel3 };
        style1.Setters.Add(new Setter(ItemsControl.ItemsPanelProperty, itemsPanelTemplate2));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(KeyboardNavigation.TabNavigationProperty, KeyboardNavigationMode.None));
        style1.Setters.Add(new Setter(Menu.IsMainMenuProperty, false));
        var itemsPresenter5 = new FrameworkElementFactory(typeof(ItemsPresenter));
        var controlTemplate4 = new ControlTemplate(typeof(Menu)) { VisualTree = itemsPresenter5 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate4));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5266 of the XAML).</summary>
    /// <param name="dockPanel3">The object to add to.</param>
    private static void Create289(FrameworkElementFactory dockPanel3)
    {
        var grid11 = new FrameworkElementFactory(typeof(Grid));
        var adornerDecorator12 = new FrameworkElementFactory(typeof(AdornerDecorator));
        var contentPresenter13 = new FrameworkElementFactory(typeof(ContentPresenter), TextPART_NavWinCP);
        contentPresenter13.SetValue(UIElement.ClipToBoundsProperty, true);
        adornerDecorator12.AppendChild(contentPresenter13);
        grid11.AppendChild(adornerDecorator12);
        var resizeGrip14 = new FrameworkElementFactory(typeof(ResizeGrip), TextWindowResizeGrip);
        resizeGrip14.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        resizeGrip14.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        resizeGrip14.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        resizeGrip14.SetValue(Control.IsTabStopProperty, false);
        grid11.AppendChild(resizeGrip14);
        dockPanel3.AppendChild(grid11);
    }

    /// <summary>Adds more to an object of an earlier method (line 5283 of the XAML).</summary>
    /// <param name="controlTemplate1">The object to add to.</param>
    private static void Create290(ControlTemplate controlTemplate1)
    {
        var trigger11 = new Trigger { Property = NavigationWindow.ShowsNavigationUIProperty, Value = false };
        trigger11.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Collapsed, "NavChrome"));
        controlTemplate1.Triggers.Add(trigger11);
        var multiTrigger12 = new MultiTrigger();
        multiTrigger12.Conditions.Add(new Condition { Property = Window.ResizeModeProperty, Value = ResizeMode.CanResizeWithGrip });
        multiTrigger12.Conditions.Add(new Condition { Property = Window.WindowStateProperty, Value = WindowState.Normal });
        multiTrigger12.Setters.Add(new Setter(UIElement.VisibilityProperty, Visibility.Visible, TextWindowResizeGrip));
        controlTemplate1.Triggers.Add(multiTrigger12);
        var multiTrigger13 = new MultiTrigger();
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoForwardProperty, Value = false });
        multiTrigger13.Conditions.Add(new Condition { Property = NavigationWindow.CanGoBackProperty, Value = false });
        multiTrigger13.Setters.Add(new Setter(UIElement.IsEnabledProperty, false, TextNavMenu));
        controlTemplate1.Triggers.Add(multiTrigger13);
    }

    /// <summary>Creates top level resource 123 of the dictionary (line 5332 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create292()
    {
        var style1 = new Style(typeof(Page));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Page.BackgroundProperty));
        var contentPresenter4 = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter4.SetValue(UIElement.ClipToBoundsProperty, true);
        contentPresenter4.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(Page.ContentProperty));
        border3.AppendChild(contentPresenter4);
        var controlTemplate2 = new ControlTemplate { VisualTree = border3 };
        style1.Setters.Add(new Setter(Page.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 124 of the dictionary (line 5353 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create293()
    {
        var style1 = new Style(typeof(ProgressBar));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.HighlightBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13)));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), "TemplateRoot");
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.ThinPressed);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var dockPanel4 = new FrameworkElementFactory(typeof(DockPanel), TextPART_Track);
        dockPanel4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,2"));
        dockPanel4.SetValue(DockPanel.LastChildFillProperty, false);
        var rectangle5 = new FrameworkElementFactory(typeof(Rectangle), TextPART_Indicator);
        var progressBarBrushConverter7 = new ProgressBarBrushConverter();
        var binding8 = new Binding { Path = new(Control.ForegroundProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding9 = new Binding { Path = new(ProgressBar.IsIndeterminateProperty), RelativeSource = RelativeSource.TemplatedParent };
        var binding10 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextPART_Indicator };
        var binding11 = new Binding { Path = new(FrameworkElement.ActualHeightProperty), ElementName = TextPART_Indicator };
        var binding12 = new Binding { Path = new(FrameworkElement.ActualWidthProperty), ElementName = TextPART_Track };
        var multiBinding6 = new MultiBinding { Converter = progressBarBrushConverter7 };
        multiBinding6.Bindings.Add(binding8);
        multiBinding6.Bindings.Add(binding9);
        multiBinding6.Bindings.Add(binding10);
        multiBinding6.Bindings.Add(binding11);
        multiBinding6.Bindings.Add(binding12);
        rectangle5.SetBinding(Shape.FillProperty, multiBinding6);
        dockPanel4.AppendChild(rectangle5);
        classicBorderDecorator3.AppendChild(dockPanel4);
        var controlTemplate2 = new ControlTemplate(typeof(ProgressBar)) { VisualTree = classicBorderDecorator3 };
        Create294(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5396 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create294(ControlTemplate controlTemplate2)
    {
        var trigger13 = new Trigger { Property = ProgressBar.OrientationProperty, Value = Orientation.Vertical };
        var rotateTransform14 = new RotateTransform { Angle = DoubleMinus90 };
        ThemeBuildSupport.Freeze(rotateTransform14);
        trigger13.Setters.Add(new Setter(FrameworkElement.LayoutTransformProperty, rotateTransform14, "TemplateRoot"));
        controlTemplate2.Triggers.Add(trigger13);
    }

    /// <summary>Creates top level resource 125 of the dictionary (line 5418 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create295()
    {
        var style1 = new Style(typeof(ResizeGrip));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        var grid3 = new FrameworkElementFactory(typeof(Grid));
        grid3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        grid3.SetValue(Panel.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 11,0 L 12,0 L 12,12 L 0,12 L 0,11 z"));
        path4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf("0,0,2,2"));
        var geometryDrawing7 = new GeometryDrawing
        {
            Brush = SystemColors.ControlDarkBrush,
            Geometry = ThemeBuildSupport.GeometryOf("M 0,0 L 2,0 L 2,1 L 1,1 L 1,2 L 0,2 z M 2,2 L 3,2 L 3,1 L 4,1 4,3 L 3,3 L 3,4 L 1,4 L 1,3 L 2,3 z")
        };
        ThemeBuildSupport.Freeze(geometryDrawing7);
        var geometryDrawing8 = new GeometryDrawing { Brush = SystemColors.ControlLightLightBrush, Geometry = ThemeBuildSupport.GeometryOf(TextM03L13L14L04ZM12L22L23L13ZM2) };
        ThemeBuildSupport.Freeze(geometryDrawing8);
        var drawingGroup6 = new DrawingGroup();
        drawingGroup6.Children.Add(geometryDrawing7);
        drawingGroup6.Children.Add(geometryDrawing8);
        ThemeBuildSupport.Freeze(drawingGroup6);
        var drawingBrush5 = new DrawingBrush
        {
            Viewbox = ThemeBuildSupport.RectOf(Text0044),
            Viewport = ThemeBuildSupport.RectOf(Text0044),
            TileMode = TileMode.Tile,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            Drawing = drawingGroup6
        };
        ThemeBuildSupport.Freeze(drawingBrush5);
        path4.SetValue(Shape.FillProperty, drawingBrush5);
        grid3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(ResizeGrip)) { VisualTree = grid3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 126 of the dictionary (line 5466 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static SolidColorBrush Create296()
    {
        var solidColorBrush1 = new SolidColorBrush { Color = SystemColors.ControlLightLightColor, Opacity = Double0_5 };
        ThemeBuildSupport.Freeze(solidColorBrush1);
        return solidColorBrush1;
    }

    /// <summary>Creates top level resource 127 of the dictionary (line 5469 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create297()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlTextBrushKey)));
        style1.Setters.Add(new Setter(Control.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush));
        style1.Setters.Add(new Setter(Control.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text2)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, 0.0));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, 0.0));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator), TextClassicBorder);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltRaised);
        classicBorderDecorator3.SetValue(FrameworkElement.WidthProperty, new TemplateBindingExtension(FrameworkElement.WidthProperty));
        classicBorderDecorator3.SetValue(FrameworkElement.HeightProperty, new TemplateBindingExtension(FrameworkElement.HeightProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        path4.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        path4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path4.SetBinding(ShapePath.DataProperty, new Binding { Path = new(ContentControl.ContentProperty), RelativeSource = RelativeSource.TemplatedParent });
        classicBorderDecorator3.AppendChild(path4);
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger5.Setters.Add(new Setter(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.AltPressed, TextClassicBorder));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        Create298(trigger6);
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5513 of the XAML).</summary>
    /// <param name="trigger6">The object to add to.</param>
    private static void Create298(Trigger trigger6)
    {
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlDarkBrushKey)));
    }

    /// <summary>Creates top level resource 128 of the dictionary (line 5526 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create299()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarHeightKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.HorizontalScrollBarButtonWidthKey)));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextPageButtonBackground);
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        var trigger4 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextPageButtonBackground));
        controlTemplate2.Triggers.Add(trigger4);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 129 of the dictionary (line 5560 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create300()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarWidthKey)));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, new DynamicResourceExtension(SystemParameters.VerticalScrollBarButtonHeightKey)));
        var rectangle3 = new FrameworkElementFactory(typeof(Rectangle), TextPageButtonBackground);
        rectangle3.SetValue(Shape.FillProperty, ThemeBuildSupport.BrushOf(TextTransparent2));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = rectangle3 };
        var trigger4 = new Trigger { Property = ButtonBase.IsPressedProperty, Value = true };
        trigger4.Setters.Add(new Setter(Shape.FillProperty, new DynamicResourceExtension(SystemColors.ControlDarkDarkBrushKey), TextPageButtonBackground));
        controlTemplate2.Triggers.Add(trigger4);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 130 of the dictionary (line 5589 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create301()
    {
        var style1 = new Style(typeof(Thumb));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator3.SetResourceReference(ClassicBorderDecorator.BackgroundProperty, SystemColors.ControlBrushKey);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = classicBorderDecorator3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 132 of the dictionary (line 5736 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create307()
    {
        var style1 = new Style(typeof(ScrollViewer));
        var trigger2 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger2.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.GrayTextBrushKey)));
        style1.Triggers.Add(trigger2);
        return style1;
    }

    /// <summary>Creates top level resource 133 of the dictionary (line 5749 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create308()
    {
        var style1 = new Style(typeof(Separator));
        style1.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, Double2));
        style1.Setters.Add(new Setter(FrameworkElement.MinWidthProperty, Double2));
        style1.Setters.Add(new Setter(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text0202)));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.HorizontalLine);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text13));
        classicBorderDecorator3.SetValue(FrameworkElement.HeightProperty, Double2);
        var controlTemplate2 = new ControlTemplate(typeof(Separator)) { VisualTree = classicBorderDecorator3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 134 of the dictionary (line 5773 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create309()
    {
        var style1 = new Style(typeof(RepeatButton));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.IsTabStopProperty, false));
        style1.Setters.Add(new Setter(UIElement.FocusableProperty, false));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, ThemeBuildSupport.BrushOf(TextTransparent2)));
        var border3 = new FrameworkElementFactory(typeof(Border));
        border3.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        var controlTemplate2 = new ControlTemplate(typeof(RepeatButton)) { VisualTree = border3 };
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 135 of the dictionary (line 5791 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create310()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        var classicBorderDecorator3 = new FrameworkElementFactory(typeof(ClassicBorderDecorator));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderStyleProperty, ClassicBorderStyle.Raised);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderBrushProperty, ClassicBorderDecorator.ClassicBorderBrush);
        classicBorderDecorator3.SetValue(ClassicBorderDecorator.BorderThicknessProperty, ThemeBuildSupport.ThicknessOf(Text32));
        var rectangle4 = new FrameworkElementFactory(typeof(Rectangle), "ForegroundRect");
        rectangle4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        rectangle4.SetValue(UIElement.OpacityProperty, Double0_5);
        rectangle4.SetValue(FrameworkElement.MarginProperty, ThemeBuildSupport.ThicknessOf(Text14));
        classicBorderDecorator3.AppendChild(rectangle4);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = classicBorderDecorator3 };
        var trigger5 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger5.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger5);
        var trigger6 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger6.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger6);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Creates top level resource 136 of the dictionary (line 5831 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create311()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 11 21 L 0 21 L 0 6 L 5 1 L 6 1 L 11 6 z"));
        canvas3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightLightBrushKey);
        path5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 0.5 20 L 0.5 5.5 L 5 0.5 L 5.5 0.5"));
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 5.5 0.5 L 6 0.5 L 10.5 5.5 L 10.5 20.5 L 0 20.5"));
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightBrushKey);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 1.5 19 L 1.5 5.5 L 5 1.5 L 5.5 1.5"));
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        Create312(path8);
        canvas3.AppendChild(path8);
        Create313(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create314(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5863 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create312(FrameworkElementFactory path8)
    {
        path8.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkBrushKey);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 5.5 1.5 L 6 1.5 L 9.5 5.5 L 9.5 19.5 L 1.0 19.5"));
    }

    /// <summary>Adds more to an object of an earlier method (line 5867 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private static void Create313(FrameworkElementFactory canvas3)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(UIElement.OpacityProperty, Double0_5);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9 19 L 2 19 L 2 6 L 5.5 2 L 9 6 z"));
        canvas3.AppendChild(path9);
    }

    /// <summary>Adds more to an object of an earlier method (line 5872 of the XAML).</summary>
    /// <param name="controlTemplate2">The object to add to.</param>
    private static void Create314(ControlTemplate controlTemplate2)
    {
        var trigger9 = new Trigger { Property = Thumb.IsDraggingProperty, Value = true };
        trigger9.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger9);
        var trigger10 = new Trigger { Property = UIElement.IsEnabledProperty, Value = false };
        trigger10.Setters.Add(new Setter(Control.ForegroundProperty, new DynamicResourceExtension(SystemColors.ControlLightLightBrushKey)));
        controlTemplate2.Triggers.Add(trigger10);
    }

    /// <summary>Creates top level resource 137 of the dictionary (line 5887 of the XAML).</summary>
    /// <returns>The created object.</returns>
    private static Style Create315()
    {
        var style1 = new Style(typeof(Thumb));
        style1.Setters.Add(new Setter(FrameworkElement.OverridesDefaultStyleProperty, true));
        style1.Setters.Add(new Setter(Control.ForegroundProperty, null));
        style1.Setters.Add(new Setter(Control.BackgroundProperty, new DynamicResourceExtension(SystemColors.ControlBrushKey)));
        style1.Setters.Add(new Setter(FrameworkElement.HeightProperty, Double21));
        style1.Setters.Add(new Setter(FrameworkElement.WidthProperty, Double11));
        var canvas3 = new FrameworkElementFactory(typeof(Canvas));
        canvas3.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        var path4 = new FrameworkElementFactory(typeof(ShapePath));
        path4.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        path4.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 11 0 L 0 0 L 0 15 L 5 21 L 6 21 L 11 15 z"));
        canvas3.AppendChild(path4);
        var path5 = new FrameworkElementFactory(typeof(ShapePath));
        path5.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightLightBrushKey);
        path5.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path5.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 10 0.5 L 0.5 0.5 L 0.5 15.5 L 5 20.5 L 5.5 20.5"));
        canvas3.AppendChild(path5);
        var path6 = new FrameworkElementFactory(typeof(ShapePath));
        path6.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkDarkBrushKey);
        path6.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path6.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 5.5 20.5 L 6 20.5 L 10.5 15.5 L 10.5 0"));
        canvas3.AppendChild(path6);
        var path7 = new FrameworkElementFactory(typeof(ShapePath));
        path7.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlLightBrushKey);
        path7.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path7.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9 1.5 L 1.5 1.5 L 1.5 15.5 L 5 19.5 L 5.5 19.5"));
        canvas3.AppendChild(path7);
        var path8 = new FrameworkElementFactory(typeof(ShapePath));
        Create316(path8);
        canvas3.AppendChild(path8);
        Create317(canvas3);
        var controlTemplate2 = new ControlTemplate(typeof(Thumb)) { VisualTree = canvas3 };
        Create314(controlTemplate2);
        style1.Setters.Add(new Setter(Control.TemplateProperty, controlTemplate2));
        return style1;
    }

    /// <summary>Adds more to an object of an earlier method (line 5919 of the XAML).</summary>
    /// <param name="path8">The object to add to.</param>
    private static void Create316(FrameworkElementFactory path8)
    {
        path8.SetResourceReference(Shape.StrokeProperty, SystemColors.ControlDarkBrushKey);
        path8.SetValue(Shape.StrokeThicknessProperty, 1.0);
        path8.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 5.5 19.5 L 6 19.5 L 9.5 15.5 L 9.5 1"));
    }

    /// <summary>Adds more to an object of an earlier method (line 5923 of the XAML).</summary>
    /// <param name="canvas3">The object to add to.</param>
    private static void Create317(FrameworkElementFactory canvas3)
    {
        var path9 = new FrameworkElementFactory(typeof(ShapePath));
        path9.SetValue(Shape.FillProperty, new TemplateBindingExtension(Control.ForegroundProperty));
        path9.SetValue(UIElement.OpacityProperty, Double0_5);
        path9.SetValue(ShapePath.DataProperty, ThemeBuildSupport.GeometryOf("M 9 2 L 2 2 L 2 15 L 5.5 19 L 9 15 z"));
        canvas3.AppendChild(path9);
    }
}
