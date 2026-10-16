#pragma warning disable CA1859 // Exercise the abstract canonical member definition contract.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
namespace XamlNamesDefinitionsParity.Fixtures;
public static class NamesDefinitionsParityCases
{
 public static Dictionary<string,object> Run()
 {
  var rows=new Dictionary<string,object>();var services=new Services();var converter=new XamlTypeTypeConverter();
  void Record(string key,Func<object> call)=>rows.Add(key,Safe(call));
  Record("default",()=>Shape(new XamlTypeName()));
  Record("nullparts",()=>Shape(new XamlTypeName(null,null)));
  Record("copyargs",()=>{var source=new List<XamlTypeName>{new("urn:x","T")};var name=new XamlTypeName("urn:x","G",source);source.Clear();name.TypeArguments.Add(new("urn:y","U"));return Shape(name);});
  Record("nullarg",()=>Shape(new XamlTypeName("urn:x","G",new XamlTypeName[]{null})));
  Record("nulltype",()=>Shape(new XamlTypeName((XamlType)null)));
  Record("knowntype",()=>Shape(new XamlTypeName(XamlLanguage.String)));
  Record("unknowntype",()=>Shape(new XamlTypeName(new XamlType("urn:x","G",new[]{new XamlType("urn:y","T",null,services.SchemaContext)},services.SchemaContext))));
  foreach(var text in new[]{null,""," ","x:T"," T ","x:A.B","x:_T","x:1Bad","1x:T","x:A-B","x:A+B","x:A`1","x:A/B","x:A.B.C","x:A..B","x:.A","x:A.","x:A B","x : T","x:\tT","x:T()","x:T(x:U)","x:T(x:U,x:V)","x:T(x:G(x:U),x:V[])[,][]","x:T[]","x:T[ ]","x:T[,,]","x:T[ , ]","x:T[0]","x:T[,] []","x:T []","x:T[x:U]","x:T[x:U,x:V]","x:T(x:U)[]","x:T[](x:U)","x:T(x:U,)","x:T(,x:U)","x:T(x:U","x:T)","z:T","x:T,x:U","x:T;","x:T\n","é:T","x:é","x:Á","x:A·B","x:A:B","{urn:x}T", "x:T(x:U)(x:V)","x:T[","x:T]"})
  {
   var key=text??"<null>";Record("parse:"+key,()=>Shape(XamlTypeName.Parse(text,services)));
   Record("try:"+key,()=>{var ok=XamlTypeName.TryParse(text,services,out var result);return new{ok,value=result==null?null:Shape(result)};});
   Record("list:"+key,()=>XamlTypeName.ParseList(text,services).Select(Shape).ToArray());
   Record("trylist:"+key,()=>{var ok=XamlTypeName.TryParseList(text,services,out var result);return new{ok,value=result?.Select(Shape).ToArray()};});
  }
  foreach(var text in new[]{"x:T,x:U","x:T,"," ,x:T","x:T,,x:U","x:G(x:U[,],x:V), x:T[]"})Record("extra-list:"+text,()=>XamlTypeName.ParseList(text,services).Select(Shape).ToArray());
  foreach(var ws in new[]{"\t","\r","\n","\f","\v","\u0085","\u00a0","\u2028"})foreach(var text in new[]{ws+"x:T"+ws,"x:T["+ws+"]","x:T"+ws+"[]"})Record("whitespace:"+text,()=>Shape(XamlTypeName.Parse(text,services)));
  foreach(var c in new[]{'\u0903','\u20dd','_','+','.','\u2160','\u0301','\u203f','\u200c','\u00b2','\u0660'}){Record("start:"+c,()=>Shape(XamlTypeName.Parse("x:"+c+"A",services)));Record("continue:"+c,()=>Shape(XamlTypeName.Parse("x:A"+c,services)));}
  Record("format-list-null-prefix",()=>XamlTypeName.ToString(new List<XamlTypeName>(),null));
  Record("format-null-typearg",()=>new XamlTypeName("urn:x","G",new XamlTypeName[]{null}).ToString(services));
  foreach(var text in new[]{"x:",":T","x:T( ","x:T[ ,","x:T[[ ]]","x:T[,,x]","x:T(x:U]","x:T:U","x:T ,","x:T ()","x:T[]x:U","x:T(x:U) [,]", "_", "x:T\u0000"}){Record("boundary:"+text,()=>Shape(XamlTypeName.Parse(text,services)));Record("boundary-list:"+text,()=>XamlTypeName.ParseList(text,services).Select(Shape).ToArray());}
  foreach(var text in new[]{"xx:T","x+:T","x.y:T","x_:T","x..:T","x-:T",".x:T","+x:T","x:A+B(x:T)","x:A+B[]"," x:A+B ","x:T(x:A+B)","x:A+B,x:T"}){Record("legacy-boundary:"+text,()=>Shape(XamlTypeName.Parse(text,services)));Record("legacy-list:"+text,()=>XamlTypeName.ParseList(text,services).Select(Shape).ToArray());}
  Record("format-custom-enumeration",()=>XamlTypeName.ToString(new EnumerableNames(),services));
  Record("format-mutation-list",()=>{var names=new List<XamlTypeName>{new("urn:x","T")};var lookup=new MutatingLookup();lookup.OnLookup=()=>{lookup.OnLookup=null;names.Add(new("urn:x","U"));};return XamlTypeName.ToString(names,lookup);});
  Record("format-mutation-arguments",()=>{var name=new XamlTypeName("urn:x","G",new[]{new XamlTypeName("urn:x","T")});var lookup=new MutatingLookup();var calls=0;lookup.OnLookup=()=>{if(++calls==2)name.TypeArguments.Add(new("urn:x","U"));};return name.ToString(lookup);});
  Record("format-list-noargs",()=>{var n=new XamlTypeName("urn:x","T");n.TypeArguments.Clear();return n.ToString(services);});
  Record("definition-reset",()=>{var d=new PropertyDefinition{Name="N",Type=XamlLanguage.String,Modifier="public"};d.Name=null;d.Type=null;d.Modifier=null;d.Attributes.Add(null);return new{d.Name,d.Type,d.Modifier,count=d.Attributes.Count};});
  Record("parse-null-both",()=>XamlTypeName.Parse(null,null));Record("list-null-both",()=>XamlTypeName.ParseList(null,null));
  Record("services-resolver-retry",()=>{var s=new Services{ThrowResolver=true};var a=Safe(()=>XamlTypeName.TryParse("x:T",s,out _));s.ThrowResolver=false;return new{first=a,second=Shape(XamlTypeName.Parse("x:T",s)),s.ResolverCalls};});
  Record("services-unknown-prefix-calls",()=>{var s=new Services();var a=Safe(()=>XamlTypeName.Parse("z:T",s));return new{a,s.ResolverCalls};});
  foreach(var text in new[]{"z : T"," z:T ","z:T[]","z:T()","z:T,","z:T(x:T)","z :T","z: T","z:T\t"})Record("resolver-calls:"+text,()=>{var s=new Services();var a=Safe(()=>XamlTypeName.Parse(text,s));return new{a,s.ResolverCalls};});
  Record("services-empty-namespace",()=>{var s=new Services{EmptyNamespace=true};return new{a=Shape(XamlTypeName.Parse("x:T",s)),s.ResolverCalls};});
  Record("services-empty-default",()=>{var s=new Services{EmptyNamespace=true};return new{a=Shape(XamlTypeName.Parse("T",s)),s.ResolverCalls};});
  Record("services-empty-list",()=>{var s=new Services{EmptyNamespace=true};return new{a=XamlTypeName.ParseList("T",s).Select(Shape).ToArray(),s.ResolverCalls};});
  foreach(var text in new[]{"x:T[]Extra","x:T[]Extra:U","x:T[]Extra[0]","x:T[ ","x:T[ , ","x:T[letter:Name]","x:T(x:U) Extra"})Record("lexer-boundary:"+text,()=>Shape(XamlTypeName.Parse(text,services)));
  Record("converter-mixed-recursive",()=>TypeShape((XamlType)converter.ConvertFrom(services,null,"x:G(x:String,x:G(y:T,x:Int32))")));
  Record("services-converter-retry",()=>{var s=new Services{ThrowService=true};var a=Safe(()=>converter.ConvertFrom(s,null,"x:String"));s.ThrowService=false;return new{first=a,second=TypeShape((XamlType)converter.ConvertFrom(s,null,"x:String"))};});
  Record("typename-known-generic",()=>Shape(new XamlTypeName(services.SchemaContext.GetXamlType(typeof(List<string>)))));
  Record("parse-nullresolver",()=>XamlTypeName.Parse("x:T",null));Record("try-nullresolver",()=>XamlTypeName.TryParse("x:T",null,out _));
  Record("list-nullresolver",()=>XamlTypeName.ParseList("x:T",null));Record("trylist-nullresolver",()=>XamlTypeName.TryParseList("x:T",null,out _));
  foreach(var ns in new[]{null,"","urn:x","urn:y","urn:missing"})foreach(var name in new[]{null,"","T","T[]","G[,]"})
  {var t=new XamlTypeName(ns,name,new[]{new XamlTypeName("urn:x","U")});Record("format:"+(ns??"<null>")+":"+(name??"<null>"),()=>new{plain=t.ToString(),prefix=Safe(()=>t.ToString(services))});}
  Record("format-nullprefix",()=>new XamlTypeName("urn:x","T").ToString(null));
  Record("format-null-list",()=>XamlTypeName.ToString(null,services));Record("format-empty-list",()=>XamlTypeName.ToString(new List<XamlTypeName>(),services));
  Record("format-list-nullitem",()=>XamlTypeName.ToString(new List<XamlTypeName>{null},services));
  Record("format-list",()=>XamlTypeName.ToString(new List<XamlTypeName>{new("urn:x","T"),new("urn:y","U")},services));
  foreach(var type in new[]{null,typeof(string),typeof(object),typeof(XamlType)}){Record("canfrom:"+type,()=>converter.CanConvertFrom(null,type));Record("canto:"+type,()=>converter.CanConvertTo(null,type));}
  foreach(var mode in Enumerable.Range(0,5))
  {
   var s=new Services{Mode=mode};foreach(var text in new[]{"x:String","x:Missing","x:G(x:Missing,y:T)","bad(","z:T"})Record("convertfrom:"+mode+":"+text,()=>TypeShape((XamlType)converter.ConvertFrom(s,CultureInfo.InvariantCulture,text)));
   Record("convertto:"+mode,()=>converter.ConvertTo(s,CultureInfo.InvariantCulture,new XamlType("urn:x","G",new[]{XamlLanguage.String},s.SchemaContext),typeof(string)));
  }
  Record("convertfrom-nullcontext",()=>converter.ConvertFrom(null,null,"x:String"));Record("convertfrom-null",()=>converter.ConvertFrom(services,null,null));Record("convertfrom-object",()=>converter.ConvertFrom(services,null,42));
  Record("convertto-nullcontext",()=>converter.ConvertTo(null,null,XamlLanguage.String,typeof(string)));Record("convertto-object",()=>converter.ConvertTo(services,null,42,typeof(string)));Record("convertto-null",()=>converter.ConvertTo(services,null,null,typeof(string)));Record("convertto-nulltype",()=>converter.ConvertTo(services,null,XamlLanguage.String,null));Record("convertto-unsupported",()=>converter.ConvertTo(services,null,XamlLanguage.String,typeof(int)));
  Record("definition",()=>{var p=new PropertyDefinition();var defaults=new{p.Name,p.Type,p.Modifier,count=p.Attributes.Count,same=ReferenceEquals(p.Attributes,p.Attributes)};p.Name="N";p.Type=XamlLanguage.String;p.Modifier="public";p.Attributes.Add(new ObsoleteAttribute());MemberDefinition b=p;b.Name="M";return new{defaults,p.Name,type=p.Type.Name,p.Modifier,attributes=p.Attributes.Select(a=>a.GetType().FullName).ToArray()};});
  Record("definition-attrs",()=>typeof(PropertyDefinition).GetProperties().OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>new{p.Name,attrs=p.CustomAttributes.Select(a=>new{type=a.AttributeType.FullName,args=a.ConstructorArguments.Select(v=>v.Value?.ToString()).ToArray(),ctor=a.Constructor.GetParameters().Select(v=>v.ParameterType.FullName).ToArray()}).ToArray()}).ToArray());
  return rows;
 }
 private static object Shape(XamlTypeName t)=>new{t.Name,t.Namespace,args=t.TypeArguments.Select(v=>v==null?null:Shape(v)).ToArray(),text=Safe(()=>t.ToString())};
 private static object TypeShape(XamlType t)=>new{t.Name,ns=t.PreferredXamlNamespace,t.IsUnknown,args=t.TypeArguments?.Select(TypeShape).ToArray()};
 private static object Safe(Func<object> call){try{return call();}catch(Exception e){return new{error=e.GetType().FullName,param=(e as ArgumentException)?.ParamName,message=e.Message};}}
 private sealed class Services:ITypeDescriptorContext,IXamlNamespaceResolver,INamespacePrefixLookup,IXamlSchemaContextProvider
 {
  public bool ThrowResolver,ThrowService,EmptyNamespace;public int ResolverCalls;public int Mode;public XamlSchemaContext SchemaContext=>Mode==4?null:Context;private readonly XamlSchemaContext Context=new();
  public string GetNamespace(string prefix){ResolverCalls++;if(ThrowResolver)throw new InvalidOperationException("resolver");if(EmptyNamespace)return string.Empty;return prefix switch{"x"=>XamlLanguage.Xaml2006Namespace,"y"=>"urn:y",""=>"urn:default",_=>null};}
  public IEnumerable<NamespaceDeclaration> GetNamespacePrefixes()=>Array.Empty<NamespaceDeclaration>();
  public string LookupPrefix(string ns)=>ns switch{XamlLanguage.Xaml2006Namespace=>"x","urn:x"=>"p","urn:y"=>"",""=>"",_=>null};
  public object GetService(Type t){if(ThrowService)throw new InvalidOperationException("service");return ((Mode==1&&t==typeof(IXamlNamespaceResolver))||(Mode==2&&t==typeof(IXamlSchemaContextProvider))||(Mode==3&&t==typeof(INamespacePrefixLookup)))?null:this;}
  public IContainer Container=>null;public object Instance=>null;public PropertyDescriptor PropertyDescriptor=>null;public void OnComponentChanged(){}public bool OnComponentChanging()=>true;
 }
}
internal sealed class MutatingLookup:INamespacePrefixLookup
{
 public Action OnLookup;public string LookupPrefix(string ns){OnLookup?.Invoke();return "p";}
}
internal sealed class EnumerableNames:IList<XamlTypeName>
{
 public int Count=>throw new InvalidOperationException("count");public bool IsReadOnly=>true;
 public XamlTypeName this[int index]{get=>throw new InvalidOperationException("index");set=>throw new NotSupportedException();}
 public IEnumerator<XamlTypeName> GetEnumerator(){yield return new XamlTypeName("urn:x","T");yield return new XamlTypeName("urn:y","U");}
 System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator()=>GetEnumerator();
 public int IndexOf(XamlTypeName item)=>throw new NotSupportedException();public void Insert(int index,XamlTypeName item)=>throw new NotSupportedException();public void RemoveAt(int index)=>throw new NotSupportedException();public void Add(XamlTypeName item)=>throw new NotSupportedException();public void Clear()=>throw new NotSupportedException();public bool Contains(XamlTypeName item)=>throw new NotSupportedException();public void CopyTo(XamlTypeName[] array,int arrayIndex)=>throw new NotSupportedException();public bool Remove(XamlTypeName item)=>throw new NotSupportedException();
}
