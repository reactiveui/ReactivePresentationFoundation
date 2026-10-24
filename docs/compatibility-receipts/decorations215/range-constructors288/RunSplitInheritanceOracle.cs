using System.Windows;
using System.Windows.Documents;
WatchedRun source=new(){Text="abcd"};Paragraph paragraph=new(source){FontSize=40};FlowDocument document=new(paragraph);
WatchedRun.Record=(kind,r,e)=>Console.WriteLine($"{kind}/original={ReferenceEquals(source,r)}/old={e.OldValue}/new={e.NewValue}/parent={r.Parent?.GetType().Name??"null"}/text={r.Text}/font={r.FontSize}");
_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);
class WatchedRun:Run{
public static Action<string,WatchedRun,DependencyPropertyChangedEventArgs>? Record;
static WatchedRun(){
 TextProperty.OverrideMetadata(typeof(WatchedRun),new FrameworkPropertyMetadata(string.Empty,(d,e)=>Record?.Invoke("text",(WatchedRun)d,e)));
 FontSizeProperty.OverrideMetadata(typeof(WatchedRun),new FrameworkPropertyMetadata(FontSizeProperty.GetMetadata(typeof(Run)).DefaultValue,FrameworkPropertyMetadataOptions.Inherits,(d,e)=>Record?.Invoke("font",(WatchedRun)d,e)));
}}
