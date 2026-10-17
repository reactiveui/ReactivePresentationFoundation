using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var output=new List<object>();
foreach(var name in new[]{"order","empty-list","empty-dictionary","visibility","explicit-visibility","readonly","writable-content","object-value","services","serializer","default-null","shared3","nested-cycle","dictionary-scalar","type-member"}) {
 Events.Log.Clear();
 object root=name switch {"order"=>new Order(),"empty-list"=>new List<string>(),"empty-dictionary"=>new Dictionary<string,string>(),"visibility" or "explicit-visibility"=>new Visibility(),"readonly"=>new ReadOnlyHost(),"writable-content"=>new WritableContent(),"object-value"=>new ObjectValue(),"services"=>new ServiceValue(),"serializer"=>new Serialized(),"default-null"=>new DefaultNull(),"shared3"=>Shared(),"nested-cycle"=>Cycle(),"dictionary-scalar"=>new Dictionary<string,int>{{"one",1}},_=>new TypeMember()};
 var rows=new List<object>();
 try {using var reader=new XamlObjectReader(root,new XamlObjectReaderSettings{RequireExplicitContentVisibility=name=="explicit-visibility"});rows.Add(new{phase="ctor",events=Events.Log.ToArray()});while(reader.Read())rows.Add(new{node=reader.NodeType.ToString(),type=reader.Type?.Name,member=reader.Member?.Name,ns=reader.Namespace?.Namespace,prefix=reader.Namespace?.Prefix,value=reader.Value,instance=reader.Instance?.GetType().FullName});}
 catch(Exception e){rows.Add(new{error=DiagnosticV91(e),events=Events.Log.ToArray()});}
 output.Add(new{name,rows,events=Events.Log.ToArray()});
}
Console.WriteLine(JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));
static object DiagnosticV91(Exception e)=>new{type=e.GetType().FullName,e.Message,param=(e as ArgumentException)?.ParamName,e.HResult,inner=e.InnerException is null?null:DiagnosticV91(e.InnerException),raw=e.ToString()};
static Trio Shared(){var x=new Order();return new(){A=x,B=x,C=x};}
static Trio Cycle(){var x=new Trio();var y=new Trio{A=x};x.A=y;return x;}
public static class Events{public static List<string> Log {get;}=[];}
public class Order{public string Z {get;set;}="z";public string A {get;set;}="a";public object? N {get;set;}=null;public int X {get;set;}=2;public bool B {get;set;}=true;}
public class Visibility{public List<string> Automatic {get;}=["auto"];[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]public List<string> Explicit {get;}=["explicit"];public string Text {get;set;}="text";}
public class ReadOnlyHost{public string Text=>"text";public Order Object {get;}=new();}
public class WritableContent{[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]public List<string> Children{get;set;}=["x"];}
public class ObjectValue{public object Value{get;set;}=7;}
[TypeConverter(typeof(ServiceConverter))]public class ServiceValue{}
public class ServiceConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t){Inspect("CanTo",c);return t==typeof(string);}public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t){Inspect("CanFrom",c);return t==typeof(string);}public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Inspect("Convert",c);return "value";}static void Inspect(string phase,ITypeDescriptorContext? c){Events.Log.Add(phase+":context="+(c is not null)+":instance="+c?.Instance?.GetType().FullName+":property="+c?.PropertyDescriptor?.Name+":container="+(c?.Container is not null));if(c is null)return;foreach(var t in new[]{typeof(IXamlSchemaContextProvider),typeof(INamespacePrefixLookup),typeof(IXamlNamespaceResolver),typeof(IXamlTypeResolver),typeof(IXamlNameProvider),typeof(IValueSerializerContext),typeof(ITypeDescriptorContext),typeof(IProvideValueTarget),typeof(IRootObjectProvider)})Events.Log.Add(t.Name+":"+(c.GetService(t) is not null));}}
[ValueSerializer(typeof(SampleSerializer))]public class Serialized{public string Text {get;set;}="x";}
public class SampleSerializer:ValueSerializer{public override bool CanConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("CanSerialize");return true;}public override string ConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("Serialize");return "serialized";}}
public class DefaultNull{[DefaultValue(null)]public string? Null {get;set;}public int Zero{get;set;}public bool False{get;set;}}
public class Trio{public object? A {get;set;}public object? B {get;set;}public object? C {get;set;}}
public class TypeMember{public Type Value {get;set;}=typeof(Order);}
