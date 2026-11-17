// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Provides the default scrolling template for list boxes.</summary>
public partial class ListBox
{
    /// <summary>Creates the default scrollable host for a list box's items.</summary>
    /// <returns>The sealed default template.</returns>
    private static ControlTemplate CreateDefaultControlTemplate()
    {
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(Border));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ScrollViewer));
        RPF.FrameworkElementFactoryTypeRegistry.Register(typeof(ItemsPresenter));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        var viewer = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ScrollViewer");
        viewer.SetValue(FocusableProperty, false);
        viewer.SetValue(PaddingProperty, new TemplateBindingExtension(PaddingProperty));
        viewer.SetValue(ScrollViewer.CanContentScrollProperty, new TemplateBindingExtension(ScrollViewer.CanContentScrollProperty));
        viewer.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.HorizontalScrollBarVisibilityProperty));
        viewer.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty, new TemplateBindingExtension(ScrollViewer.VerticalScrollBarVisibilityProperty));
        viewer.AppendChild(new(typeof(ItemsPresenter)));
        border.AppendChild(viewer);
        var template = new ControlTemplate(typeof(ListBox)) { VisualTree = border };
        var grouping = new MultiTrigger();
        grouping.Conditions.Add(new(IsGroupingProperty, true));
        grouping.Conditions.Add(new(VirtualizingPanel.IsVirtualizingWhenGroupingProperty, false));
        grouping.Setters.Add(new Setter(ScrollViewer.CanContentScrollProperty, false, "PART_ScrollViewer"));
        template.Triggers.Add(grouping);
        template.Seal();
        return template;
    }
}
