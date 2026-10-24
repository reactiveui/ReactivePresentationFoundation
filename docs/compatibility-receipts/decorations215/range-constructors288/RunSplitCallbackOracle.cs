using System.Windows;
using System.Windows.Documents;
WatchedRun source=new(){Text="abcd"};Paragraph paragraph=new(source);FlowDocument document=new(paragraph);
WatchedRun.Record=(r,e)=>{
 Console.WriteLine($"callback/original={ReferenceEquals(source,r)}/old={e.OldValue}/new={e.NewValue}/parent={r.Parent?.GetType().Name ?? "null"}/source={source.Text}/tree={Tree(paragraph)}");
 if(ReferenceEquals(source,r))return;
 if(r.Parent is not Run parent)return;
 var next=parent.ContentStart.GetNextContextPosition(LogicalDirection.Forward)!;
 Console.WriteLine($"pointers/selfContentParent={ReferenceEquals(r,r.ContentStart.Parent)}/paragraph={ReferenceEquals(paragraph,r.ContentStart.Paragraph)}/rootDoc={ReferenceEquals(document,r.ContentStart.DocumentStart.Parent)}/parentToClone={parent.ContentStart.GetOffsetToPosition(r.ContentStart)}/parentWidth={parent.ContentStart.GetOffsetToPosition(parent.ContentEnd)}/cloneWidth={r.ContentStart.GetOffsetToPosition(r.ContentEnd)}/range={new TextRange(r.ContentStart,r.ContentEnd).Text}/parentRange={new TextRange(parent.ContentStart,parent.ContentEnd).Text}/parentForward={parent.ContentStart.GetTextInRun(LogicalDirection.Forward)}/parentBackward={parent.ContentEnd.GetTextInRun(LogicalDirection.Backward)}");
 Console.WriteLine($"next/offset={parent.ContentStart.GetOffsetToPosition(next)}/parent={next.Parent.GetType().Name}/forward={next.GetPointerContext(LogicalDirection.Forward)}/backward={next.GetPointerContext(LogicalDirection.Backward)}/cloneStartOffset={document.ContentStart.GetOffsetToPosition(r.ElementStart)}/docEndOffset={document.ContentStart.GetOffsetToPosition(document.ContentEnd)}");
};
_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);Console.WriteLine("final/"+Tree(paragraph));
static string Tree(Paragraph p)=>string.Join(",",p.Inlines.Cast<Inline>().Select(TreeInline));
static string TreeInline(Inline i)=>i is Run r?$"{r.GetType().Name}({r.Text})":i is Span s?$"{s.GetType().Name}[{string.Join(",",s.Inlines.Cast<Inline>().Select(TreeInline))}]":i.GetType().Name;
class WatchedRun:Run{public static Action<WatchedRun,DependencyPropertyChangedEventArgs>? Record;static WatchedRun(){TextProperty.OverrideMetadata(typeof(WatchedRun),new FrameworkPropertyMetadata(string.Empty,(d,e)=>Record?.Invoke((WatchedRun)d,e)));}}
