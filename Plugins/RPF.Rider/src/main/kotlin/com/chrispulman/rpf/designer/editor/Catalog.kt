package com.chrispulman.rpf.designer.editor

/** A control that can be dragged from the toolbox. [snippet] is inserted as XAML. */
data class ToolboxItem(val category: String, val name: String, val snippet: String)

object Catalog {
    // Only element types the RPF XAML compiler accepts are offered.
    val toolbox: List<ToolboxItem> = listOf(
        ToolboxItem("Layout", "Grid", "<Grid>\n</Grid>"),
        ToolboxItem("Layout", "StackPanel", "<StackPanel Orientation=\"Vertical\">\n</StackPanel>"),
        ToolboxItem("Layout", "DockPanel", "<DockPanel>\n</DockPanel>"),
        ToolboxItem("Layout", "WrapPanel", "<WrapPanel>\n</WrapPanel>"),
        ToolboxItem("Layout", "Canvas", "<Canvas Height=\"200\">\n</Canvas>"),
        ToolboxItem("Layout", "UniformGrid", "<UniformGrid Rows=\"2\" Columns=\"2\">\n</UniformGrid>"),
        ToolboxItem("Layout", "Border", "<Border BorderBrush=\"Gray\" BorderThickness=\"1\" Padding=\"8\">\n</Border>"),
        ToolboxItem("Layout", "ScrollViewer", "<ScrollViewer>\n</ScrollViewer>"),
        ToolboxItem("Layout", "GroupBox", "<GroupBox Header=\"Group\">\n</GroupBox>"),
        ToolboxItem("Layout", "Expander", "<Expander Header=\"Expander\">\n</Expander>"),
        ToolboxItem("Layout", "TabControl", "<TabControl>\n    <TabItem Header=\"Tab 1\">\n    </TabItem>\n</TabControl>"),
        ToolboxItem("Layout", "GridSplitter", "<GridSplitter Width=\"5\" HorizontalAlignment=\"Stretch\" />"),
        ToolboxItem("Layout", "Separator", "<Separator />"),
        ToolboxItem("Common", "Button", "<Button Content=\"Button\" Width=\"100\" Height=\"30\" />"),
        ToolboxItem("Common", "TextBlock", "<TextBlock Text=\"TextBlock\" />"),
        ToolboxItem("Common", "TextBox", "<TextBox Text=\"\" Width=\"160\" Height=\"28\" />"),
        ToolboxItem("Common", "Label", "<Label Content=\"Label\" />"),
        ToolboxItem("Common", "CheckBox", "<CheckBox Content=\"CheckBox\" />"),
        ToolboxItem("Common", "RadioButton", "<RadioButton Content=\"RadioButton\" GroupName=\"Group\" />"),
        ToolboxItem("Common", "ComboBox", "<ComboBox Width=\"160\">\n    <ComboBoxItem Content=\"Item 1\" />\n    <ComboBoxItem Content=\"Item 2\" />\n</ComboBox>"),
        ToolboxItem("Common", "ListBox", "<ListBox Height=\"100\">\n    <ListBoxItem Content=\"Item 1\" />\n    <ListBoxItem Content=\"Item 2\" />\n</ListBox>"),
        ToolboxItem("Common", "Slider", "<Slider Minimum=\"0\" Maximum=\"100\" Value=\"50\" Width=\"160\" />"),
        ToolboxItem("Common", "ProgressBar", "<ProgressBar Minimum=\"0\" Maximum=\"100\" Value=\"40\" Height=\"16\" Width=\"160\" />"),
        ToolboxItem("Common", "PasswordBox", "<PasswordBox Width=\"160\" Height=\"28\" />"),
        ToolboxItem("Common", "RepeatButton", "<RepeatButton Content=\"Repeat\" Width=\"100\" Height=\"30\" />"),
        ToolboxItem("Common", "Image", "<Image Source=\"\" Width=\"100\" Height=\"100\" />"),
        ToolboxItem("Common", "RichTextBox", "<RichTextBox Height=\"120\" />"),
        ToolboxItem("Common", "ItemsControl", "<ItemsControl />"),
    )

    /** Types that lay out multiple children. */
    val panels = setOf("Grid", "StackPanel", "DockPanel", "WrapPanel", "Canvas", "UniformGrid", "TabItem")

    /** Types with a single Content child. */
    val contentHosts = setOf(
        "Border", "ScrollViewer", "GroupBox", "Expander", "UserControl", "Window", "Page", "ContentControl",
    )

    val collectionHosts = setOf("TabControl", "ComboBox", "ListBox", "ItemsControl")

    /** Common properties offered in the "add property" box, by general kind. */
    val commonProperties = listOf(
        "Name", "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight", "Margin", "Padding",
        "HorizontalAlignment", "VerticalAlignment", "HorizontalContentAlignment", "VerticalContentAlignment",
        "Background", "Foreground", "BorderBrush", "BorderThickness", "Opacity", "Visibility", "IsEnabled",
        "FontFamily", "FontSize", "FontWeight", "FontStyle", "Content", "Text", "Header", "ToolTip", "Tag",
        "Grid.Row", "Grid.Column", "Grid.RowSpan", "Grid.ColumnSpan", "Canvas.Left", "Canvas.Top", "Canvas.Right", "Canvas.Bottom",
        "DockPanel.Dock", "Orientation", "TextWrapping", "TextAlignment", "Stretch", "Cursor", "Panel.ZIndex",
    )

    /** Known value lists for combo editing. */
    val enumValues: Map<String, List<String>> = mapOf(
        "HorizontalAlignment" to listOf("Left", "Center", "Right", "Stretch"),
        "VerticalAlignment" to listOf("Top", "Center", "Bottom", "Stretch"),
        "HorizontalContentAlignment" to listOf("Left", "Center", "Right", "Stretch"),
        "VerticalContentAlignment" to listOf("Top", "Center", "Bottom", "Stretch"),
        "Visibility" to listOf("Visible", "Hidden", "Collapsed"),
        "Orientation" to listOf("Horizontal", "Vertical"),
        "TextWrapping" to listOf("NoWrap", "Wrap", "WrapWithOverflow"),
        "TextAlignment" to listOf("Left", "Center", "Right", "Justify"),
        "FontWeight" to listOf("Normal", "Bold", "Light", "SemiBold", "ExtraBold"),
        "FontStyle" to listOf("Normal", "Italic", "Oblique"),
        "DockPanel.Dock" to listOf("Left", "Top", "Right", "Bottom"),
        "Stretch" to listOf("None", "Fill", "Uniform", "UniformToFill"),
        "IsEnabled" to listOf("True", "False"),
        "IsChecked" to listOf("True", "False"),
    )
}
