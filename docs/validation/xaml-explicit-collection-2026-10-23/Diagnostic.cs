using System;
using System.Windows;
using System.Windows.Controls;
using System.Xaml;

var markup = """
<Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" Padding="6" Background="#FFFFFF" BorderBrush="#4C51BF">
  <StackPanel Orientation="Vertical">
    <TextBlock Text="Runtime XAML" FontFamily="Arial" FontSize="16" />
    <TextBlock Text="Nested content" Margin="0,4,0,0" />
  </StackPanel>
</Border>
""";
Console.WriteLine(typeof(Border).Assembly.FullName);
var original = XamlServices.Parse(markup);
var serialized = XamlServices.Save(original);
Console.WriteLine(serialized);
var reader = new XamlXmlReader(new System.IO.StringReader(serialized));
while (reader.Read())
{
    Console.WriteLine($"NODE {reader.NodeType} type={reader.Type} member={reader.Member} value={reader.Value}");
}
try
{
    Console.WriteLine(XamlServices.Parse(serialized).GetType());
}
catch (Exception exception)
{
    Console.WriteLine("ROUNDTRIP FAILURE: " + exception.GetType().Name);
}
var direct = """
<TextBlock xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
  <TextBlock.TextEffects><TextEffect PositionStart="4" PositionCount="5" /></TextBlock.TextEffects>
</TextBlock>
""";
var block = (System.Windows.Controls.TextBlock)XamlServices.Parse(direct);
Console.WriteLine($"DIRECT ITEM: {block.TextEffects.Count}, {block.TextEffects[0].PositionStart}, {block.TextEffects[0].PositionCount}");
