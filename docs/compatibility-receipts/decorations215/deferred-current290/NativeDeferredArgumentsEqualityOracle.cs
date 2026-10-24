using System.Windows;
using System.Windows.Documents;
WatchRun source=new(){Text="abcd"};Paragraph paragraph=new(source){FontSize=40};FlowDocument document=new(paragraph);source.FontSize=24;
DependencyPropertyChangedEventArgs retained=default;WatchRun.Record=(r,e)=>{if(ReferenceEquals(source,r))retained=e;};
_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);WatchRun.Record=null;
var copy=retained;var old=retained.OldValue;var value=retained.NewValue;var snapshot=new DependencyPropertyChangedEventArgs(retained.Property,old,value);
Console.WriteLine($"before/old={old}/new={value}/copy={retained.Equals(copy)}/snapshot={retained.Equals(snapshot)}/same-values={ReferenceEquals(old,value)}");
source.Text="XYZ";
Console.WriteLine($"after/old={retained.OldValue}/new={retained.NewValue}/copy={retained.Equals(copy)}/snapshot={retained.Equals(snapshot)}/snapshot-old={snapshot.OldValue}/snapshot-new={snapshot.NewValue}");
class WatchRun:Run{public static Action<WatchRun,DependencyPropertyChangedEventArgs>? Record;static WatchRun(){TextProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(string.Empty,(d,e)=>Record?.Invoke((WatchRun)d,e)));}}
