using System.Windows;
using System.Windows.Documents;
internal static class Program
{
 [STAThread] private static void Main()
 {
  foreach(var firstThrows in new[]{false,true})foreach(var secondThrows in new[]{false,true})
  {
   var first=new ObservedRun{Text="ab"};var second=new ObservedRun{Text="cd"};var p=new Paragraph(first);p.Inlines.Add(second);var d=new FlowDocument(p);_=first.FontWeight;_=second.FontWeight;var left=first.ContentStart.GetPositionAtOffset(1)!;var right=second.ContentStart.GetPositionAtOffset(1)!;List<string> calls=new();
   string State()=>$"tree={Tree(d)}:parents={first.Parent?.GetType().Name}/{second.Parent?.GetType().Name}:L={left.GetTextInRun(LogicalDirection.Forward)}:R={right.GetTextInRun(LogicalDirection.Forward)}";
   first.Callback=()=>{calls.Add("first");Console.WriteLine($"{firstThrows}/{secondThrows}:first:{State()}");if(firstThrows)throw new InvalidOperationException("first");};
   second.Callback=()=>{calls.Add("second");Console.WriteLine($"{firstThrows}/{secondThrows}:second:{State()}");if(secondThrows)throw new InvalidOperationException("second");};
   try{_=new Bold(first.ElementStart,second.ElementEnd);Console.WriteLine($"{firstThrows}/{secondThrows}:success");}catch(Exception ex){Console.WriteLine($"{firstThrows}/{secondThrows}:error:{ex.GetType().Name}:{ex.Message}");}
   first.Callback=second.Callback=null;Console.WriteLine($"{firstThrows}/{secondThrows}:after:{State()}:calls={string.Join(",",calls)}:weights={first.FontWeight}/{second.FontWeight}");right.InsertTextInRun("!");Console.WriteLine($"{firstThrows}/{secondThrows}:edit:{Tree(d)}");
  }
 }
 private static string Tree(object e)=>e switch {FlowDocument d=>"D["+string.Join(",",d.Blocks.Cast<Block>().Select(Tree))+"]",Paragraph p=>"P["+string.Join(",",p.Inlines.Cast<Inline>().Select(Tree))+"]",Run r=>"R("+r.Text+")",Span s=>s.GetType().Name+"["+string.Join(",",s.Inlines.Cast<Inline>().Select(Tree))+"]",_=>e.GetType().Name};
 private sealed class ObservedRun:Run{public Action? Callback{get;set;}protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e){base.OnPropertyChanged(e);if(e.Property==FontWeightProperty)Callback?.Invoke();}}
}
