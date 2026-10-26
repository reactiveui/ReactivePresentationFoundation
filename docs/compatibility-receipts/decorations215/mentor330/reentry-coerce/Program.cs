using System.Windows; using System.Windows.Controls; using System.Windows.Documents;
class ProbeRun:Run { public static readonly List<string> Log=[]; static ProbeRun(){DataContextProperty.OverrideMetadata(typeof(ProbeRun),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.Inherits,null,Coerce));}static object Coerce(DependencyObject d,object v){Log.Add("coerce:"+v);return v;} }
class Program { [STAThread] static void Main() {
var r=new ProbeRun();var s=new Span(r);var o=new ContentControl{DataContext="first",Content=s};ProbeRun.Log.Clear();
r.DataContextChanged+=(_,e)=>ProbeRun.Log.Add($"run:{e.OldValue}>{e.NewValue}:getter={r.DataContext}");s.DataContextChanged+=(_,e)=>{ProbeRun.Log.Add($"span:{e.OldValue}>{e.NewValue}");if(Equals(e.NewValue,"next"))o.DataContext="winner";};
o.DataContext="next";Console.WriteLine(string.Join(",",ProbeRun.Log));Console.WriteLine($"values={o.DataContext}/{s.DataContext}/{r.DataContext}");
}}
