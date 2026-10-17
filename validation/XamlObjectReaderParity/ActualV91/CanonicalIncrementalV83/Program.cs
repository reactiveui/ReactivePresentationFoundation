using System.Collections;
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var output=new List<object>();
foreach(var name in new[]{"empty-readonly","null-readonly","enum-throw","enum-current-throw","enum-dispose-throw","enum-success","name-shared","name-empty","name-null","name-alone","converter-markup","converter-instance","constructor-args","constructor-args-poco","constructor-impossible","serializer-false","member-converter","shared-converter","attached-unknown","attached-hidden","dict-key-alias","dict-two","namespace-collision","getter-order","should-false-getter","enum-get-throw"}){
 Events.Log.Clear();object? root=name switch{"empty-readonly"=>new ReadonlyCollection(),"null-readonly"=>new ReadonlyCollection{Items=null},"enum-throw"=>new MethodCollection{Failure="move"},"enum-current-throw"=>new MethodCollection{Failure="current"},"enum-dispose-throw"=>new MethodCollection{Failure="dispose"},"enum-success"=>new MethodCollection(),"enum-get-throw"=>new MethodCollection{Failure="get"},"name-shared"=>Shared("known"),"name-empty"=>Shared(""),"name-null"=>Shared(null),"name-alone"=>new Named{Name="known"},"converter-markup"=>new MarkupConverted(),"converter-instance"=>new DescriptorConverted(8),"constructor-args"=>new CtorExtension("arg"),"constructor-args-poco"=>new CtorPoco("arg"),"constructor-impossible"=>new Impossible("arg"),"serializer-false"=>new Serialized(),"member-converter"=>new MemberConverted(),"shared-converter"=>SharedConverted(),"dict-key-alias"=>new Dictionary<string,KeyAlias>{{"key",new KeyAlias{Key="key"}}},"dict-two"=>new Dictionary<string,string>{{"one","1"},{"two","2"}},"namespace-collision"=>new NamespaceHost(),"getter-order"=>new GetterOrder(),"should-false-getter"=>new ShouldFalse(),_=>new AttachedHost()};
 if(name=="attached-unknown")AttachablePropertyServices.SetProperty(root!,new(typeof(AttachedOwner),"Unknown"),"x");
 if(name=="attached-hidden")AttachablePropertyServices.SetProperty(root!,new(typeof(AttachedOwner),"Hidden"),"x");
 var rows=new List<object>();
 try{using var r=name=="namespace-collision"?new XamlObjectReader(root,new PrefixContext()):new XamlObjectReader(root);rows.Add(new{phase="ctor",events=Events.Log.ToArray()});for(int i=0;i<256;i++){bool b=r.Read();rows.Add(new{read=b,node=r.NodeType.ToString(),type=r.Type?.Name,member=r.Member is{}m?new{m.Name,m.IsDirective,m.IsAttachable,declaring=m.DeclaringType?.Name}:null,ns=r.Namespace?.Namespace,prefix=r.Namespace?.Prefix,value=r.Value,instance=r.Instance?.GetType().FullName});if(!b)break;}}
 catch(Exception e){rows.Add(new{error=DiagnosticV91(e)});}
 output.Add(new{name,rows,events=Events.Log.ToArray()});
}
Console.WriteLine(JsonSerializer.Serialize(output,new JsonSerializerOptions{WriteIndented=true}));
static object DiagnosticV91(Exception e)=>new{type=e.GetType().FullName,e.Message,param=(e as ArgumentException)?.ParamName,e.HResult,inner=e.InnerException is null?null:DiagnosticV91(e.InnerException),raw=e.ToString()};
static Pair Shared(string? name){var x=new Named{Name=name};return new(){A=x,B=x};}
static Pair SharedConverted(){var x=new Convertible();return new(){A=x,B=x};}
public static class Events{public static List<string> Log{get;}=[];}
public class ReadonlyCollection{public List<string>? Items{get;set;}=[];}
public class MethodCollection:IEnumerable{[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public string? Failure{get;set;}public void Add(string value){}public IEnumerator GetEnumerator(){Events.Log.Add("GetEnumerator");if(Failure=="get")throw new InvalidOperationException("get sentinel");return new FailingEnumerator(Failure);}}
public class FailingEnumerator(string? failure):IEnumerator,IDisposable{int position=-1;public object Current{get{Events.Log.Add("Current");if(failure=="current")throw new InvalidOperationException("current sentinel");return "item";}}public bool MoveNext(){Events.Log.Add("MoveNext");if(failure=="move")throw new InvalidOperationException("move sentinel");return ++position==0;}public void Reset()=>throw new NotSupportedException();public void Dispose(){Events.Log.Add("Dispose");if(failure=="dispose")throw new InvalidOperationException("dispose sentinel");}}
[RuntimeNameProperty(nameof(Name))]public class Named{public string? Name{get;set;}public object? Child{get;set;}}
public class Pair{public object? A{get;set;}public object? B{get;set;}}
[TypeConverter(typeof(MarkupConverter))]public class MarkupConverted{}
public class MarkupConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t){Events.Log.Add("CanTo:"+t?.FullName);return t==typeof(MarkupExtension);}public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Events.Log.Add("Convert:"+t.FullName);return new SampleExtension{Text="from-converter"};}}
public class SampleExtension:MarkupExtension{public string Text{get;set;}="x";public override object ProvideValue(IServiceProvider serviceProvider)=>throw new NotSupportedException();}
[TypeConverter(typeof(DescriptorConverter))]public class DescriptorConverted(int n){[ConstructorArgument("n")]public int N{get;}=n;}
public class DescriptorConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t){Events.Log.Add("CanTo:"+t?.FullName);return t==typeof(InstanceDescriptor);}public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t){Events.Log.Add("CanFrom:"+t.FullName);return false;}public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Events.Log.Add("Convert:"+t.FullName);return new InstanceDescriptor(typeof(DescriptorConverted).GetConstructor([typeof(int)])!,new object[]{((DescriptorConverted)value!).N});}}
public class CtorExtension(string text):MarkupExtension{[ConstructorArgument("text")]public string Text{get;}=text;public override object ProvideValue(IServiceProvider serviceProvider)=>Text;}
public class CtorPoco(string text){[ConstructorArgument("text")]public string Text{get;}=text;}
public class Impossible(string text){public string Text{get;}=text;}
[TypeConverter(typeof(ScalarConverter)),ValueSerializer(typeof(FalseSerializer))]public class Serialized{}
public class FalseSerializer:ValueSerializer{public override bool CanConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("CanSerialize");return false;}public override string ConvertToString(object? value,IValueSerializerContext? c){Events.Log.Add("Serialize");return "serializer";}}
[TypeConverter(typeof(ScalarConverter))]public class Convertible{}
public class ScalarConverter:TypeConverter{public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t){Events.Log.Add("CanTo:"+t?.FullName);return t==typeof(string);}public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t){Events.Log.Add("CanFrom:"+t.FullName);return t==typeof(string);}public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type t){Events.Log.Add("Convert:"+t.FullName);return "converter";}}
public class MemberConverted{[TypeConverter(typeof(ScalarConverter))]public Convertible Value{get;set;}=new();}
public class AttachedHost{}
public class AttachedOwner{[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]public static string GetHidden(object target)=>"unused";public static void SetHidden(object target,string value){}}
[DictionaryKeyProperty(nameof(Key))]public class KeyAlias{public string? Key{get;set;}public string Text{get;set;}="value";}
public class NamespaceHost{public One.Child A{get;set;}=new();public Two.Child B{get;set;}=new();}
public class PrefixContext:XamlSchemaContext{public override string GetPreferredPrefix(string ns){Events.Log.Add("Prefix:"+ns);return "same";}}
public class GetterOrder{public int Z{get{Events.Log.Add("Z");return 3;}set{}}public int A{get{Events.Log.Add("A");return 1;}set{}}public int M{get{Events.Log.Add("M");return 2;}set{}}}
public class ShouldFalse{public string Text{get{Events.Log.Add("get");return "text";}set{}}public bool ShouldSerializeText(){Events.Log.Add("ShouldFalse");return false;}}
namespace One{public class Child{}}
namespace Two{public class Child{}}
