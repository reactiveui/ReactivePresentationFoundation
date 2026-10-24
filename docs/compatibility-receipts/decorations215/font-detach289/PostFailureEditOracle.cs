using System.Windows;
using System.Windows.Documents;
foreach(var operation in new[]{"pointer","setter","setvalue","current","empty","setter-empty","current-empty","clear","delete"}){
 WatchRun source=new(){Text="abcd"};Paragraph p=new(source){FontSize=40};FlowDocument doc=new(p);WatchRun? child=null;
 WatchRun.Record=r=>{if(!ReferenceEquals(source,r)){child=r;throw new InvalidOperationException("first");}};
 try{_=new Bold(source.ContentStart.GetPositionAtOffset(1)!,source.ContentStart.GetPositionAtOffset(3)!);}catch(InvalidOperationException){}
 WatchRun.Record=null;
 if(operation.Contains('-')||operation is "clear" or "delete")child!.Text="XYZ";
 switch(operation){case "pointer":child!.ContentStart.InsertTextInRun("!");break;case "setter":child!.Text="XYZ";break;case "setvalue":child!.SetValue(Run.TextProperty,"XYZ");break;case "current":child!.SetCurrentValue(Run.TextProperty,"XYZ");break;case "empty":case "setter-empty":child!.Text="";break;case "current-empty":child!.SetCurrentValue(Run.TextProperty,"");break;case "clear":child!.ClearValue(Run.TextProperty);break;case "delete":child!.ContentStart.DeleteTextInRun(3);break;}
 Console.WriteLine($"{operation}/cache={child!.Text}/physical={new TextRange(child.ContentStart,child.ContentEnd).Text}/host={new TextRange(doc.ContentStart,doc.ContentEnd).Text.Replace("\r","R").Replace("\n","N")}/source={source.Text}");
}
class WatchRun:Run{public static Action<WatchRun>? Record;static WatchRun(){FontSizeProperty.OverrideMetadata(typeof(WatchRun),new FrameworkPropertyMetadata(12d,FrameworkPropertyMetadataOptions.Inherits,(d,e)=>Record?.Invoke((WatchRun)d)));}}
