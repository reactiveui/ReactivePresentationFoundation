using System.Windows;
using System.Windows.Documents;
internal static class Program
{
 [STAThread] private static void Main()
 {
  for(int kind=0;kind<10;kind++)
  {
   TextElement e=kind switch{0=>new Run("abcd"),1=>new Span(new Run("abcd")),2=>new Bold(new Run("abcd")),3=>new Italic(new Run("abcd")),4=>new Underline(new Run("abcd")),5=>new Hyperlink(new Run("abcd")),6=>new Paragraph(new Run("abcd")),7=>new Section(new Paragraph(new Run("abcd"))),8=>new LineBreak(),_=>new InlineUIContainer()};
   FlowDocument d=e is Block b?new(b):new(new Paragraph((Inline)e));
   foreach(var edge in new[]{"ContentStart","ContentEnd","ElementStart","ElementEnd"}){var p=At(e,edge);Console.WriteLine($"{e.GetType().Name}/{edge}:{p.LogicalDirection}:copy={p.GetPositionAtOffset(0)!.LogicalDirection}:parent={p.Parent.GetType().Name}");}
  }
  foreach(var edge in new[]{"ContentStart","ContentEnd"})
  {
   var r=new Run("abcd");var d=new FlowDocument(new Paragraph(r));_ = r.Text;var p=At(r,edge);var copy=p.GetPositionAtOffset(0)!;p.InsertTextInRun("X");Console.WriteLine($"edit/{edge}:run={r.Text}:before={p.GetTextInRun(LogicalDirection.Backward)}:after={p.GetTextInRun(LogicalDirection.Forward)}:copyBefore={copy.GetTextInRun(LogicalDirection.Backward)}:copyAfter={copy.GetTextInRun(LogicalDirection.Forward)}:same={ReferenceEquals(p.Parent,r)}");
  }
  var run=new Run("abcd");var span=new Bold(run);var tail=new Run("efgh");var para=new Paragraph(span);para.Inlines.Add(tail);_=new FlowDocument(para);
  foreach(var edge in new[]{"ContentStart","ContentEnd","ElementStart","ElementEnd"}){var p=At(run,edge);var n=p.GetInsertionPosition(p.LogicalDirection);Console.WriteLine($"normalize/{edge}:delta={p.GetOffsetToPosition(n)}:run={((Run)n.Parent).Text}:gravity={n.LogicalDirection}");}
 }
 private static TextPointer At(TextElement e,string edge)=>edge switch{"ContentStart"=>e.ContentStart,"ContentEnd"=>e.ContentEnd,"ElementStart"=>e.ElementStart,_=>e.ElementEnd};
}
