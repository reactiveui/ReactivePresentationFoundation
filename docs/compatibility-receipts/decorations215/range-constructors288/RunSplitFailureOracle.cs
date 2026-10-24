using System.Windows;
using System.Windows.Documents;
foreach(var trigger in new[]{"bcd","d"})
{
 WatchedRun source=new(){Text="abcd"};Paragraph paragraph=new(source);FlowDocument document=new(paragraph);WatchedRun? caught=null;
 WatchedRun.Record=(r,e)=>{if(!ReferenceEquals(source,r)&&e.NewValue as string==trigger){caught=r;throw new InvalidOperationException("marker");}};
 try{_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);}catch(Exception e){Console.WriteLine($"{trigger}/error={e.GetType().Name}:{e.Message}");}
 WatchedRun.Record=null;
 Console.WriteLine($"{trigger}/source={source.Text}/sourceForward={source.ContentStart.GetTextInRun(LogicalDirection.Forward)}/tree={Tree(paragraph)}/caught={caught?.Text}/parent={caught?.Parent?.GetType().Name}/docEnd={document.ContentStart.GetOffsetToPosition(document.ContentEnd)}");
 if(caught is not null){var pointer=caught.ContentStart;Console.WriteLine($"{trigger}/offset={source.ContentStart.GetOffsetToPosition(pointer)}/width={pointer.GetOffsetToPosition(caught.ContentEnd)}/range={new TextRange(document.ContentStart,document.ContentEnd).Text.Replace("\r","\\r").Replace("\n","\\n")}");pointer.InsertTextInRun("!");Console.WriteLine($"{trigger}/afteredit/source={source.Text}/caught={caught.Text}/tree={Tree(paragraph)}/range={new TextRange(document.ContentStart,document.ContentEnd).Text.Replace("\r","\\r").Replace("\n","\\n")}");}
}
static string Tree(Paragraph p)=>string.Join(",",p.Inlines.Cast<Inline>().Select(TreeInline));
static string TreeInline(Inline i)=>i is Run r?$"{r.GetType().Name}({r.Text})":i is Span s?$"{s.GetType().Name}[{string.Join(",",s.Inlines.Cast<Inline>().Select(TreeInline))}]":i.GetType().Name;
class WatchedRun:Run{public static Action<WatchedRun,DependencyPropertyChangedEventArgs>? Record;static WatchedRun(){TextProperty.OverrideMetadata(typeof(WatchedRun),new FrameworkPropertyMetadata(string.Empty,(d,e)=>Record?.Invoke((WatchedRun)d,e)));}}
