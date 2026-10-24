using System.Windows;
using System.Windows.Documents;
static string Safe(Func<string> f){try{return f();}catch(Exception e){return "ERR:"+e.GetType().Name;}}
Run ordinary=new("ordinary");Console.WriteLine("ordinary "+Safe(()=>$"parent={ordinary.ContentStart.Parent?.GetType().Name} para={ordinary.ContentStart.Paragraph?.GetType().Name??"null"} text={new TextRange(ordinary.ContentStart,ordinary.ContentEnd).Text} symbols={ordinary.ElementStart.GetOffsetToPosition(ordinary.ElementEnd)}"));
WatchedRun source=new(){Text="abcd"}; Paragraph para=new(source){FontSize=40};FlowDocument doc=new(para);TextPointer retained=source.ContentStart;int n=0;
WatchedRun.Record=(r,e)=>{
 Console.WriteLine($"#{++n} original={ReferenceEquals(r,source)} {e.OldValue}->{e.NewValue} parent={r.Parent?.GetType().Name??"null"} members={Safe(()=>string.Join(",",para.Inlines.Cast<Inline>().Select(x=>$"{(ReferenceEquals(x,source)?"S":"C")}:{x.GetType().Name}")))} doc={new TextRange(doc.ContentStart,doc.ContentEnd).Text.Replace("\r","R").Replace("\n","N")}");
 Console.WriteLine(" fresh="+Safe(()=>$"parent:{r.ContentStart.Parent?.GetType().Name},para:{r.ContentStart.Paragraph?.GetType().Name??"null"},same:{r.ContentStart.IsInSameDocument(doc.ContentStart)},text:{new TextRange(r.ContentStart,r.ContentEnd).Text},range:{r.ElementStart.GetOffsetToPosition(r.ElementEnd)},root:{r.ContentStart.DocumentStart.Parent?.GetType().Name??"null"}"));
 Console.WriteLine(" retained="+Safe(()=>$"parent:{retained.Parent?.GetType().Name},para:{retained.Paragraph?.GetType().Name??"null"},same:{retained.IsInSameDocument(doc.ContentStart)},tofresh:{retained.IsInSameDocument(r.ContentStart)}"));
 if(args.Length>0 && n==int.Parse(args[0]))throw new InvalidOperationException("stop"+n);
};
try{_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);}catch(Exception e){Console.WriteLine("caught:"+e.Message);} Console.WriteLine("FINAL sourceParent="+(source.Parent?.GetType().Name??"null")+" sourceText="+source.Text+" font="+source.FontSize+" doc="+new TextRange(doc.ContentStart,doc.ContentEnd).Text.Replace("\r","R").Replace("\n","N"));
class WatchedRun:Run{public static Action<WatchedRun,DependencyPropertyChangedEventArgs>? Record;static WatchedRun(){FontSizeProperty.OverrideMetadata(typeof(WatchedRun),new FrameworkPropertyMetadata(12d,FrameworkPropertyMetadataOptions.Inherits,(d,e)=>Record?.Invoke((WatchedRun)d,e)));}}
