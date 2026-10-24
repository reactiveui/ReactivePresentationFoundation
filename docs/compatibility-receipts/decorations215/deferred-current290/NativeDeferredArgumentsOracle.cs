using System.Windows;
using System.Windows.Documents;
foreach(var mode in new[]{"callback","after","after-set","copy-after"}){
 WatchRun source=new(){Text="abcd"};Paragraph paragraph=new(source){FontSize=40};FlowDocument document=new(paragraph);source.FontSize=24;
 List<(WatchRun Owner,DependencyPropertyChangedEventArgs Args)> changes=[];
 WatchRun.Record=(r,e)=>{changes.Add((r,e));if(mode=="callback")Console.WriteLine($"callback/original={ReferenceEquals(r,source)}/old={e.OldValue}/new={e.NewValue}");};
 _=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);WatchRun.Record=null;
 if(mode=="after-set")source.Text="XYZ";
 foreach(var (r,e) in changes){var copy=e;Console.WriteLine($"{mode}/original={ReferenceEquals(r,source)}/old={e.OldValue}/new={e.NewValue}/copy-old={copy.OldValue}/copy-new={copy.NewValue}");}
}
class WatchRun:Run{public static Action<WatchRun,DependencyPropertyChangedEventArgs>? Record;static WatchRun(){TextProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(string.Empty,(d,e)=>Record?.Invoke((WatchRun)d,e)));}}
