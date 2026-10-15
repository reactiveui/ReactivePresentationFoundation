export interface ToolboxItem {
  category: string;
  name: string;
  snippet: string;
}

/** Controls offered in the toolbox; the host filters them to what the RPF compiler accepts on this OS. */
export const toolbox: ToolboxItem[] = [
  { category: 'Layout', name: 'Grid', snippet: '<Grid>\n</Grid>' },
  { category: 'Layout', name: 'StackPanel', snippet: '<StackPanel Orientation="Vertical">\n</StackPanel>' },
  { category: 'Layout', name: 'DockPanel', snippet: '<DockPanel>\n</DockPanel>' },
  { category: 'Layout', name: 'WrapPanel', snippet: '<WrapPanel>\n</WrapPanel>' },
  { category: 'Layout', name: 'Canvas', snippet: '<Canvas Height="200">\n</Canvas>' },
  { category: 'Layout', name: 'UniformGrid', snippet: '<UniformGrid Rows="2" Columns="2">\n</UniformGrid>' },
  { category: 'Layout', name: 'Border', snippet: '<Border BorderBrush="Gray" BorderThickness="1" Padding="8">\n</Border>' },
  { category: 'Layout', name: 'ScrollViewer', snippet: '<ScrollViewer>\n</ScrollViewer>' },
  { category: 'Layout', name: 'GroupBox', snippet: '<GroupBox Header="Group">\n</GroupBox>' },
  { category: 'Layout', name: 'Expander', snippet: '<Expander Header="Expander">\n</Expander>' },
  { category: 'Layout', name: 'TabControl', snippet: '<TabControl>\n    <TabItem Header="Tab 1">\n    </TabItem>\n</TabControl>' },
  { category: 'Layout', name: 'GridSplitter', snippet: '<GridSplitter Width="5" HorizontalAlignment="Stretch" />' },
  { category: 'Layout', name: 'Separator', snippet: '<Separator />' },
  { category: 'Common', name: 'Button', snippet: '<Button Content="Button" Width="100" Height="30" />' },
  { category: 'Common', name: 'TextBlock', snippet: '<TextBlock Text="TextBlock" />' },
  { category: 'Common', name: 'TextBox', snippet: '<TextBox Text="" Width="160" Height="28" />' },
  { category: 'Common', name: 'Label', snippet: '<Label Content="Label" />' },
  { category: 'Common', name: 'CheckBox', snippet: '<CheckBox Content="CheckBox" />' },
  { category: 'Common', name: 'RadioButton', snippet: '<RadioButton Content="RadioButton" GroupName="Group" />' },
  { category: 'Common', name: 'ComboBox', snippet: '<ComboBox Width="160">\n    <ComboBoxItem Content="Item 1" />\n    <ComboBoxItem Content="Item 2" />\n</ComboBox>' },
  { category: 'Common', name: 'ListBox', snippet: '<ListBox Height="100">\n    <ListBoxItem Content="Item 1" />\n    <ListBoxItem Content="Item 2" />\n</ListBox>' },
  { category: 'Common', name: 'Slider', snippet: '<Slider Minimum="0" Maximum="100" Value="50" Width="160" />' },
  { category: 'Common', name: 'ProgressBar', snippet: '<ProgressBar Minimum="0" Maximum="100" Value="40" Height="16" Width="160" />' },
  { category: 'Common', name: 'PasswordBox', snippet: '<PasswordBox Width="160" Height="28" />' },
  { category: 'Common', name: 'RepeatButton', snippet: '<RepeatButton Content="Repeat" Width="100" Height="30" />' },
  { category: 'Common', name: 'Image', snippet: '<Image Source="" Width="100" Height="100" />' },
  { category: 'Common', name: 'RichTextBox', snippet: '<RichTextBox Height="120" />' },
  { category: 'Common', name: 'ItemsControl', snippet: '<ItemsControl />' },
];

/** Types that lay out multiple children or hold a collection; anything else gets the new control as a sibling. */
export const containerTypes = new Set([
  'Grid', 'StackPanel', 'DockPanel', 'WrapPanel', 'Canvas', 'UniformGrid', 'TabItem', 'Border', 'ScrollViewer', 'GroupBox',
  'Expander', 'UserControl', 'Window', 'Page', 'ContentControl', 'TabControl', 'ComboBox', 'ListBox', 'ItemsControl',
]);

/** Panels whose children are positioned with attached properties. */
export const attachedByPanel: Record<string, { name: string; values?: string[] }[]> = {
  Grid: [{ name: 'Grid.Row' }, { name: 'Grid.Column' }, { name: 'Grid.RowSpan' }, { name: 'Grid.ColumnSpan' }],
  Canvas: [{ name: 'Canvas.Left' }, { name: 'Canvas.Top' }, { name: 'Canvas.Right' }, { name: 'Canvas.Bottom' }, { name: 'Panel.ZIndex' }],
  DockPanel: [{ name: 'DockPanel.Dock', values: ['Left', 'Top', 'Right', 'Bottom'] }],
};
