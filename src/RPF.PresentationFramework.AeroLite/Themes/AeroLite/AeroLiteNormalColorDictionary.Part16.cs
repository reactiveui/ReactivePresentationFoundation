// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Themes/AeroLite.NormalColor.xaml.
// Produced from that file by tools/ThemeDictionaryGenerator; run the tool again instead of editing this file.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Navigation;

namespace Microsoft.Windows.Themes;

/// <summary>Part 16 of the theme dictionary themes/aerolite.normalcolor: instance methods that create its resources.</summary>
internal sealed partial class AeroLiteNormalColorDictionary
{
    /// <summary>Adds the top level resources 25 to 48 to the dictionary.</summary>
    private void Build570()
    {
        _resources.Add(new ComponentResourceKey(typeof(DataGrid), TextDataGridSelectAllButtonStyle), Create67());
        _resources.Add(typeof(DataGrid), Create68());
        _resources.Add(typeof(DataGridColumnHeadersPresenter), Create78());
        _resources.Add(Text104, Create79());
        _resources.Add(Text105, Create80());
        _resources.Add(DataGridColumnHeader.ColumnFloatingHeaderStyleKey, Create81());
        _resources.Add(DataGridColumnHeader.ColumnHeaderDropSeparatorStyleKey, Create82());
        _resources.Add(typeof(DataGridRow), Create83());
        _resources.Add(typeof(DataGridCellsPresenter), Create86());
        _resources.Add(DataGrid.FocusBorderBrushKey, Create87());
        _resources.Add(Text112, Create88());
        _resources.Add(typeof(DataGridCell), Create89());
        _resources.Add(DataGridComboBoxColumn.TextBlockComboBoxStyleKey, Create91());
        _resources.Add(typeof(DataGridColumnHeader), Create92());
        _resources.Add(typeof(DataGridRowHeader), Create93());
        _resources.Add(Text120, Create87());
        _resources.Add(Text121, Create97());
        _resources.Add(Text123, Create98());
        _resources.Add(Text125, Create99());
        _resources.Add(Text127, Create100());
        _resources.Add(Text129, Create101());
        _resources.Add(Text136, Create104());
        _resources.Add(Text138, Create107());
        _resources.Add(Text139, Create110());
    }

    /// <summary>Adds the top level resources 49 to 72 to the dictionary.</summary>
    private void Build571()
    {
        _resources.Add(typeof(Expander), Create112());
        _resources.Add(SystemParameters.FocusVisualStyleKey, Create116());
        _resources.Add("\u010b", Create117());
        _resources.Add("\u010c", Create118());
        _resources.Add(Text148, Create119());
        _resources.Add(Text149, Create120());
        _resources.Add(Text151, Create121());
        _resources.Add(typeof(GridSplitter), Create122());
        _resources.Add(Text153, Create123());
        _resources.Add(Text155, Create124());
        _resources.Add(typeof(GroupBox), Create125());
        _resources.Add(typeof(GroupItem), Create129());
        _resources.Add(typeof(HeaderedContentControl), Create130());
        _resources.Add(typeof(Hyperlink), Create131());
        _resources.Add(typeof(ItemsControl), Create132());
        _resources.Add(typeof(Label), Create133());
        _resources.Add(Text163, Create134());
        _resources.Add(typeof(ListBox), Create135());
        _resources.Add("\u0119", Create137());
        _resources.Add("\u011a", Create137());
        _resources.Add(Text168, Create139());
        _resources.Add(Text170, Create140());
        _resources.Add(Text172, Create141());
        _resources.Add(Text174, Create142());
    }

    /// <summary>Adds the top level resources 73 to 96 to the dictionary.</summary>
    private void Build572()
    {
        _resources.Add(Text176, Create143());
        _resources.Add(Text178, Create144());
        _resources.Add(typeof(ListBoxItem), Create145());
        _resources.Add(GridView.GridViewScrollViewerStyleKey, Create148());
        _resources.Add(Text189, Create153());
        _resources.Add(typeof(GridViewColumnHeader), Create154());
        _resources.Add(GridView.GridViewStyleKey, Create157());
        _resources.Add(GridView.GridViewItemContainerStyleKey, Create159());
        _resources.Add(Text201, Create162());
        _resources.Add(Text203, Create163());
        _resources.Add(Text205, Create164());
        _resources.Add("\u0122", Create164());
        _resources.Add(Text208, Create87());
        _resources.Add(Text209, Create167());
        _resources.Add("\u0125", Create167());
        _resources.Add("\u0126", Create87());
        _resources.Add(Text212, Create170());
        _resources.Add(Text214, Create171());
        _resources.Add(Text216, Create98());
        _resources.Add(Text217, Create87());
        _resources.Add(Text218, Create174());
        _resources.Add(Text220, Create99());
        _resources.Add(Text221, Create176());
        _resources.Add(Text223, Create177());
    }

