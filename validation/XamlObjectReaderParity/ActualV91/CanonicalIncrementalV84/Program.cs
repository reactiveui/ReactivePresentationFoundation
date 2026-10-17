using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var output=new List<object>();
foreach(var name in new[]{"readonly-empty","readonly-null","depends-cycle","markup-othernamespace","converter-canto-throw","converter-canfrom-throw","converter-markup-throw","descriptor-throw","descriptor-complete","descriptor-partial","services","custom-schema","default-false","default-true-nonmatching","dict-key-different","constructor-multiple","constructor-two-markup","protected-nested","strings-false-converter","strings-true-converter"}){
 Events.Log.Clear();object? root=name switch{"readonly-empty"=>new ReadonlyHost(),"readonly-null"=>ReadonlyNull(),"depends-cycle"=>new Dependencies(),"markup-othernamespace"=>new MarkupConverted(),"converter-canto-throw"=>new BadTo(),"converter-canfrom-throw"=>new BadFrom(),"converter-markup-throw"=>new BadMarkup(),"descriptor-throw"=>new BadDescriptor(1),"descriptor-complete"=>new CompleteDescriptor(1),"descriptor-partial"=>new PartialDescriptor(1),"services"=>new ServiceValue(),"custom-schema"=>new Poco(),"default-false"=>new DefaultFalse(),"default-true-nonmatching"=>new DefaultTrue(),"dict-key-different"=>new Dictionary<string,KeyAlias>{{"actual",new KeyAlias{Key="member"}}},"constructor-multiple"=>new ConstructorMultiple("text",4),"constructor-two-markup"=>new ConstructorMarkup("text",4),"protected-nested"=>new ProtectedHost(),_=>new OneWay()};
 var rows=new List<object>();
 try{using var r=name=="custom-schema"?new XamlObjectReader(root,new CustomContext()):new XamlObjectReader(root,new XamlObjectReaderSettings{AllowProtectedMembersOnRoot=name=="protected-nested",ValuesMustBeString=name=="strings-true-converter"});rows.Add(new{phase="ctor",events=Events.Log.ToArray()});for(int i=0;i<256;i++){bool b=r.Read();rows.Add(new{read=b,node=r.NodeType.ToString(),type=r.Type?.Name,member=r.Member is{}m?new{m.Name,m.IsDirective,declaring=m.DeclaringType?.Name}:null,ns=r.Namespace?.Namespace,prefix=r.Namespace?.Prefix,value=r.Value,instance=r.Instance?.GetType().FullName});if(!b)break;}}
 catch(Exception e){rows.Add(new{error=DiagnosticV91(e)});}
 output.Add(new{name,rows,events=Events.Log.ToArray()});
}
Console.WriteLine(JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));
static object DiagnosticV91(Exception e)=>new{type=e.GetType().FullName,e.Message,param=(e as ArgumentException)?.ParamName,e.HResult,inner=e.InnerException is null?null:DiagnosticV91(e.InnerException),raw=e.ToString()};
static ReadonlyHost ReadonlyNull(){var r=new ReadonlyHost();r.ClearInstance();return r;}
public static class Events{public static List<string> Log{get;}=[];public static void Call(string name,Action action){try{action();Log.Add(name+":ok");}catch(Exception e){Log.Add(name+":"+e.GetType().FullName+":"+e.Message);}}}
public class ReadonlyHost{private List<string>? _items=[];public List<string>? Items=>_items;public void ClearInstance()=>_items=null;}
public class Dependencies{[DependsOn(nameof(B))]public string A{get;set;}="a";[DependsOn(nameof(A))]public string B{get;set;}="b";}
[TypeConverter(typeof(MarkupConverter))]public class MarkupConverted{}
public class MarkupConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>t==typeof(MarkupExtension);public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t)=>new NullExtension();}
[TypeConverter(typeof(BadToConverter))]public class BadTo{}
public class BadToConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>throw new InvalidOperationException("canto sentinel");}
[TypeConverter(typeof(BadFromConverter))]public class BadFrom{}
public class BadFromConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>false;public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t)=>throw new InvalidOperationException("canfrom sentinel");}
[TypeConverter(typeof(BadMarkupConverter))]public class BadMarkup{}
public class BadMarkupConverter:MarkupConverter{public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t)=>throw new InvalidOperationException("markup sentinel");}
[TypeConverter(typeof(BadDescriptorConverter))]public class BadDescriptor(int n){public int N{get;}=n;}
public class BadDescriptorConverter:DescriptorConverter{public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t)=>throw new InvalidOperationException("descriptor sentinel");}
[TypeConverter(typeof(DescriptorConverter))]public class CompleteDescriptor(int n){[ConstructorArgument("n")]public int N{get;}=n;public string Extra{get;set;}="extra";}
[TypeConverter(typeof(DescriptorConverter))]public class PartialDescriptor(int n){[ConstructorArgument("n")]public int N{get;}=n;public string Extra{get;set;}="extra";}
public class DescriptorConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>t==typeof(InstanceDescriptor);public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t)=>new InstanceDescriptor(value!.GetType().GetConstructor([typeof(int)])!,new object[]{1},value is not PartialDescriptor);}
[TypeConverter(typeof(ServiceConverter))]public class ServiceValue{public string Text{get;set;}="x";}
public class ServiceConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>t==typeof(string);public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t)=>t==typeof(string);public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){var services=(IValueSerializerContext)c!;Events.Call("serializer-type",()=>Events.Log.Add("serializerType:"+services.GetValueSerializerFor(typeof(string))?.GetType().FullName));Events.Call("serializer-property",()=>Events.Log.Add("serializerProperty:"+services.GetValueSerializerFor(TypeDescriptor.GetProperties(value!)["Text"]!)?.GetType().FullName));Events.Call("prefix",()=>Events.Log.Add("prefix:"+((INamespacePrefixLookup)c!.GetService(typeof(INamespacePrefixLookup))!).LookupPrefix("urn:extra")));return "value";}}
public class Poco{public string Text{get;set;}="x";}
public class CustomContext:XamlSchemaContext{public override XamlType GetXamlType(Type type)=>type==typeof(Poco)?new CustomType(this):base.GetXamlType(type);}
public class CustomType(XamlSchemaContext context):XamlType(typeof(Poco),context){protected override IEnumerable<XamlMember> LookupAllMembers(){Events.Log.Add("custom-members");return [];}}
public class DefaultFalse{[DefaultValue(5)]public int Number{get{Events.Log.Add("get");return 6;}set{}}public bool ShouldSerializeNumber(){Events.Log.Add("ShouldFalse");return false;}}
public class DefaultTrue{[DefaultValue(5)]public int Number{get{Events.Log.Add("get");return 6;}set{}}public bool ShouldSerializeNumber(){Events.Log.Add("ShouldTrue");return true;}}
[DictionaryKeyProperty(nameof(Key))]public class KeyAlias{public string? Key{get;set;}}
public class ConstructorMultiple(string text,int number){[ConstructorArgument("text")]public string Text{get;}=text;[ConstructorArgument("number")]public int Number{get;}=number;}
public class ConstructorMarkup(string text,int number):MarkupExtension{[ConstructorArgument("text")]public string Text{get;}=text;[ConstructorArgument("number")]public int Number{get;}=number;public override object ProvideValue(IServiceProvider serviceProvider)=>Text;}
public class ProtectedHost{public ProtectedChild Child{get;set;}=new();}
public class ProtectedChild{protected string Hidden{get;set;}="hidden";public string Visible{get;set;}="visible";}
[TypeConverter(typeof(OneWayConverter))]public class OneWay{}
public class OneWayConverter:TypeConverter{public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t)=>true;public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>false;}
