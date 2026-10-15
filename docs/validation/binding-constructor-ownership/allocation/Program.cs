using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
var rows=new JsonArray();
foreach(var nested in new[]{false,true}){
 var leaf=new Source();var source=nested?new Source{Child=leaf}:leaf;var path=nested?"Child.Number":"Number";for(var i=0;i<1000;i++)Operate(source,path);
 var start=GC.GetAllocatedBytesForCurrentThread();for(var i=0;i<20000;i++)Operate(source,path);var bytes=GC.GetAllocatedBytesForCurrentThread()-start;
 rows.Add((JsonNode)new JsonObject{["path"]=path,["iterations"]=20000,["allocatedBytes"]=bytes,["bytesPerOperation"]=bytes/20000d,["rootSubscriptions"]=source.Subscribers,["leafSubscriptions"]=leaf.Subscribers,["rootAdds"]=source.Adds,["rootRemoves"]=source.Removes});
}
var pf=typeof(Control).Assembly.Location;Console.WriteLine(new JsonObject{["framework"]=pf,["frameworkSha256"]=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(pf))),["workloads"]=rows,["scope"]="Managed current-thread allocations for genuine successful public binding creation/value transfer/clear after1000warmups,20000operations each; no timing or WPF parity claim."}.ToJsonString(new(){WriteIndented=true}));
static void Operate(Source source,string path){var target=new Control();_ = BindingOperations.SetBinding(target,UIElement.OpacityProperty,new Binding(path){Source=source});if(target.Opacity!=0.5)throw new Exception("Transfer failed");BindingOperations.ClearBinding(target,UIElement.OpacityProperty);if(BindingOperations.GetBindingExpression(target,UIElement.OpacityProperty)is not null)throw new Exception("Not cleared");}
sealed class Source:INotifyPropertyChanged{private PropertyChangedEventHandler? _handlers;public Source? Child{get;init;}public double Number=>0.5;public int Adds{get;private set;}public int Removes{get;private set;}public int Subscribers=>_handlers?.GetInvocationList().Length??0;public event PropertyChangedEventHandler? PropertyChanged{add{_handlers+=value;Adds++;}remove{_handlers-=value;Removes++;}}}
