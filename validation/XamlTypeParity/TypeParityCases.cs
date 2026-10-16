using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.XamlTypeParity;

public static partial class TypeParityCases
{
    private static object Safe(Func<object> action) { try { return action(); } catch(Exception e) { return new { error=e.GetType().FullName, param=(e as ArgumentException)?.ParamName }; } }
    private static object TypeShape(XamlType t) => new {
        t.Name, t.IsUnknown, t.IsNameValid, t.IsAmbient, t.IsArray, t.IsCollection, t.IsConstructible, t.IsDictionary,
        t.IsGeneric, t.IsMarkupExtension, t.IsNameScope, t.IsNullable, t.IsPublic, t.IsUsableDuringInitialization,
        t.IsWhitespaceSignificantCollection,t.IsXData,t.TrimSurroundingWhitespace,t.ConstructionRequiresArguments,
        underlying=t.UnderlyingType?.FullName, baseType=t.BaseType?.Name, item=t.ItemType?.Name,key=t.KeyType?.Name,
        returnType=t.MarkupExtensionReturnType?.Name, content=t.ContentProperty?.Name,
        converter=t.TypeConverter?.ConverterType?.FullName, serializer=t.ValueSerializer?.ConverterType?.FullName,
        loader=t.DeferringLoader?.ConverterType?.FullName, arguments=t.TypeArguments?.Select(x=>x.Name).ToArray(),
        wrappers=t.ContentWrappers?.Select(x=>x.Name).ToArray(),allowed=t.AllowedContentTypes?.Select(x=>x.Name).ToArray(),
        members=t.GetAllMembers().Select(x=>x.Name).Order().ToArray(), attached=t.GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray(),
        positional=Safe(()=>t.GetPositionalParameters(0)?.Select(x=>x.Name).ToArray())
    };
    public static Dictionary<string, object> Run()
    {
        var rows=new Dictionary<string,object>(); var c=new XamlSchemaContext();
        void Row(string key, Func<object> action)=> rows[key]=Safe(action);
        foreach(var type in new[]{typeof(object),typeof(string),typeof(int),typeof(int?),typeof(DayOfWeek),typeof(string[]),typeof(string[,]),typeof(List<string>),typeof(Dictionary<string,int>),typeof(ArrayList),typeof(Hashtable),typeof(List<>),typeof(TypeFixture),typeof(AttachedFixture),typeof(NoDefault),typeof(AbstractFixture),typeof(IMarker),typeof(PrivateFixture),typeof(TypeExtension),typeof(EmptyExtension),typeof(DuckCollection),typeof(ExplicitCollection),typeof(MultiAdd)})
            Row("shape."+type.FullName,()=>TypeShape(c.GetXamlType(type)));
        Row("unknown",()=>TypeShape(new XamlType("urn:test","Unknown",null,c)));
        foreach(var name in new[]{"","A","A.B","A+B","1bad","a-b","a b","_good","é","List[]"}) Row("name."+name,()=>new XamlType("urn:test",name,null,c).IsNameValid);
        Row("ctor.type.null",()=>new XamlType((Type)null,c)); Row("ctor.context.null",()=>new XamlType(typeof(object),null));
        Row("ctor.ns.null",()=>new XamlType(null,"N",null,c));Row("ctor.name.null",()=>new XamlType("urn",null,null,c));
        Row("ctor.args.null",()=>new XamlType("urn","N",new XamlType[]{null},c));
        Row("unknown.args",()=>{_=XamlLanguage.String.GetXamlNamespaces();var args=new List<XamlType>{XamlLanguage.String};var t=new XamlType("urn","T",args,c);args.Clear();return new {count=t.TypeArguments.Count,readOnly=t.TypeArguments.IsReadOnly,text=t.ToString()};});
        Row("equality",()=> {var a=new XamlType("urn","T",null,c);var b=new XamlType("urn","T",null,new XamlSchemaContext());var s=c.GetXamlType(typeof(string));return new {same=a==a,equal=a==b,notEqual=a!=s,objectEqual=a.Equals((object)b),typedEqual=a.Equals(b),nullEqual=a==null,nulls=(XamlType)null==(XamlType)null,hashEqual=a.GetHashCode()==b.GetHashCode(),known=s==new XamlType(typeof(string),c),hashKnown=s.GetHashCode()==(typeof(string).GetHashCode()^8)};});
        Row("assignment",()=>{var u=new XamlType("urn","T",null,c);return new[]{u.CanAssignTo(XamlLanguage.Object),u.CanAssignTo(new XamlType("urn","T",null,c)),u.CanAssignTo(null),c.GetXamlType(typeof(string)).CanAssignTo(XamlLanguage.Object),c.GetXamlType(typeof(int)).CanAssignTo(c.GetXamlType(typeof(int?)))};});
        Row("members.null",()=>c.GetXamlType(typeof(TypeFixture)).GetMember(null));Row("attached.null",()=>c.GetXamlType(typeof(TypeFixture)).GetAttachableMember(null));Row("alias.null",()=>c.GetXamlType(typeof(TypeFixture)).GetAliasedProperty(null));
        foreach(var directive in new[]{XamlLanguage.Name,XamlLanguage.Key,XamlLanguage.Uid,XamlLanguage.Lang,XamlLanguage.Items}) Row("alias."+directive.Name,()=>c.GetXamlType(typeof(TypeFixture)).GetAliasedProperty(directive)?.Name);
        Row("member.cache",()=>{var t=c.GetXamlType(typeof(TypeFixture));return new[]{ReferenceEquals(t.GetMember("Text"),t.GetMember("Text")),t.GetMember("ReadOnly")==null,t.GetMember("Items")!=null,t.GetMember("Missing")==null,ReferenceEquals(t.GetAllMembers(),t.GetAllMembers())};});
        foreach(var count in new[]{-1,0,1,2,3}) { Row("positional."+count,()=>c.GetXamlType(typeof(NoDefault)).GetPositionalParameters(count)?.Select(x=>x.Name).ToArray());Row("typeextension.positional."+count,()=>c.GetXamlType(typeof(TypeExtension)).GetPositionalParameters(count)?.Select(x=>x.Name).ToArray()); }
        Row("cache.unknown",()=>Cache(new ProbeType(c,false)));
        Row("cache.custom",()=>Cache(new ProbeType(c,true)));
        Row("cache.retry",()=>{var p=new ProbeType(c,true){Throw=true};return new {first=Safe(()=>p.ContentProperty),second=Safe(()=>p.ContentProperty),third=Safe(()=>p.ContentProperty),calls=p.Calls};});
        Row("invoker.supplied",()=>{var inv=new XamlTypeInvoker(XamlLanguage.String);return ReferenceEquals(new XamlType(typeof(string),c,inv).Invoker,inv);});
        Row("format.lazy",()=>{var t=new XamlType(typeof(TypeFixture),c);var before=t.ToString();_=t.GetXamlNamespaces();return new {before,after=t.ToString()};});
        Additional(rows, c);
        Overrides(rows, c);
        Converters(rows, c);
        CoverageCases(rows, c);
        CollectionBoundaries(rows, c);
        return rows;
    }
    private static object Cache(ProbeType p) { for(int i=0;i<2;i++){_=p.UnderlyingType;_=p.IsUnknown;_=p.IsAmbient;_=p.BaseType;_=p.ContentProperty;_=p.TypeConverter;_=p.ValueSerializer;_=p.DeferringLoader;_=p.Invoker;_=p.GetMember("M");_=p.GetAttachableMember("A");_=p.GetAllMembers();_=p.GetAllAttachableMembers();_=p.GetPositionalParameters(1);_=p.GetAliasedProperty(XamlLanguage.Name);}return p.Calls; }
    private sealed class ProbeType:XamlType
    {
        private readonly bool _known; public Dictionary<string,int> Calls=new();public bool Throw;
        public ProbeType(XamlSchemaContext c,bool known):base("Custom",null,c){_known=known;}
        private void Hit(string n)=>Calls[n]=Calls.GetValueOrDefault(n)+1;
        protected override Type LookupUnderlyingType(){Hit("underlying");return null;}
        protected override bool LookupIsUnknown(){Hit("unknown");return !_known;}
        protected override bool LookupIsAmbient(){Hit("ambient");return true;}
        protected override XamlType LookupBaseType(){Hit("base");return null;}
        protected override XamlMember LookupContentProperty(){Hit("content");if(Throw){Throw=false;throw new InvalidOperationException();}return null;}
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter(){Hit("converter");return null;}
        protected override XamlValueConverter<ValueSerializer> LookupValueSerializer(){Hit("serializer");return null;}
        protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader(){Hit("loader");return null;}
        protected override XamlTypeInvoker LookupInvoker(){Hit("invoker");return null;}
        protected override XamlMember LookupMember(string name,bool skipReadOnlyCheck){Hit("member");return null;}
        protected override XamlMember LookupAttachableMember(string name){Hit("attachable");return null;}
        protected override IEnumerable<XamlMember> LookupAllMembers(){Hit("all");return null;}
        protected override IEnumerable<XamlMember> LookupAllAttachableMembers(){Hit("allAttachable");return null;}
        protected override IList<XamlType> LookupPositionalParameters(int parameterCount){Hit("positional");return null;}
        protected override XamlMember LookupAliasedProperty(XamlDirective directive){Hit("alias");return null;}
    }
    private sealed class PrivateFixture { }
}
[ContentProperty(nameof(Text)),RuntimeNameProperty(nameof(Text)),DictionaryKeyProperty(nameof(ReadOnly)),UidProperty(nameof(Text)),XmlLangProperty(nameof(Text)),Ambient,UsableDuringInitialization(true),TrimSurroundingWhitespace]
public class TypeFixture { public string Text{get;set;} public string ReadOnly=>"";public List<string> Items{get;}=new();public string WriteOnly{set{}}public event EventHandler Changed{add{}remove{}} }
public class AttachedFixture { public static string GetText(object target)=>"";public static void SetText(object target,string value){}public static void AddChangedHandler(object target,EventHandler value){} }
public class NoDefault { public NoDefault(string text){} }
public abstract class AbstractFixture { }
public interface IMarker { }
public class EmptyExtension:MarkupExtension { public override object ProvideValue(IServiceProvider serviceProvider)=>null; }
public class DuckCollection:IEnumerable { public void Add(string item){}public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator(); }
public class ExplicitCollection:ICollection<string> { int ICollection<string>.Count=>0; bool ICollection<string>.IsReadOnly=>false;void ICollection<string>.Add(string item){}void ICollection<string>.Clear(){}bool ICollection<string>.Contains(string item)=>false;void ICollection<string>.CopyTo(string[] array,int index){}bool ICollection<string>.Remove(string item)=>false;public IEnumerator<string> GetEnumerator()=>Enumerable.Empty<string>().GetEnumerator();IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator(); }
public class MultiAdd:IEnumerable { public void Add(string item){}public void Add(int item){}public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator(); }
