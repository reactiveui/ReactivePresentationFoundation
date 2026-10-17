using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var output=new List<object>();
foreach(var name in new[]{"empty-readonly","null-readonly","readonly-scalar","writeonly-event","getter-private","setter-private","internal-root","internal-local","protected-root","protected-allowed","name-shared","name-cycle","name-empty","depends","should-true-default","should-throw","enum-throw","enum-current-throw","enum-dispose-throw","method-dictionary","keys-complex","converter-nofrom","converter-value-serializer","service-actions","attached-store","null-content","null-writable-content","array-int","array-empty","same-strings","same-value","multiple-shared","type-list","scalar-uri","scalar-guid","scalar-timespan","scalar-decimal"}){
 Events.Log.Clear();var settings=new XamlObjectReaderSettings();
 object? root=name switch{"empty-readonly"=>new ReadonlyCollection([]),"null-readonly"=>new ReadonlyCollection(null),"readonly-scalar"=>new ReadonlyScalar(),"writeonly-event"=>new WriteOnly(),"getter-private"=>new PrivateGet(),"setter-private"=>new PrivateSet(),"internal-root" or "internal-local"=>new InternalRoot(),"protected-root" or "protected-allowed"=>new ProtectedRoot(),"name-shared"=>NamedShared("known"),"name-empty"=>NamedShared(""),"name-cycle"=>NamedCycle(),"depends"=>new Dependencies(),"should-true-default"=>new DefaultTrue(),"should-throw"=>new ShouldThrow(),"enum-throw"=>new MethodCollection("move"),"enum-current-throw"=>new MethodCollection("current"),"enum-dispose-throw"=>new MethodCollection("dispose"),"method-dictionary"=>new MethodDictionary(),"keys-complex"=>new Dictionary<KeyObject,string>{{new KeyObject(),"value"}},"converter-nofrom"=>new NoFrom(),"converter-value-serializer"=>new Serialized(),"service-actions"=>new ServiceValue(),"attached-store"=>new AttachedStore(),"null-content"=>new ContentHost(),"null-writable-content"=>new WritableContent(),"array-int"=>new[]{1,2},"array-empty"=>Array.Empty<string>(),"same-strings"=>new Pair{A="same",B="same"},"same-value"=>ValueShared(),"multiple-shared"=>MultipleShared(),"type-list"=>typeof(List<string>),"scalar-uri"=>new Uri("https://example.org/"),"scalar-guid"=>Guid.Parse("00000000-0000-0000-0000-000000000001"),"scalar-timespan"=>TimeSpan.FromMinutes(2),_=>1.25m};
 if(name=="internal-local")settings.LocalAssembly=typeof(InternalRoot).Assembly;
 if(name=="protected-allowed")settings.AllowProtectedMembersOnRoot=true;
 var rows=new List<object>();
 try{using var r=new XamlObjectReader(root,settings);rows.Add(new{phase="ctor",events=Events.Log.ToArray()});for(int i=0;i<256;i++){bool b=r.Read();rows.Add(new{read=b,node=r.NodeType.ToString(),type=r.Type?.Name,member=r.Member?.Name,ns=r.Namespace?.Namespace,prefix=r.Namespace?.Prefix,value=r.Value,instance=r.Instance?.GetType().FullName});if(!b)break;}}
 catch(Exception e){rows.Add(new{error=DiagnosticV91(e)});}
 output.Add(new{name,rows,events=Events.Log.ToArray()});
}
Console.WriteLine(JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));
static object DiagnosticV91(Exception e)=>new{type=e.GetType().FullName,e.Message,param=(e as ArgumentException)?.ParamName,e.HResult,inner=e.InnerException is null?null:DiagnosticV91(e.InnerException),raw=e.ToString()};
static Pair NamedShared(string name){var child=new Named{Name=name};return new(){A=child,B=child};}
static Named NamedCycle(){var child=new Named{Name="known"};child.Child=child;return child;}
static Pair ValueShared(){object child=7;return new(){A=child,B=child};}
static Four MultipleShared(){var x=new KeyObject();var y=new KeyObject();return new(){A=x,B=y,C=x,D=y};}
public static class Events{public static List<string> Log{get;}=[];public static void Call(string name,Action action){try{action();Log.Add(name+":ok");}catch(Exception e){Log.Add(name+":"+e.GetType().FullName+":"+e.Message);}}}
public class ReadonlyCollection(List<string>? items){public List<string>? Items=>items;}
public class ReadonlyScalar{public string Text{get{Events.Log.Add("scalar-get");throw new Exception("must skip");}}}
public class WriteOnly{public string Text{set{}}public event EventHandler? Event {add{}remove{}}}
public class PrivateGet{public string Text{private get;set;}="x";}
public class PrivateSet{public string Text{get;private set;}="x";}
internal class InternalRoot{public string Text{get;set;}="internal";}
public class ProtectedRoot{protected string Text{get;set;}="protected";public string Visible{get;set;}="visible";}
[RuntimeNameProperty(nameof(Name))]public class Named{public string? Name{get;set;}public object? Child{get;set;}}
public class Pair{public object? A{get;set;}public object? B{get;set;}}
public class Four{public object? A{get;set;}public object? B{get;set;}public object? C{get;set;}public object? D{get;set;}}
public class KeyObject{public string Key{get;set;}="k";}
public class Dependencies{[DependsOn(nameof(Z))]public string A{get;set;}="a";public string Z{get;set;}="z";public string B{get;set;}="b";}
public class DefaultTrue{[DefaultValue(5)]public int Number{get;set;}=5;public bool ShouldSerializeNumber(){Events.Log.Add("ShouldTrue");return true;}}
public class ShouldThrow{public string Text{get;set;}="text";public bool ShouldSerializeText(){Events.Log.Add("ShouldThrow");throw new InvalidOperationException("should sentinel");}}
public class MethodCollection(string failure):IEnumerable{public void Add(string item){}public IEnumerator GetEnumerator(){Events.Log.Add("GetEnumerator");return new FailingEnumerator(failure);}}
public class FailingEnumerator(string failure):IEnumerator,IDisposable{int position=-1;public object Current{get{Events.Log.Add("Current");if(failure=="current")throw new InvalidOperationException("current sentinel");return "item";}}public bool MoveNext(){Events.Log.Add("MoveNext");if(failure=="move")throw new InvalidOperationException("move sentinel");return ++position==0;}public void Reset()=>throw new NotSupportedException();public void Dispose(){Events.Log.Add("Dispose");if(failure=="dispose")throw new InvalidOperationException("dispose sentinel");}}
public class MethodDictionary:IEnumerable<KeyValuePair<string,int>>{public void Add(string key,int value){}public IEnumerator<KeyValuePair<string,int>> GetEnumerator(){Events.Log.Add("DictionaryEnumerator");yield return new("key",3);}IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();}
[TypeConverter(typeof(NoFromConverter))]public class NoFrom{public string Text{get;set;}="record";}
public class NoFromConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t){Events.Log.Add("CanTo:"+t?.FullName);return t==typeof(string);}public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t){Events.Log.Add("CanFrom:"+t.FullName);return false;}public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Events.Log.Add("Convert");return "converted";}}
[TypeConverter(typeof(ServiceConverter)),ValueSerializer(typeof(SampleSerializer))]public class Serialized{}
public class SampleSerializer:ValueSerializer{public override bool CanConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("CanSerialize");return true;}public override string ConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("Serialize");return "serialized";}}
[TypeConverter(typeof(ServiceConverter))]public class ServiceValue{}
public class ServiceConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>t==typeof(string);public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t)=>t==typeof(string);public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Events.Log.Add("Convert:"+value?.GetType().Name);if(value is ServiceValue){Events.Call("Changing",()=>Events.Log.Add("ChangingReturn:"+c!.OnComponentChanging()));Events.Call("Changed",()=>c!.OnComponentChanged());var names=(IXamlNameProvider)c!.GetService(typeof(IXamlNameProvider))!;Events.Call("NameNull",()=>Events.Log.Add("NameNullReturn:"+names.GetName(null!)));Events.Call("NameSelf",()=>Events.Log.Add("NameSelfReturn:"+names.GetName(value)));Events.Call("NameOther",()=>Events.Log.Add("NameOtherReturn:"+names.GetName(new object())));}return "converted";}}
public class AttachedOwner{public static string GetText(object target)=>"unused";public static void SetText(object target,string value){}}
public class AttachedStore:IAttachedPropertyStore{public int PropertyCount{get{Events.Log.Add("Count");return 1;}}public void CopyPropertiesTo(KeyValuePair<AttachableMemberIdentifier,object>[] array,int index){Events.Log.Add("Copy");array[index]=new(new(typeof(AttachedOwner),"Text"),"attached");}public bool RemoveProperty(AttachableMemberIdentifier name)=>false;public void SetProperty(AttachableMemberIdentifier name,object value){}public bool TryGetProperty(AttachableMemberIdentifier name,out object? value){value=null;return false;}}
[ContentProperty(nameof(Child))]public class ContentHost{public object? Child{get;set;}}
public class WritableContent{[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]public List<string>? Items{get;set;}}
