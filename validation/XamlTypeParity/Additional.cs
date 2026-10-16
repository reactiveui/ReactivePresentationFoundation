using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.XamlTypeParity;

public static partial class TypeParityCases
{
    private static void Additional(Dictionary<string,object> rows, XamlSchemaContext context)
    {
        void Row(string name,Func<object> action)=>rows[name]=Safe(action);
        foreach(var type in new[]{typeof(bool),typeof(byte),typeof(sbyte),typeof(short),typeof(ushort),typeof(uint),typeof(long),typeof(ulong),typeof(float),typeof(double),typeof(decimal),typeof(char),typeof(DateTime),typeof(DateTimeOffset),typeof(TimeSpan),typeof(Guid),typeof(Uri),typeof(CultureInfo),typeof(Type),typeof(Type[]),typeof(EventHandler),typeof(Action),typeof(List<string>[]),typeof(InternalConstructor),typeof(InternalOnlyConstructor),typeof(DuckDictionary),typeof(NonEnumerableAdder),typeof(EnumeratorDuck),typeof(WrongEnumerator),typeof(EnumerableOnly),typeof(MultiAddObject),typeof(MultiGeneric),typeof(AttributedFixture),typeof(DerivedFixture),typeof(EmptyContent),typeof(MissingContent),typeof(WrappedList),typeof(WhitespaceList),typeof(BadUsableExtension),typeof(ReturnExtension),typeof(XmlFixture),typeof(ScopeFixture)})
        {
            Row("extra.shape."+type.FullName,()=>TypeShape(context.GetXamlType(type)));
            Row("extra.properties."+type.FullName,()=>PropertyRows(context.GetXamlType(type)));
        }
        Row("constructors.duplicate",()=>context.GetXamlType(typeof(DuplicateConstructor)).GetPositionalParameters(1)?.Select(x=>x.Name).ToArray());
        Row("constructors.duplicate.allowed",()=>new XamlSchemaContext(new XamlSchemaContextSettings{SupportMarkupExtensionsWithDuplicateArity=true}).GetXamlType(typeof(DuplicateConstructor)).GetPositionalParameters(1)?.Select(x=>x.Name).ToArray());
        Row("ctor.unknown.allnull",()=>new XamlType(null,null,null,null));
        Row("ctor.protected.nullname",()=>new ExposedType(null,context));
        Row("ctor.protected.nullcontext",()=>new ExposedType("N",null));
        Row("ctor.protected.emptyargs",()=>new ExposedType("N",context,Array.Empty<XamlType>()).TypeArguments is null);
        foreach(var basis in new XamlType[]{null,XamlLanguage.Object,context.GetXamlType(typeof(List<string>)),context.GetXamlType(typeof(Dictionary<string,int>)),context.GetXamlType(typeof(ReturnExtension))})
            Row("protected.defaults."+(basis?.Name??"none"),()=>new ExposedType("N",context){Basis=basis}.Defaults());
        foreach(var kind in new[]{XamlCollectionKind.None,XamlCollectionKind.Collection,XamlCollectionKind.Dictionary,XamlCollectionKind.Array})
            Row("protected.collection."+kind,()=>PropertyRows(new ConfiguredType(context){Kind=kind}));
        Row("provider.override",()=>new ProviderType(context,new ContentPropertyAttribute("Text"),new TypeConverterAttribute(typeof(ProbeConverter)),new ValueSerializerAttribute(typeof(ProbeSerializer)),new AmbientAttribute(),new UsableDuringInitializationAttribute(true)).Snapshot());
        Row("provider.duplicate",()=>new ProviderType(context,new TypeConverterAttribute(typeof(ProbeConverter)),new TypeConverterAttribute(typeof(StringConverter))).Snapshot());
        Row("protected.defaults.repeated",()=>{var t=new ExposedType("N",context);return new[]{t.Defaults(),t.Defaults()};});
        Row("members.attachedget.scalar.isolated",()=>new XamlType(typeof(ReadOnlyAttached),context).GetAttachableMember("Scalar")?.Name);
        Row("provider.empty",()=>new ProviderType(context).Snapshot());
        Row("provider.stringtypes",()=>new ProviderType(context,new TypeConverterAttribute(typeof(ProbeConverter).AssemblyQualifiedName),new ValueSerializerAttribute(typeof(ProbeSerializer).AssemblyQualifiedName),new XamlDeferLoadAttribute(typeof(ProbeLoader).AssemblyQualifiedName,typeof(string).AssemblyQualifiedName)).Snapshot());
        Row("provider.unresolved",()=>new ProviderType(context,new TypeConverterAttribute("Missing, Missing"),new ValueSerializerAttribute("Missing, Missing")).Snapshot());
        Row("alias.unknownproperty",()=>context.GetXamlType(typeof(MissingAlias)).GetAliasedProperty(XamlLanguage.Name)?.IsUnknown);
        Row("alias.empty",()=>context.GetXamlType(typeof(EmptyAlias)).GetAliasedProperty(XamlLanguage.Name)?.Name);
        Row("members.attachedall.scalar",()=>context.GetXamlType(typeof(ReadOnlyAttached)).GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray());
        Row("members.attachedget.scalar",()=>context.GetXamlType(typeof(ReadOnlyAttached)).GetAttachableMember("Scalar")?.Name);
        Row("members.attached.invalid",()=>context.GetXamlType(typeof(InvalidAttached)).GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray());
        Row("equality.matrix",()=>{var values=new XamlType[]{null,new XamlType("a","T",null,context),new XamlType("b","T",null,context),new XamlType("a","U",null,context),new XamlType("a","T",new[]{XamlLanguage.String},context),new XamlType("a","T",new[]{XamlLanguage.Int32},context),new XamlType("a","T",new[]{XamlLanguage.String,XamlLanguage.Int32},context),new ExposedType("T",context),new ExposedType("U",context),XamlLanguage.String,XamlLanguage.Int32};return values.Select(a=>values.Select(b=>a==b).ToArray()).ToArray();});
        Row("equality.hashgeneric",()=>{var a=new XamlType("a","T",new[]{XamlLanguage.String},context);return a.GetHashCode()==new XamlType("a","T",new[]{XamlLanguage.String},context).GetHashCode();});
        Row("equality.object",()=>XamlLanguage.String.Equals("String"));
        Row("assign.custom",()=>{var destination=new ExposedType("End",context);var source=new ExposedType("Start",context){Basis=destination};return new[]{source.CanAssignTo(destination),source.CanAssignTo(XamlLanguage.Int32),source.CanAssignTo(null)};});
        Row("format.generics",()=>new XamlType(typeof(Dictionary<string,List<int>[]>),context).ToString());
        foreach(var t in new[]{typeof(AttributedFixture),typeof(DerivedFixture),typeof(EmptyHandlers),typeof(BadHandlers)})
        {
            Row("handlers.markup."+t.Name,()=>{var h=context.GetXamlType(t).Invoker.SetMarkupExtensionHandler;h?.Invoke(new object(),new XamlSetMarkupExtensionEventArgs(null,new EmptyExtension(),null));return h?.Method.Name;});
            Row("handlers.converter."+t.Name,()=>{var h=context.GetXamlType(t).Invoker.SetTypeConverterHandler;h?.Invoke(new object(),new XamlSetTypeConverterEventArgs(null,new StringConverter(),"",null,CultureInfo.InvariantCulture));return h?.Method.Name;});
        }
        foreach(var t in new[]{typeof(ProbeConverter),typeof(ProbeSerializer),typeof(ProbeLoader)}) Row("converter.attributes."+t.Name,()=>PropertyRows(context.GetXamlType(t)));
        Row("serializers.string",()=>{var serializer=context.GetXamlType(typeof(string)).ValueSerializer.ConverterInstance;return new object[]{serializer.CanConvertFromString(null,null),serializer.CanConvertToString("x",null),serializer.CanConvertToString(new object(),null),serializer.ConvertFromString("x",null),serializer.ConvertToString("x",null),serializer.ConvertToString(null,null),Safe(()=>serializer.ConvertToString(new object(),null))};});
        Row("converter.events",()=>{var converter=context.GetXamlType(typeof(EventHandler)).TypeConverter.ConverterInstance;var services=new ServiceContext(new EventRoot());return new object[]{converter.CanConvertFrom(typeof(string)),converter.CanConvertFrom(typeof(int)),Safe(()=>converter.ConvertFrom(null,CultureInfo.InvariantCulture,"Changed")),Safe(()=>converter.ConvertFrom(services,CultureInfo.InvariantCulture,"Changed") is EventHandler),Safe(()=>converter.ConvertFrom(services,CultureInfo.InvariantCulture,3)),Safe(()=>converter.ConvertFrom(new ServiceContext(null),CultureInfo.InvariantCulture,"Changed"))};});
        foreach(var type in new[]{typeof(DuckCollection),typeof(EnumeratorDuck),typeof(DuckDictionary),typeof(ExplicitCollection),typeof(EnumerableOnly),typeof(NonEnumerableAdder),typeof(MultiAddObject),typeof(List<string>),typeof(Dictionary<string,int>),typeof(string[])})
        {
            Row("invoke.collection."+type.Name,()=>{var t=context.GetXamlType(type);return new{add=Safe(()=>t.Invoker.GetAddMethod(XamlLanguage.String)?.ToString()),enumerator=Safe(()=>t.Invoker.GetEnumeratorMethod()?.ToString()),item=Safe(()=>t.ItemType?.Name),key=Safe(()=>t.KeyType?.Name)};});
        }
    }
    private static Dictionary<string,object> PropertyRows(XamlType t)
    {
        var rows=new Dictionary<string,object>();
        foreach(var property in typeof(XamlType).GetProperties().Where(x=>x.GetIndexParameters().Length==0))
        rows[property.Name]=Safe(()=>{try{var value=property.GetValue(t);return value switch {null=>null,Type type=>type.FullName,XamlType type=>type.Name,XamlMember member=>member.Name,XamlValueConverter<TypeConverter> converter=>new{type=converter.ConverterType?.FullName,target=converter.TargetType?.Name,converter.Name},XamlValueConverter<ValueSerializer> converter=>new{type=converter.ConverterType?.FullName,target=converter.TargetType?.Name,converter.Name},XamlValueConverter<XamlDeferringLoader> converter=>new{type=converter.ConverterType?.FullName,target=converter.TargetType?.Name,converter.Name},IEnumerable<XamlType> types=>types.Select(x=>x.Name).ToArray(),XamlSchemaContext=>"context",XamlTypeInvoker=>"invoker",_=>value};}catch(TargetInvocationException e){throw e.InnerException;}});
        return rows;
    }
    private class ExposedType:XamlType
    {
        public string LastStep;private object Trace(string key,Func<object> read){LastStep=key;return read();}public XamlType Basis;public Type RuntimeType;public ICustomAttributeProvider Provider;protected override Type LookupUnderlyingType()=>RuntimeType;protected override ICustomAttributeProvider LookupCustomAttributeProvider()=>Provider; public ExposedType(string name,XamlSchemaContext context,IList<XamlType> args=null):base(name,args,context){}
        protected override bool LookupIsUnknown()=>false;
        protected override XamlType LookupBaseType()=>Basis;
        public object Defaults()=>new {
            baseType=Trace("baseType", () => base.LookupBaseType()?.Name),underlying=Trace("underlying", () => base.LookupUnderlyingType()?.FullName),unknown=Trace("unknown", () => base.LookupIsUnknown()),collection=Trace("collection", () => base.LookupCollectionKind().ToString()),requires=Trace("requires", () => base.LookupConstructionRequiresArguments()),constructible=Trace("constructible", () => base.LookupIsConstructible()),markup=Trace("markup", () => base.LookupIsMarkupExtension()),nameScope=Trace("nameScope", () => base.LookupIsNameScope()),xml=Trace("xml", () => base.LookupIsXData()),nullable=Trace("nullable", () => base.LookupIsNullable()),@public=Trace("public", () => base.LookupIsPublic()),ambient=Trace("ambient", () => base.LookupIsAmbient()),whitespace=Trace("whitespace", () => base.LookupIsWhitespaceSignificantCollection()),trim=Trace("trim", () => base.LookupTrimSurroundingWhitespace()),usable=Trace("usable", () => base.LookupUsableDuringInitialization()),key=Trace("key", () => base.LookupKeyType()?.Name),item=Trace("item", () => base.LookupItemType()?.Name),returnType=Trace("returnType", () => base.LookupMarkupExtensionReturnType()?.Name),content=Trace("content", () => base.LookupContentProperty()?.Name),alias=Trace("alias", () => base.LookupAliasedProperty(XamlLanguage.Name)?.Name),members=Trace("members", () => base.LookupAllMembers()?.Select(x=>x.Name).Order().ToArray()),attached=Trace("attached", () => base.LookupAllAttachableMembers()?.Select(x=>x.Name).Order().ToArray()),member=Trace("member", () => base.LookupMember("Missing",true)?.Name),attachable=Trace("attachable", () => base.LookupAttachableMember("Missing")?.Name),positional=Trace("positional", () => base.LookupPositionalParameters(0)?.Select(x=>x.Name).ToArray()),converter=Trace("converter", () => base.LookupTypeConverter()?.Name),serializer=Trace("serializer", () => base.LookupValueSerializer()?.Name),loader=Trace("loader", () => base.LookupDeferringLoader()?.Name),markupHandler=Trace("markupHandler", () => base.LookupSetMarkupExtensionHandler()?.Method.Name),converterHandler=Trace("converterHandler", () => base.LookupSetTypeConverterHandler()?.Method.Name),provider=Trace("provider", () => base.LookupCustomAttributeProvider() is not null),invoker=Trace("invoker", () => base.LookupInvoker() is not null),wrappers=Trace("wrappers", () => base.LookupContentWrappers()?.Select(x=>x.Name).ToArray())};
    }
    private sealed class ConfiguredType:XamlType
    {
        public XamlCollectionKind Kind;public ConfiguredType(XamlSchemaContext c):base("Configured",null,c){}
        protected override bool LookupIsUnknown()=>false;protected override XamlType LookupBaseType()=>null;protected override XamlCollectionKind LookupCollectionKind()=>Kind;protected override XamlType LookupItemType()=>null;protected override XamlType LookupKeyType()=>null;protected override IList<XamlType> LookupAllowedContentTypes()=>null;protected override IList<XamlType> LookupContentWrappers()=>null;protected override bool LookupIsMarkupExtension()=>true;protected override XamlType LookupMarkupExtensionReturnType()=>null;
    }
    private sealed class ProviderType:XamlType,ICustomAttributeProvider
    {
        private readonly object[] _attributes;public int Calls;
        public ProviderType(XamlSchemaContext c,params object[] attributes):base(typeof(AttributedFixture),c){_attributes=attributes;}
        protected override ICustomAttributeProvider LookupCustomAttributeProvider(){Calls++;return this;}
        public object[] GetCustomAttributes(bool inherit)=>_attributes;public object[] GetCustomAttributes(Type attributeType,bool inherit)=>_attributes.Where(attributeType.IsInstanceOfType).ToArray();public bool IsDefined(Type attributeType,bool inherit)=>GetCustomAttributes(attributeType,inherit).Length>0;
        public object Snapshot(){var rows=PropertyRows(this);_=PropertyRows(this);return new{rows,calls=Calls};}
    }
    private sealed class ServiceContext(object root):ITypeDescriptorContext,IRootObjectProvider,IDestinationTypeProvider
    {
        public IContainer Container=>null;public object Instance=>root;public PropertyDescriptor PropertyDescriptor=>null;public object RootObject=>root;public Type GetDestinationType()=>typeof(EventHandler);public object GetService(Type serviceType)=>serviceType==typeof(IRootObjectProvider)||serviceType==typeof(IDestinationTypeProvider)?this:null;public void OnComponentChanged(){}public bool OnComponentChanging()=>true;
    }
    public sealed class EventRoot {public void Changed(object sender,EventArgs e){} }
}
internal class InternalConstructor {internal InternalConstructor(){} }
public class InternalOnlyConstructor {internal InternalOnlyConstructor(){} }
public class DuplicateConstructor {public DuplicateConstructor(string s){}public DuplicateConstructor(int x){} }
public class DuckDictionary:IEnumerable {public void Add(string key,int value){}public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();}
public class NonEnumerableAdder {public void Add(string value){} }
public class EnumeratorDuck {public void Add(string value){}public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();}
public class WrongEnumerator {public void Add(string value){}public int GetEnumerator()=>0;}
public class EnumerableOnly:IEnumerable {public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();}
public class MultiAddObject:IEnumerable {public void Add(string value){}public void Add(object value){}public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();}
public class MultiGeneric:ExplicitCollection,ICollection<int> {int ICollection<int>.Count=>0;bool ICollection<int>.IsReadOnly=>false;void ICollection<int>.Add(int item){}void ICollection<int>.Clear(){}bool ICollection<int>.Contains(int item)=>false;void ICollection<int>.CopyTo(int[] array,int index){}bool ICollection<int>.Remove(int item)=>false;IEnumerator<int> IEnumerable<int>.GetEnumerator()=>Enumerable.Empty<int>().GetEnumerator();}
[TypeConverter(typeof(ProbeConverter)),ValueSerializer(typeof(ProbeSerializer)),XamlDeferLoad(typeof(ProbeLoader),typeof(string)),XamlSetMarkupExtension("SetMarkup"),XamlSetTypeConverter("SetConverter")]
public class AttributedFixture:TypeFixture {public static void SetMarkup(object target,XamlSetMarkupExtensionEventArgs args){}public static void SetConverter(object target,XamlSetTypeConverterEventArgs args){} }
public class DerivedFixture:AttributedFixture {public new string Text{get;set;} }
[ContentProperty]public class EmptyContent:TypeFixture{}
[ContentProperty("Missing")]public class MissingContent{}
[RuntimeNameProperty("Missing")]public class MissingAlias{}
[RuntimeNameProperty("")]public class EmptyAlias:TypeFixture{}
[ContentWrapper(typeof(TypeFixture)),ContentWrapper(typeof(MissingContent))]public class WrappedList:List<object>{}
[WhitespaceSignificantCollection]public class WhitespaceList:List<string>{}
[UsableDuringInitialization(true)]public class BadUsableExtension:EmptyExtension{}
[MarkupExtensionReturnType(typeof(string))]public class ReturnExtension:EmptyExtension{}
[XamlSetMarkupExtension(""),XamlSetTypeConverter("")]public class EmptyHandlers:AttributedFixture{}
[XamlSetMarkupExtension("Missing"),XamlSetTypeConverter("Missing")]public class BadHandlers{}
public class ReadOnlyAttached {public static string GetScalar(object target)=>"";public static List<string> GetItems(object target)=>new();}
public class InvalidAttached {public static void GetVoid(object target){}public static string GetWrong(object target,int x)=>"";public static void SetWrong(object target){}public static void AddWrongHandler(object target){}public static int GetMismatch(object target)=>0;public static void SetMismatch(object target,string value){} }
public class ProbeConverter:TypeConverter{}
public class ProbeSerializer:ValueSerializer{}
public class ProbeLoader:XamlDeferringLoader {public override object Load(XamlReader reader,IServiceProvider services)=>null;public override XamlReader Save(object value,IServiceProvider services)=>null;}
public class XmlFixture:System.Xml.Serialization.IXmlSerializable {public System.Xml.Schema.XmlSchema GetSchema()=>null;public void ReadXml(System.Xml.XmlReader reader){}public void WriteXml(System.Xml.XmlWriter writer){} }
public class ScopeFixture:INameScope {public object FindName(string name)=>null;public void RegisterName(string name,object scopedElement){}public void UnregisterName(string name){} }
