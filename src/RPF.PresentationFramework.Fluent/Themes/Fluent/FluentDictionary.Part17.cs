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
        _resources.Add(TextTextBoxIconFontSize, Double12);
        _resources.Add(TextTextBoxClearButtonMargin, ThemeBuildSupport.ThicknessOf(Text0444));
        _resources.Add(TextTextBoxClearButtonPadding, ThemeBuildSupport.ThicknessOf("0,0,-2,0"));
        _resources.Add(TextDefaultTextBoxBaseStyle, Create412());
        _resources.Add(TextDefaultTextBoxControlTemplat, Create416());
        _resources.Add(TextDefaultTextBoxInvalidationSt, Create423());
        _resources.Add(TextDefaultTextBoxStyle, Create424());
        _resources.Add(typeof(TextBoxBase), Create425());
        _resources.Add(typeof(TextBox), Create426());
        _resources.Add(TextDefaultThumbStyle, Create427());
        _resources.Add(typeof(Thumb), Create428());
        _resources.Add(TextToggleButtonPadding, ThemeBuildSupport.ThicknessOf(Text115116));
        _resources.Add(TextToggleButtonBorderThemeThick, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add("ToggleButtonIconMargin", ThemeBuildSupport.ThicknessOf(Text0080));
        _resources.Add(TextDefaultToggleButtonStyle, Create429());
        _resources.Add(typeof(ToggleButton), Create434());
        _resources.Add(TextToolBarChevronDownGlyph, Text244);
        _resources.Add(TextToolBarButtonBaseStyle, Create435());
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
        _resources.Add(TextToolBarThumbStyle, Create444());
        _resources.Add(TextToolBarOverflowButtonStyle, Create445());
        _resources.Add(typeof(ToolBar), Create446());
        _resources.Add(typeof(ToolBarTray), Create451());
        _resources.Add(TextToolTipBorderPadding, ThemeBuildSupport.ThicknessOf("9,6,9,8"));
        _resources.Add(TextToolTipMaxWidth, Double320);
        _resources.Add(TextToolTipBorderThemeThickness, ThemeBuildSupport.ThicknessOf(Text1));
        _resources.Add(TextDefaultToolTipStyle, Create452());
        _resources.Add(typeof(ToolTip), Create454());
        _resources.Add(TextDefaultTreeViewStyle, Create455());
        _resources.Add(typeof(TreeView), Create458());
        _resources.Add(TextTreeViewItemChevronSize, Double10);
        _resources.Add("TreeViewItemFontSize", Double14);
        _resources.Add(TextTreeViewChevronRightGlyph, Text520);
        _resources.Add(TextTreeViewChevronLeftGlyph, Text518);
        _resources.Add(TextExpandCollapseToggleButtonSt, Create459());
        _resources.Add(TextDefaultTreeViewItemStyle, Create462());
        _resources.Add(typeof(TreeViewItem), Create469());
        _resources.Add(TextDefaultUserControlStyle, Create470());
        _resources.Add(typeof(UserControl), Create471());
    }

    /// <summary>Adds the top level resources 409 to 411 to the dictionary.</summary>
    private void Build494()
    {
        _resources.Add(TextWindowTemplateKey, Create472());
        _resources.Add(TextDefaultWindowStyle, Create474());
        _resources.Add(typeof(Window), Create476());
    }
}
