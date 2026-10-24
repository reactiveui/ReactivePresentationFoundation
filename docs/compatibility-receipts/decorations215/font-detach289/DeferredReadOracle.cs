using System.Windows;
using System.Windows.Documents;
foreach(var observer in new[]{"none","getter","getvalue","local","enumerator","source"}){
 WatchRun source=new(){Text="abcd"};Paragraph p=new(source){FontSize=40};FlowDocument doc=new(p);WatchRun? child=null;
 WatchRun.Record=r=>{if(!ReferenceEquals(source,r)){child=r;throw new InvalidOperationException("first");}};
 try{_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);}catch(InvalidOperationException){}
 WatchRun.Record=null;
 object? before=null;
 switch(observer){case "getter":before=source.Text;break;case "getvalue":before=source.GetValue(Run.TextProperty);break;case "local":before=source.ReadLocalValue(Run.TextProperty);break;case "enumerator":var e=source.GetLocalValueEnumerator();while(e.MoveNext())if(e.Current.Property==Run.TextProperty)before=e.Current.Value;break;case "source":var v=DependencyPropertyHelper.GetValueSource(source,Run.TextProperty);before=$"{v.BaseValueSource}/{v.IsExpression}/{v.IsCoerced}/{v.IsAnimated}/{v.IsCurrent}";break;}
 child!.ContentStart.InsertTextInRun("!");
 object localBefore=source.ReadLocalValue(Run.TextProperty); object? enumBefore=null; var en=source.GetLocalValueEnumerator();while(en.MoveNext())if(en.Current.Property==Run.TextProperty)enumBefore=en.Current.Value; var effective=source.Text; Console.WriteLine($"{observer}/before={before}/localBefore={localBefore}/enumBefore={enumBefore}/effective={effective}/localAfter={source.ReadLocalValue(Run.TextProperty)}/physical={new TextRange(doc.ContentStart,doc.ContentEnd).Text.Replace("\r","R").Replace("\n","N")}");
}
class WatchRun:Run{public static Action<WatchRun>? Record;static WatchRun(){FontSizeProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(12d,FrameworkPropertyMetadataOptions.Inherits,(d,e)=>Record?.Invoke((WatchRun)d)));}}
