using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
class Program {
static readonly DependencyProperty P=DependencyProperty.RegisterAttached("Probe",typeof(int),typeof(Program),new FrameworkPropertyMetadata(0,FrameworkPropertyMetadataOptions.Inherits,null,Coerce));
static bool fail; static readonly List<string> log=[];
static object Coerce(DependencyObject owner,object value) { log.Add(owner.GetType().Name+":"+value); if(fail && owner is Span) throw new InvalidOperationException("span-coerce"); return value; }
[STAThread] static void Main() {
var run=new Run("x");var span=new Span(run);var owner=new ContentControl(); owner.SetValue(P,1);owner.Content=span; _=span.GetValue(P);_=run.GetValue(P);log.Clear();fail=true;try{owner.SetValue(P,2);}catch(Exception e){log.Add("throw:"+e.Message);}Console.WriteLine("coerce: "+string.Join(",",log));Console.WriteLine($"values={owner.GetValue(P)}/{span.GetValue(P)}/{run.GetValue(P)}");
var r=new Run("x");var s=new Span(r);var o=new ContentControl{DataContext="first",Content=s};var changes=new List<string>();r.DataContextChanged+=(_,e)=>changes.Add($"{e.OldValue}>{e.NewValue}");s.DataContextChanged+=(_,_)=>s.FontSize=40;o.DataContext="next";Console.WriteLine("unrelated: "+string.Join(",",changes));
var fr=new Run("x");var fs=new Span(fr);var fo=new TextBlock{FontSize=24};fo.Inlines.Add(fs);fs.DataContext="span";fr.DataContext="run";var values=new List<double>{fr.FontSize};fo.FontSize=30;values.Add(fr.FontSize);fr.FontSize=40;fo.FontSize=50;values.Add(fr.FontSize);fr.ClearValue(TextElement.FontSizeProperty);values.Add(fr.FontSize);fo.Inlines.Remove(fs);values.Add(fr.FontSize);Console.WriteLine("format: "+string.Join(",",values));
}}