    /// <summary>Adds the top level resources 97 to 120 to the dictionary.</summary>
    private void Build573()
    {
        _resources.Add(typeof(Menu), Create178());
        _resources.Add(Text225, Create179());
        _resources.Add(Text226, Create180());
        _resources.Add(Text228, Create181());
        _resources.Add(Text230, Create182());
        _resources.Add(Text232, Create183());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), "SubmenuContent"), Create184());
        _resources.Add(Text235, Create185());
        _resources.Add(new ComponentResourceKey(typeof(FrameworkElement), TextMenuScrollViewer), Create186());
        _resources.Add(MenuItem.SeparatorStyleKey, Create189());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelItemTemplateKey), Create190());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextTopLevelHeaderTemplateKey), Create194());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuItemTemplateKey), Create200());
        _resources.Add(new ComponentResourceKey(typeof(MenuItem), TextSubmenuHeaderTemplateKey), Create205());
        _resources.Add(typeof(MenuItem), Create211());
        _resources.Add(Text265, Create214());
        _resources.Add(Text266, Create215());
        _resources.Add(Text276, Create216());
        _resources.Add(Text283, Create217());
        _resources.Add(Text291, Create218());
        _resources.Add(Text295, Create219());
        _resources.Add(Text300, Create220());
        _resources.Add(Text303, Create221());
        _resources.Add(Text306, Create222());
    }

    /// <summary>Adds the top level resources 121 to 144 to the dictionary.</summary>
    private void Build574()
    {
        _resources.Add(Text309, Create223());
        _resources.Add(Text313, Create224());
        _resources.Add(Text314, Create225());
        _resources.Add(Text322, Create228());
        _resources.Add(Text333, Create234());
        _resources.Add(Text334, Create235());
        _resources.Add(Text339, Create237());
        _resources.Add(Text341, Create239());
        _resources.Add(typeof(NavigationWindow), Create245());
        _resources.Add(typeof(Page), Create246());
        _resources.Add(Text356, Create247());
        _resources.Add(Text358, Create248());
        _resources.Add(Text360, Create249());
        _resources.Add(typeof(ProgressBar), Create250());
        _resources.Add(Text375, Create255());
        _resources.Add(typeof(ResizeGrip), Create256());
        _resources.Add(Text381, Create167());
        _resources.Add(Text382, Create258());
        _resources.Add(Text384, Create259());
        _resources.Add(Text386, Create98());
        _resources.Add(Text387, Create174());
        _resources.Add(Text388, Create99());
        _resources.Add(Text389, Create263());
        _resources.Add(Text390, Create264());
    }

    /// <summary>Adds the top level resources 145 to 168 to the dictionary.</summary>
    private void Build575()
    {
        _resources.Add(Text393, Create266());
        _resources.Add(Text394, Create267());
        _resources.Add(typeof(ScrollBar), Create268());
        _resources.Add(typeof(ScrollViewer), Create274());
        _resources.Add(typeof(Separator), Create275());
        _resources.Add(Text403, Create276());
        _resources.Add(Text405, Create277());
        _resources.Add(Text407, Create278());
        _resources.Add(Text409, Create279());
        _resources.Add(Text411, Create98());
        _resources.Add(Text412, Create281());
        _resources.Add(Text414, Create99());
        _resources.Add(Text415, Create283());
        _resources.Add(Text417, Create284());
        _resources.Add(Text419, Create285());
        _resources.Add(Text421, Create278());
        _resources.Add(Text422, Create287());
        _resources.Add(Text425, Create288());
        _resources.Add(Text427, Create289());
        _resources.Add(Text429, Create290());
        _resources.Add(Text442, Create295());
        _resources.Add(Text444, Create296());
        _resources.Add(Text446, Create297());
        _resources.Add(Text448, Create298());
    }

    /// <summary>Adds the top level resources 169 to 192 to the dictionary.</summary>
    private void Build576()
    {
        _resources.Add(typeof(Slider), Create303());
        _resources.Add(typeof(StatusBar), Create304());
        _resources.Add(StatusBar.SeparatorStyleKey, Create305());
        _resources.Add(typeof(StatusBarItem), Create306());
        _resources.Add(Text455, Create307());
        _resources.Add(Text457, Create308());
        _resources.Add(Text459, Create309());
        _resources.Add(Text461, Create98());
        _resources.Add(Text462, Create167());
        _resources.Add(Text463, Create308());
        _resources.Add(typeof(TabControl), Create313());
        _resources.Add(typeof(TabItem), Create318());
        _resources.Add(Text480, Create167());
        _resources.Add(Text481, Create322());
        _resources.Add(Text483, Create323());
        _resources.Add(Text485, Create324());
        _resources.Add(typeof(TextBoxBase), Create325());
        _resources.Add(typeof(PasswordBox), Create328());
        _resources.Add(typeof(TextBox), Create331());
        _resources.Add(typeof(RichTextBox), Create332());
        _resources.Add(typeof(Thumb), Create335());
        _resources.Add(Text487, Create336());
        _resources.Add(Text489, Create337());
        _resources.Add(Text491, Create338());
    }

    /// <summary>Adds the top level resources 193 to 216 to the dictionary.</summary>
    private void Build577()
    {
        _resources.Add(typeof(ToolTip), Create339());
        _resources.Add(typeof(TreeView), Create340());
        _resources.Add(Text495, Create344());
        _resources.Add(Text503, Create347());
        _resources.Add(typeof(TreeViewItem), Create348());
        _resources.Add(typeof(UserControl), Create356());
        _resources.Add(Text507, Create357());
        _resources.Add(typeof(Window), Create358());
        _resources.Add(Text508, Create359());
        _resources.Add(Text509, Create360());
        _resources.Add(Text510, Create361());
        _resources.Add(Text514, Create366());
        _resources.Add(Text516, Create367());
        _resources.Add(Text539, Create376());
        _resources.Add(Text542, Create385());
        _resources.Add(SystemParameters.NavigationChromeStyleKey, Create386());
        _resources.Add(Text543, Create387());
        _resources.Add(SystemParameters.NavigationChromeDownLevelStyleKey, Create390());
        _resources.Add(Text545, Create276());
        _resources.Add(Text546, Create277());
        _resources.Add(Text547, Create279());
        _resources.Add(Text548, Create98());
        _resources.Add(Text549, Create281());
        _resources.Add(Text550, Create99());
    }

    /// <summary>Adds the top level resources 217 to 240 to the dictionary.</summary>
    private void Build578()
    {
        _resources.Add(Text551, Create397());
        _resources.Add(Text553, Create398());
        _resources.Add(Text555, Create283());
        _resources.Add(Text556, Create284());
        _resources.Add(Text557, Create401());
        _resources.Add(Text559, Create402());
        _resources.Add(typeof(ToggleButton), Create405());
        _resources.Add(typeof(RepeatButton), Create406());
        _resources.Add(typeof(Button), Create407());
        _resources.Add(Text560, Create167());
        _resources.Add(Text561, Create277());
        _resources.Add(Text562, Create167());
        _resources.Add(Text563, Create98());
        _resources.Add(Text564, Create98());
        _resources.Add(typeof(CheckBox), Create413());
        _resources.Add("\u00e8", Create418());
        _resources.Add(Text573, Create419());
        _resources.Add(Text574, Create276());
        _resources.Add(Text575, Create277());
        _resources.Add(Text576, Create279());
        _resources.Add(Text577, Create98());
        _resources.Add(Text578, Create281());
        _resources.Add(Text579, Create99());
        _resources.Add(Text580, Create283());
    }

    /// <summary>Adds the top level resources 241 to 264 to the dictionary.</summary>
    private void Build579()
    {
        _resources.Add(Text581, Create284());
        _resources.Add(Text582, Create429());
        _resources.Add(Text586, Create431());
        _resources.Add(Text594, Create436());
        _resources.Add(typeof(ComboBox), Create441());
        _resources.Add(typeof(ComboBoxItem), Create442());
        _resources.Add(typeof(ContextMenu), Create445());
        _resources.Add(typeof(DatePicker), Create449());
        _resources.Add(typeof(DatePickerTextBox), Create464());
        _resources.Add(Text625, Create471());
        _resources.Add(typeof(Frame), Create478());
        _resources.Add(typeof(RadioButton), Create479());
        _resources.Add(Text633, Create483());
        _resources.Add(Text635, Create484());
        _resources.Add(Text637, Create485());
        _resources.Add(Text639, Create486());
        _resources.Add(Text641, Create487());
        _resources.Add(Text643, Create488());
        _resources.Add(Text645, Create489());
        _resources.Add(Text647, Create489());
        _resources.Add(Text648, Create491());
        _resources.Add(Text650, Create492());
        _resources.Add(Text652, Create493());
        _resources.Add(Text654, Create494());
    }

    /// <summary>Adds the top level resources 265 to 287 to the dictionary.</summary>
    private void Build580()
    {
        _resources.Add(Text656, Create495());
        _resources.Add(Text657, Create493());
        _resources.Add(Text658, Create495());
        _resources.Add(Text659, Create495());
        _resources.Add(Text660, Create499());
        _resources.Add(Text662, Create500());
        _resources.Add(Text664, Create500());
        _resources.Add(Text665, Create502());
        _resources.Add(Text667, Create503());
        _resources.Add(ToolBar.SeparatorStyleKey, Create504());
        _resources.Add(ToolBar.ButtonStyleKey, Create505());
        _resources.Add(ToolBar.ToggleButtonStyleKey, Create508());
        _resources.Add(ToolBar.CheckBoxStyleKey, Create511());
        _resources.Add(ToolBar.RadioButtonStyleKey, Create512());
        _resources.Add(Text671, Create513());
        _resources.Add(ToolBar.ComboBoxStyleKey, Create515());
        _resources.Add(ToolBar.TextBoxStyleKey, Create524());
        _resources.Add(ToolBar.MenuStyleKey, Create526());
        _resources.Add(Text690, Create552());
        _resources.Add(Text694, Create554());
        _resources.Add(Text701, Create558());
        _resources.Add(typeof(ToolBar), Create562());
        _resources.Add(typeof(ToolBarTray), Create568());
    }
}
