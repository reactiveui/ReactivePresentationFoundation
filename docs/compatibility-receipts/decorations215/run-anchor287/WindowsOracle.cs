using System.Windows;
using System.Windows.Documents;
internal static class Program
{
 [STAThread] private static void Main()
 {
  foreach(var kind in new[]{"line", "paragraph", "inline"}) foreach(var throwing in new[]{false,true})
  {
   var run=new ObservedRun { Text="abcd" }; var para=new Paragraph(run); var doc=new FlowDocument(para);
   var left=run.ContentStart.GetPositionAtOffset(1)!; var right=run.ContentStart.GetPositionAtOffset(3)!;
   var back=run.ContentStart.GetPositionAtOffset(2, LogicalDirection.Backward)!; var forward=run.ContentStart.GetPositionAtOffset(2, LogicalDirection.Forward)!;
   var cut=run.ContentStart.GetPositionAtOffset(2)!; var calls=0;
   string View()=> $"blocks={doc.Blocks.Count};inlines={para.Inlines.Count};run={run.Text};L={left.GetTextInRun(LogicalDirection.Forward)};R={right.GetTextInRun(LogicalDirection.Forward)};B={((Run?)back.Parent)?.Text};F={((Run?)forward.Parent)?.Text};RP={((Run?)right.Parent)?.Text}";
   run.Callback=()=>{calls++;Console.WriteLine($"{kind}/{throwing}:callback:{View()}");if(throwing)throw new InvalidOperationException("callback");};
   try { if(kind=="line")cut.InsertLineBreak();else if(kind=="paragraph")cut.InsertParagraphBreak();else _=new Run("X",cut); Console.WriteLine($"{kind}/{throwing}:success"); }catch(Exception ex){Console.WriteLine($"{kind}/{throwing}:error:{ex.GetType().Name}:{ex.Message}");}
   run.Callback=null; Console.WriteLine($"{kind}/{throwing}:after:calls={calls}:{View()}");
   right.InsertTextInRun("!");Console.WriteLine($"{kind}/{throwing}:edit:{((Run?)right.Parent)?.Text}");
  }
 }
 private sealed class ObservedRun:Run
 {
  public Action? Callback {get;set;}
  protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){base.OnPropertyChanged(e);if(e.Property==TextProperty) Callback?.Invoke();}
 }
}
