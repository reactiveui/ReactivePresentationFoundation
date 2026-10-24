using System.Windows;
using System.Windows.Documents;
internal static class Program
{
 [STAThread] private static void Main()
 {
  foreach(var type in new[]{"Span","Bold","Italic","Underline","Hyperlink"})foreach(var throwing in new[]{false,true})
  {
   var r=new ObservedRun{Text="abcd"};var p=new Paragraph(r);var d=new FlowDocument(p);_=r.Text;var a=r.ContentStart.GetPositionAtOffset(1)!;var b=r.ContentStart.GetPositionAtOffset(3)!;var calls=0;
   r.Callback=()=>{calls++;Console.WriteLine($"split/{type}/{throwing}:callback:{Tree(d)}:A={a.GetTextInRun(LogicalDirection.Forward)}:B={b.GetTextInRun(LogicalDirection.Forward)}");if(throwing)throw new InvalidOperationException("run");};
   try{_=Make(type,a,b);Console.WriteLine($"split/{type}/{throwing}:success");}catch(Exception ex){Console.WriteLine($"split/{type}/{throwing}:error:{ex.GetType().Name}:{ex.Message}");}
   r.Callback=null;Console.WriteLine($"split/{type}/{throwing}:after:{Tree(d)}:calls={calls}:A={a.GetTextInRun(LogicalDirection.Forward)}:B={b.GetTextInRun(LogicalDirection.Forward)}");b.InsertTextInRun("!");Console.WriteLine($"split/{type}/{throwing}:edit:{Tree(d)}");
  }
  foreach(var throwing in new[]{false,true})
  {
   var r=new ObservedRun{Text="abcd"};var p=new Paragraph(r);var d=new FlowDocument(p);_=r.FontWeight;var a=r.ElementStart;var b=r.ElementEnd;var calls=0;r.WatchWeight=true;
   r.Callback=()=>{calls++;Console.WriteLine($"wrap/Bold/{throwing}:callback:{Tree(d)}:parent={r.Parent!.GetType().Name}:weight={r.FontWeight}");if(throwing)throw new InvalidOperationException("weight");};
   try{_=new Bold(a,b);Console.WriteLine($"wrap/Bold/{throwing}:success");}catch(Exception ex){Console.WriteLine($"wrap/Bold/{throwing}:error:{ex.GetType().Name}:{ex.Message}");}
   r.Callback=null;Console.WriteLine($"wrap/Bold/{throwing}:after:{Tree(d)}:calls={calls}:weight={r.FontWeight}");
  }
 }
 private static Span Make(string type,TextPointer a,TextPointer b)=>type switch{"Bold"=>new Bold(a,b),"Italic"=>new Italic(a,b),"Underline"=>new Underline(a,b),"Hyperlink"=>new Hyperlink(a,b),_=>new Span(a,b)};
 private static string Tree(object e)=>e switch {FlowDocument d=>"D["+string.Join(",",d.Blocks.Cast<Block>().Select(Tree))+"]",Paragraph p=>"P["+string.Join(",",p.Inlines.Cast<Inline>().Select(Tree))+"]",Run r=>"R("+r.Text+")",Span s=>s.GetType().Name+"["+string.Join(",",s.Inlines.Cast<Inline>().Select(Tree))+"]",_=>e.GetType().Name};
 private sealed class ObservedRun:Run{public Action? Callback{get;set;}public bool WatchWeight{get;set;}protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){base.OnPropertyChanged(e);if(e.Property==(WatchWeight?FontWeightProperty:TextProperty))Callback?.Invoke();}}
}
