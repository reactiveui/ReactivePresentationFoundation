using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
class Program {
[STAThread] static void Main() {
var app=new Application();var editor=new RichTextBox();var button=new Button{Content="Focus target"};var panel=new StackPanel();panel.Children.Add(editor);panel.Children.Add(button);var window=new Window{Content=panel,Width=400,Height=300};
window.Loaded+=async (_,_)=>{await window.Dispatcher.InvokeAsync(()=>{},DispatcherPriority.ApplicationIdle);
foreach(var mode in new[]{"paste-unfocused","paste-focused","selection-text"}){
editor.Document=new FlowDocument();if(mode=="paste-unfocused")button.Focus();else editor.Focus();
editor.Selection.ApplyPropertyValue(TextElement.FontWeightProperty,FontWeights.Bold);editor.Selection.ApplyPropertyValue(TextElement.FontStyleProperty,FontStyles.Italic);
Console.WriteLine($"before:{mode};focus={editor.IsKeyboardFocused};caret={editor.Selection.GetPropertyValue(TextElement.FontWeightProperty)}/{editor.Selection.GetPropertyValue(TextElement.FontStyleProperty)}");
if(mode=="selection-text"){Clipboard.SetText("unrelated marker");editor.Selection.Text="Future input";}else{Clipboard.SetText("Future input");editor.Paste();}
Console.WriteLine($"text:{new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd).Text.TrimEnd()}");
foreach(var p in editor.Document.Blocks.OfType<Paragraph>())foreach(var r in p.Inlines.OfType<Run>())Console.WriteLine($"run:{r.Text}/{r.FontWeight}/{r.FontStyle}");
}Clipboard.Clear();window.Close();};app.Run(window);
}}