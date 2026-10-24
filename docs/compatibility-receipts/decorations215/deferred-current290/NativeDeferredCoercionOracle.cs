using System.Windows;
using System.Windows.Documents;
foreach(var mode in new[]{"trace","read","replace"}){
 WatchRun source=new(){Text="abcd"};Paragraph p=new(source){FontSize=40};FlowDocument doc=new(p);
 WatchRun.Record=r=>{if(!ReferenceEquals(source,r))throw new InvalidOperationException("first");};
 try{_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);}catch(InvalidOperationException){}
 WatchRun.Record=null;int calls=0;
 source.Callback=value=>{calls++;Console.WriteLine($"{mode}/coerce/{value}");if(mode=="read")Console.WriteLine($"{mode}/nested-read/{source.GetValue(Run.TextProperty)}");if(mode=="replace"&&calls==1)source.SetCurrentValue(Run.TextProperty,"winner");return value;};
 Console.WriteLine($"{mode}/before/{calls}");Console.WriteLine($"{mode}/effective/{source.Text}/calls={calls}");source.Callback=null;source.Callback=value=>{Console.WriteLine($"{mode}/explicit-coerce/{value}");return value;};source.CoerceValue(Run.TextProperty);source.Callback=null;
}
class WatchRun:Run{public static Action<WatchRun>? Record;public Func<object,object>? Callback;static WatchRun(){FontSizeProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(12d,FrameworkPropertyMetadataOptions.Inherits,(d,e)=>Record?.Invoke((WatchRun)d)));TextProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(null,null,(d,v)=>((WatchRun)d).Callback?.Invoke(v)??v));}}
