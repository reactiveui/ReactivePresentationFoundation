// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Fluent/Themes/Fluent.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Microsoft.Windows.Themes;

/// <summary>Part 17 of the theme dictionary themes/fluent: instance methods that create its resources.</summary>
internal sealed partial class FluentDictionary
{
    /// <summary>Adds the top level resources 361 to 384 to the dictionary.</summary>
    private void Build492()
    {
        _resources.Add("TextBoxClearButtonHeight", Double24);
        _resources.Add("ClearGlyph", Text926);
        _resources.Add(ResourceKeys.TextBoxIconFontSize, Double12);
        _resources.Add(ResourceKeys.TextBoxClearButtonMargin, ThemeBuildSupport.ThicknessOf(Text0444));
        _resources.Add(ResourceKeys.TextBoxClearButtonPadding, ThemeBuildSupport.ThicknessOf("0,0,-2,0"));
        _resources.Add(ResourceKeys.DefaultTextBoxBaseStyle, Create412());
        _resources.Add(ResourceKeys.DefaultTextBoxControlTemplate, Create416());
        _resources.Add(ResourceKeys.DefaultTextBoxInvalidationStyle, Create423());
        _resources.Add(ResourceKeys.DefaultTextBoxStyle, Create424());
        _resources.Add(typeof(TextBoxBase), Create425());
        _resources.Add(typeof(TextBox), Create426());
        _resources.Add(ResourceKeys.DefaultThumbStyle, Create427());
        _resources.Add(typeof(Thumb), Create428());
        _resources.Add(ResourceKeys.ToggleButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(ResourceKeys.ToggleButtonBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ToggleButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(ResourceKeys.DefaultToggleButtonStyle, Create429());
        _resources.Add(typeof(ToggleButton), Create434());
        _resources.Add(ResourceKeys.ToolBarChevronDownGlyph, Text244);
        _resources.Add(ResourceKeys.ToolBarButtonBaseStyle, Create435());
        _resources.Add(ToolBar.ButtonStyleKey, Create436());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create434());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create63());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create334());
    }

    /// <summary>Adds the top level resources 385 to 408 to the dictionary.</summary>
    private void Build493()
    {
        _resources.Add(ToolBar.ComboBoxStyleKey, Create95());
        _resources.Add(ToolBar.MenuStyleKey, Create274());
        _resources.Add(ToolBar.SeparatorStyleKey, Create359());
        _resources.Add(ToolBar.TextBoxStyleKey, Create443());
        _resources.Add(ResourceKeys.ToolBarThumbStyle, Create444());
        _resources.Add(ResourceKeys.ToolBarOverflowButtonStyle, Create445());
        _resources.Add(typeof(ToolBar), Create446());
        _resources.Add(typeof(ToolBarTray), Create451());
        _resources.Add(ResourceKeys.ToolTipBorderPadding, ThemeBuildSupport.ThicknessOf("9,6,9,8"));
        _resources.Add(ResourceKeys.ToolTipMaxWidth, Double320);
        _resources.Add(ResourceKeys.ToolTipBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(ResourceKeys.DefaultToolTipStyle, Create452());
        _resources.Add(typeof(ToolTip), Create454());
        _resources.Add(ResourceKeys.DefaultTreeViewStyle, Create455());
        _resources.Add(typeof(TreeView), Create458());
        _resources.Add(ResourceKeys.TreeViewItemChevronSize, Double10);
        _resources.Add("TreeViewItemFontSize", Double14);
        _resources.Add(ResourceKeys.TreeViewChevronRightGlyph, Text520);
        _resources.Add(ResourceKeys.TreeViewChevronLeftGlyph, Text518);
        _resources.Add(ResourceKeys.ExpandCollapseToggleButtonStyle, Create459());
        _resources.Add(ResourceKeys.DefaultTreeViewItemStyle, Create462());
        _resources.Add(typeof(TreeViewItem), Create469());
        _resources.Add(ResourceKeys.DefaultUserControlStyle, Create470());
        _resources.Add(typeof(UserControl), Create471());
    }

    /// <summary>Adds the top level resources 409 to 411 to the dictionary.</summary>
    private void Build494()
    {
        _resources.Add(ResourceKeys.WindowTemplateKey, Create472());
        _resources.Add(ResourceKeys.DefaultWindowStyle, Create474());
        _resources.Add(typeof(Window), Create476());
    }
}
