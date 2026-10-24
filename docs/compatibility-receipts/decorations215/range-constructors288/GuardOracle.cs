using System.Windows;
using System.Windows.Documents;
using System.Reflection;
internal static class Program
{
 [STAThread] private static void Main()
 {
  foreach(var t in new[]{typeof(Span),typeof(Bold),typeof(Italic),typeof(Underline),typeof(Hyperlink)})
  {
   var c=t.GetConstructor(new[]{typeof(TextPointer),typeof(TextPointer)})!;var n=new NullabilityInfoContext();Console.WriteLine($"metadata/{t.Name}:base={t.BaseType!.Name}:public={c.IsPublic}:static={c.IsStatic}:params={string.Join(",",c.GetParameters().Select(p=>$"{p.Name}/{p.ParameterType.Name}/{n.Create(p).ReadState}/{p.GetCustomAttributesData().Count}"))}:attrs={c.GetCustomAttributesData().Count}");
   foreach(var scenario in new[]{"null-start","link-interior","link-cross","empty-cross"})
   {
    var r=new Run("abcd");var h=new Hyperlink(r);var p=new Paragraph(h);var q=new Paragraph(new Run("tail"));var d=new FlowDocument(p);d.Blocks.Add(q);TextPointer? a=r.ContentStart.GetPositionAtOffset(1),b=r.ContentStart.GetPositionAtOffset(3);
    if(scenario=="null-start")a=null;if(scenario=="link-cross")b=q.ContentEnd;if(scenario=="empty-cross"){p.Inlines.Clear();q.Inlines.Clear();a=p.ContentStart;b=q.ContentEnd;}
    try{_=Make(t.Name,a!,b!);Console.WriteLine($"guard/{t.Name}/{scenario}:success");}catch(Exception ex){Console.WriteLine($"guard/{t.Name}/{scenario}:{ex.GetType().Name}:{(ex as ArgumentException)?.ParamName}:{ex.Message.Replace(Environment.NewLine," ")}:P={p.Inlines.Count}:Q={q.Inlines.Count}");}
   }
  }
 }
 private static Span Make(string type,TextPointer a,TextPointer b)=>type switch{"Bold"=>new Bold(a,b),"Italic"=>new Italic(a,b),"Underline"=>new Underline(a,b),"Hyperlink"=>new Hyperlink(a,b),_=>new Span(a,b)};
}
