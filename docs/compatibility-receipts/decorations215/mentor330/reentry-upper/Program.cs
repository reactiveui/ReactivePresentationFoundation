using System.Windows; using System.Windows.Controls; using System.Windows.Documents;
class ProbeRun:Run { public static readonly List<string> Log=[]; public static bool Constrain; static ProbeRun(){DataContextProperty.OverrideMetadata(typeof(ProbeRun),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.Inherits,null,Coerce));}static object Coerce(DependencyObject d,object v){Log.Add("coerce:"+v);return Constrain&&Equals(v,"next")?"constrained":v;} }
class Program { [STAThread] static void Main() {
foreach(var mode in new[]{"identity","local","style","current","constrained"}) {
ProbeRun.Constrain=mode=="constrained";var r=new ProbeRun();var s=new Span(r);var o=new ContentControl{DataContext="first",Content=s};ProbeRun.Log.Clear();
r.DataContextChanged+=(_,e)=>ProbeRun.Log.Add($"run:{e.OldValue}>{e.NewValue}:getter={r.DataContext}");s.DataContextChanged+=(_,e)=>{ProbeRun.Log.Add($"span:{e.OldValue}>{e.NewValue}");if(!Equals(e.NewValue,"next"))return; if(mode=="local")r.DataContext="local";if(mode=="style"){var style=new Style(typeof(ProbeRun));style.Setters.Add(new Setter(FrameworkContentElement.DataContextProperty,"style"));r.Style=style;}if(mode=="current")r.SetCurrentValue(FrameworkContentElement.DataContextProperty,"current");o.DataContext="winner";};
o.DataContext="next";Console.WriteLine(mode+":"+string.Join(",",ProbeRun.Log));Console.WriteLine($"values={o.DataContext}/{s.DataContext}/{r.DataContext}");
}
}}
