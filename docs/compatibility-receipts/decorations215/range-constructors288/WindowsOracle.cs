using System.Windows;
using System.Windows.Documents;
internal static class Program
{
 [STAThread] private static void Main()
 {
  foreach(var type in new[]{"Span","Bold","Italic","Underline","Hyperlink"}) foreach(var scenario in new[]{"nulls","null-end","different","reverse","whole","middle","empty","edges","nested","cross","link","block-edges","empty-doc"})
  {
   Run run=new("abcd"), tail=new("efgh"); Span inner=new Bold(run); Paragraph p=new();p.Inlines.Add(inner);p.Inlines.Add(tail); FlowDocument d=new(p);var p2=new Paragraph(new Run("ijkl"));d.Blocks.Add(p2);
   TextPointer? a=run.ContentStart,b=run.ContentEnd;
   switch(scenario){case "nulls":a=b=null;break;case "null-end":b=null;break;case "different":b=new FlowDocument(new Paragraph(new Run("x"))).ContentEnd;break;case "reverse":a=run.ContentEnd;b=run.ContentStart;break;case "middle":a=run.ContentStart.GetPositionAtOffset(1);b=run.ContentStart.GetPositionAtOffset(3);break;case "empty":a=b=run.ContentStart.GetPositionAtOffset(2);break;case "edges":a=inner.ElementStart;b=inner.ElementEnd;break;case "nested":a=run.ContentStart.GetPositionAtOffset(1);b=tail.ContentStart.GetPositionAtOffset(2);break;case "cross":b=p2.ContentEnd;break;case "link":break;case "block-edges":a=d.ContentStart;b=d.ContentEnd;break;case "empty-doc":d=new();a=d.ContentStart;b=d.ContentEnd;break;}
   if(scenario=="link"){p.Inlines.Clear();inner.Inlines.Clear();var l=new Hyperlink(run);p.Inlines.Add(l);a=run.ContentStart;b=run.ContentEnd;}
   try{var s=Make(type,a!,b!);Console.WriteLine($"{type}/{scenario}:success:{Tree(d)}:new={Tree(s)}");}catch(Exception ex){Console.WriteLine($"{type}/{scenario}:error:{ex.GetType().Name}:{(ex as ArgumentException)?.ParamName}:{ex.Message.Replace(Environment.NewLine," ")}:{Tree(d)}");}
  }
 }
 private static Span Make(string type,TextPointer a,TextPointer b)=>type switch{"Bold"=>new Bold(a,b),"Italic"=>new Italic(a,b),"Underline"=>new Underline(a,b),"Hyperlink"=>new Hyperlink(a,b),_=>new Span(a,b)};
 private static string Tree(object e)=>e switch {FlowDocument d=>"D["+string.Join(",",d.Blocks.Cast<Block>().Select(Tree))+"]",Paragraph p=>"P["+string.Join(",",p.Inlines.Cast<Inline>().Select(Tree))+"]",Run r=>"R("+r.Text+")",Span s=>s.GetType().Name+"["+string.Join(",",s.Inlines.Cast<Inline>().Select(Tree))+"]",_=>e.GetType().Name};
}
