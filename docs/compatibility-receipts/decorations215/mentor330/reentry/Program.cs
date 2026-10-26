using System.Windows; using System.Windows.Controls; using System.Windows.Documents;
class Program { [STAThread] static void Main() {
foreach(var nestedLocal in new[]{false,true}) {
var r=new Run("x");var s=new Span(r);var o=new ContentControl{DataContext="first",Content=s};var log=new List<string>();
r.DataContextChanged+=(_,e)=>log.Add($"run:{e.OldValue}>{e.NewValue}");
s.DataContextChanged+=(_,e)=>{log.Add($"span:{e.OldValue}>{e.NewValue}");if(Equals(e.NewValue,"next")){if(nestedLocal)s.DataContext="winner";else o.DataContext="winner";}};
o.DataContext="next";Console.WriteLine($"local={nestedLocal}: {string.Join(",",log)};values={o.DataContext}/{s.DataContext}/{r.DataContext}");
}
}}
