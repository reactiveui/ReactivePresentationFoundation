using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
namespace XamlMemberParityV43;
public static class MemberParityCases
{
    public static Dictionary<string, object> Run()
    {
        var r = new Dictionary<string, object>();
        var c = new XamlSchemaContext(); _=new Hidden();
        var t = c.GetXamlType(typeof(Fixture));
        void Case(string name, Func<object> action) { try { r.Add(name, action()); } catch (Exception e) { r.Add(name, Error(e)); } }
        Case("ctor.unknown.nullname", () => new XamlMember(null, t, false));
        Case("ctor.unknown.nulltype", () => new XamlMember("A", null, false));
        Case("ctor.property.null", () => new XamlMember((PropertyInfo)null, c));
        Case("ctor.property.context", () => new XamlMember(typeof(Fixture).GetProperty("Value"), null));
        Case("ctor.event.null", () => new XamlMember((EventInfo)null, c));
        Case("ctor.event.context", () => new XamlMember(typeof(Fixture).GetEvent("Changed"), null));
        var get = typeof(Fixture).GetMethod("GetAttached"); var set = typeof(Fixture).GetMethod("SetAttached"); var add = typeof(Fixture).GetMethod("AddAttached");
        Case("ctor.attached.nullcontext", () => new XamlMember("A", get, set, null));
        Case("ctor.attached.noaccessor", () => new XamlMember("A", null, null, c));
        Case("ctor.attached.nullname", () => new XamlMember(null, get, set, c));
        Case("ctor.attachedevent.nulladder", () => new XamlMember("A", null, c));
        Case("ctor.attachedevent.nullcontext", () => new XamlMember("A", add, null));
        Case("ctor.attachedevent.nullname", () => new XamlMember(null, add, c));
        foreach (var name in new[] { "NoArgs", "VoidGetter", "TwoArgs", "GetAttached", "NonstaticGetter", "RefGetter" })
        { var m = typeof(Fixture).GetMethod(name); Case("getter."+name, () => Snapshot(new XamlMember("A", m, null, c))); }
        foreach (var name in new[] { "NoArgs", "GetAttached", "SetAttached", "ReturningSetter", "NonstaticSetter", "RefSetter" })
        { var m = typeof(Fixture).GetMethod(name); Case("setter."+name, () => Snapshot(new XamlMember("A", null, m, c))); Case("adder."+name, () => Snapshot(new XamlMember("A", m, c))); }
        foreach (var p in typeof(Fixture).GetProperties(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
        { Case("property."+p.Name, () => Snapshot(new XamlMember(p, c))); }
        Case("event", () => Snapshot(new XamlMember(typeof(Fixture).GetEvent("Changed"), c)));
        Case("attached.both", () => Snapshot(new XamlMember("A", get, set, c)));
        Case("attached.mismatched", () => Snapshot(new XamlMember("A", get, typeof(Fixture).GetMethod("AddAttached"), c)));
        Case("attached.event", () => Snapshot(new XamlMember("A", add, c)));
        foreach (var name in new[] { "", "A", "A.B", "_A", "A:B", "1A", "Äbc", "A-B", "A B", "A\u0301", "a+b" })
        { Case("name."+name, () => new XamlMember(name,t,false).IsNameValid); }
        Case("unknown", () => Snapshot(new XamlMember("Missing",t,false)));
        Case("unknown.attached", () => Snapshot(new XamlMember("Missing",t,true)));
        Case("visibility.privateowner", () => Snapshot(new XamlMember(typeof(Hidden).GetProperty("Value"),c)));
        Case("supplied.invoker", () => { var inv = new CustomInvoker(); return ReferenceEquals(new XamlMember(typeof(Fixture).GetProperty("Value"),c,inv).Invoker,inv) && ReferenceEquals(new XamlMember(typeof(Fixture).GetEvent("Changed"),c,inv).Invoker,inv) && ReferenceEquals(new XamlMember("A",get,set,c,inv).Invoker,inv) && ReferenceEquals(new XamlMember("A",add,c,inv).Invoker,inv); });
        Case("equality", () => { var a=new XamlMember(typeof(Fixture).GetProperty("Value"),c); var b=new XamlMember(typeof(Fixture).GetProperty("Value"),new XamlSchemaContext()); var u=new XamlMember("Value",t,false); return new object[]{a==b,a!=b,a.Equals((object)b),a.Equals((XamlMember)null),a.Equals("x"),a==u,a.GetHashCode()==b.GetHashCode(),(XamlMember)null==(XamlMember)null,(XamlMember)null==a,a==(XamlMember)null,a!=u}; });
        Case("directive.nullnamespace", () => Snapshot(new XamlDirective(null,"A")));
        Case("directive.nullname", () => Snapshot(new XamlDirective("urn:a",null)));
        Case("directive.nullnamespaces", () => new XamlDirective(null,"A",t,null,AllowedMemberLocations.Any));
        Case("directive.nulltype", () => new XamlDirective(new[]{"urn:a"},"A",null,null,AllowedMemberLocations.Any));
        Case("directive.nullname.known", () => Snapshot(new XamlDirective(new[]{"urn:a"},null,t,null,AllowedMemberLocations.Any)));
        Case("directive.empty", () => Snapshot(new XamlDirective(Array.Empty<string>(),"A",t,null,(AllowedMemberLocations)17)));
        Case("directive.nullentry", () => Snapshot(new XamlDirective(new string[]{null,"urn:b"},"A",t,null,AllowedMemberLocations.None)));
        Case("directive.unknown", () => Snapshot(new XamlDirective("urn:a","A")));
        Case("directive.known", () => Snapshot(new XamlDirective(new[]{"urn:a","urn:b"},"A",t,new XamlValueConverter<TypeConverter>(typeof(StringConverter),null),AllowedMemberLocations.Attribute)));
        Case("directive.snapshot", () => { var ns=new List<string>{"urn:a","urn:b"}; var d=new XamlDirective(ns,"A",t,null,AllowedMemberLocations.Any); ns[0]="changed"; var a=new XamlDirective(new[]{"urn:a","urn:b"},"A",t,null,AllowedMemberLocations.None); var rev=new XamlDirective(new[]{"urn:b","urn:a"},"A",t,null,AllowedMemberLocations.Any); return new object[]{d.GetXamlNamespaces().ToArray(),d.GetXamlNamespaces().IsReadOnly,d==a,d==rev,d==new XamlDirective("urn:a","A"),d.GetHashCode()==a.GetHashCode(),d.ToString()}; });
        foreach (bool unknown in new[]{true,false})
        foreach (bool nulls in new[]{true,false})
        { Case($"override.{unknown}.{nulls}", () => { var m=new OverrideMember(t,unknown,nulls); var a=Snapshot(m); var b=Snapshot(m); _=m.Invoker.UnderlyingGetter; _=m.Invoker.UnderlyingGetter; _=m.Invoker.UnderlyingSetter; _=m.Invoker.UnderlyingSetter; return new object[]{a,b,m.Calls}; }); }
        Case("override.throwretry", () => { var m=new OverrideMember(t,false,true){Throw=true}; var a=new List<object>(); for(int i=0;i<3;i++) { try{a.Add(m.IsAmbient);}catch(Exception e){a.Add(Error(e));} } a.Add(m.Calls);return a; });
        Case("provider", () => { var m=new ProviderMember(t,new AttributeProvider(new AmbientAttribute(),new TypeConverterAttribute(typeof(StringConverter)),new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden),new DependsOnAttribute("Value"),new MarkupExtensionBracketCharactersAttribute('(',')'))); return new object[]{Snapshot(m),Snapshot(m),m.Provider.Calls}; });
        Case("provider.duplicate", () => Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute(typeof(StringConverter)),new TypeConverterAttribute(typeof(Int32Converter))))));
        Case("provider.brackets.duplicate", () => Snapshot(new ProviderMember(t,new AttributeProvider(new MarkupExtensionBracketCharactersAttribute('(',')'),new MarkupExtensionBracketCharactersAttribute('(',']')))));
        Case("invoke.property", () => { var f=new Fixture(); var m=new XamlMember(typeof(Fixture).GetProperty("Value"),c);m.Invoker.SetValue(f,"changed");return new object[]{m.Invoker.GetValue(f),m.Invoker.UnderlyingGetter.Name,m.Invoker.UnderlyingSetter.Name}; });
        Case("invoke.attached", () => { var f=new Fixture(); var m=new XamlMember("A",get,set,c);m.Invoker.SetValue(f,"attached");return m.Invoker.GetValue(f); });
        Case("directive.string", () => Snapshot(new XamlDirective(new[]{"urn:a"},"A",XamlLanguage.String,null,AllowedMemberLocations.Any)));
        Case("protected.base", () => new BaseProbe(t).Read());
        Case("protected.directive", () => new DirectiveProbe().Read());
        Case("inherited.property", () => Snapshot(new XamlMember(typeof(Derived).GetProperty("Inherited"),c)));
        Case("inherited.event", () => Snapshot(new XamlMember(typeof(Derived).GetEvent("InheritedEvent"),c)));
        Case("inherited.method", () => Snapshot(new XamlMember("A",typeof(Derived).GetMethod("InheritedGetter"),null,c)));
        Case("equality.kinds", () => { var a=new XamlMember("A",t,false);return new object[]{a==new XamlMember("A",t,true),a==new XamlMember("B",t,false),a==new XamlMember("A",XamlLanguage.String,false),a==new XamlDirective("urn:a","A"),a.Equals(a),a.Equals((object)null)}; });
        foreach (string key in new[]{"unknown","ambient","event","readOnly","writeOnly","readPublic","writePublic","type","target","invoker","underlying","getter","setter","provider","converter","serializer","loader","depends","brackets"})
        {
            Case("retry."+key,()=> {var m=new RetryMember(t,key);var rows=new List<object>();for(int i=0;i<3;i++){try{rows.Add(m.Evaluate(key));}catch(Exception e){rows.Add(Error(e));}}rows.Add(m.Calls);return rows;});
        }
        foreach(bool nulls in new[]{false,true})
            Case("accessor.override."+nulls,()=>{var m=new AccessorMember(t,nulls);return new object[]{m.Invoker.UnderlyingGetter?.Name,m.Invoker.UnderlyingGetter?.Name,m.Invoker.UnderlyingSetter?.Name,m.Invoker.UnderlyingSetter?.Name,m.Calls};});
        Case("provider.serializer",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new ValueSerializerAttribute(typeof(TestSerializer))))));
        Case("provider.loader",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new XamlDeferLoadAttribute(typeof(TestLoader),typeof(string))))));
        Case("provider.serializer.string",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new ValueSerializerAttribute(typeof(TestSerializer).AssemblyQualifiedName)))));
        Case("provider.loader.string",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new XamlDeferLoadAttribute(typeof(TestLoader).AssemblyQualifiedName,typeof(string).AssemblyQualifiedName)))));
        Case("provider.converter.empty",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute("")))));
        Case("provider.converter.null",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute((string)null)))));
        Case("provider.converter.short",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute(typeof(LocalConverter).FullName)))));
        Case("provider.converter.malformed",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute("System.String[")))));
        Case("provider.converter.missingassembly",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new TypeConverterAttribute("Missing.Type, MissingAssembly")))));
        Case("provider.serializer.missing",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new ValueSerializerAttribute("Missing.Type")))));
        Case("provider.loader.missing",()=>Snapshot(new ProviderMember(t,new AttributeProvider(new XamlDeferLoadAttribute("Missing.Type","System.String")))));
        Case("directive.nullname.identity",()=>{var a=new XamlDirective("urn:a",null);var b=new XamlDirective("urn:a",null);return new object[]{a.Name,a.ToString(),a==b,a.GetHashCode()==b.GetHashCode()};});
        foreach(string name in new[]{"A0","A\u200c","A\u200d","A\u00b7","A\u203f","A\u2040","A\u02d0","A\u2028","\u2160A","A\u2160","\u05d0\u05b0","A\u0903","𐐀","A𐐀"})Case("name.extra."+name,()=>new XamlMember(name,t,false).IsNameValid);
        Case("directive.overridenamespaces",()=>{var a=new DirectiveNamespaces();return new object[]{a.GetXamlNamespaces().ToArray(),a.PreferredXamlNamespace,a.ToString(),a==new XamlDirective("urn:original","A"),a.GetHashCode()==new XamlDirective("urn:original","A").GetHashCode()};});
        Case("cache.concurrent",()=>{using var m=new RaceMember(t);XamlType a=null,b=null;var ta=new Thread(()=>a=m.Type);var tb=new Thread(()=>b=m.Type);ta.Start();tb.Start();ta.Join();tb.Join();return new object[]{ReferenceEquals(a,XamlLanguage.String),ReferenceEquals(b,XamlLanguage.String),m.Calls};});
        Case("reflection.method.nullreturn.setter",()=>{var m=new XamlMember("A",null,new MethodAdapter(set),c);return new object[]{TypeName(m.Type),TypeName(m.TargetType),m.IsUnknown,m.Invoker.UnderlyingSetter.Name};});
        Case("reflection.method.nullreturn.getter",()=>{var m=new XamlMember("A",new MethodAdapter(get),null,c);return new object[]{TypeName(m.Type),TypeName(m.TargetType),m.IsUnknown,m.Invoker.UnderlyingGetter.Name};});
        Case("reflection.raw.noargs",()=>Snapshot(new RawMember(t,typeof(Fixture).GetMethod("NoArgs"),true)));
        Case("reflection.raw.field",()=>Snapshot(new RawMember(t,typeof(Fixture).GetField("Field"),false)));
        Case("protected.base.instance",()=>new BaseProbe(t,false).Read());
        foreach(string attr in new[]{"converter","serializer","loader","depends","brackets","visibility"})Case("provider.wrong."+attr,()=>{var m=new GenericProviderMember(t,new WrongProvider());return attr switch{"converter"=>Converter(m.TypeConverter),"serializer"=>Converter(m.ValueSerializer),"loader"=>Converter(m.DeferringLoader),"depends"=>m.DependsOn.Count,"brackets"=>m.MarkupExtensionBracketCharacters?.Count,_=>(int)m.SerializationVisibility};});
        Case("attributes.duplicate.converter",()=>{var p=MakeDuplicateProperty(typeof(TypeConverterAttribute),new object[]{typeof(StringConverter)},new object[]{typeof(Int32Converter)});return Snapshot(new XamlMember(p,c));});
        Case("attributes.duplicate.serializer",()=>{var p=MakeDuplicateProperty(typeof(ValueSerializerAttribute),new object[]{typeof(TestSerializer)},new object[]{typeof(DateTimeValueSerializer)});return Snapshot(new XamlMember(p,c));});
        Case("ctor.malformed.declaring",()=>Snapshot(new XamlMember("A",new MethodAdapter(get,true),null,c)));
        Case("provider.overrides.reflection",()=>{var m=new PropertyProviderMember(typeof(Fixture).GetProperty("Attributed"),c,new AttributeProvider());return new object[]{Snapshot(m),Snapshot(m),m.Lookups,m.Provider.Calls};});
        Case("property.static",()=>Snapshot(new XamlMember(typeof(Fixture).GetProperty("Shared"),c)));
        Case("invoke.static",()=>{var m=new XamlMember(typeof(Fixture).GetProperty("Shared"),c);m.Invoker.SetValue(new Fixture(),"shared");return m.Invoker.GetValue(new Fixture());});
        Case("invoke.static.null",()=>new XamlMember(typeof(Fixture).GetProperty("Shared"),c).Invoker.GetValue(null));
        Case("invoke.indexer",()=>new XamlMember(typeof(Fixture).GetProperty("Item"),c).Invoker.GetValue(new Fixture()));
        Case("attached.constructor.accessorcache",()=>{var m=new AttachedOverride(c,false);return new object[]{m.Invoker.UnderlyingGetter?.Name,m.Invoker.UnderlyingSetter?.Name,m.Calls,m.DirectGetter()?.Name,m.DirectSetter()?.Name};});
        Case("attachedevent.constructor.accessorcache",()=>{var m=new AttachedOverride(c);return new object[]{m.Invoker.UnderlyingGetter?.Name,m.Invoker.UnderlyingSetter?.Name,m.Calls,m.DirectGetter()?.Name,m.DirectSetter()?.Name};});
        Case("unknown.nonnullmetadata.invoker",()=>{var m=new OverrideMember(t,true,false);var i=new XamlMemberInvoker(m);return new object[]{i.UnderlyingGetter?.Name,i.UnderlyingSetter?.Name,m.Calls};});
        Case("protected.known",()=>new KnownProbe(typeof(Fixture).GetProperty("Value"),c).Read());
        foreach(bool element in new[]{false,true})foreach(string attr in new[]{"converter","serializer","loader","depends","brackets","visibility"})Case($"provider.null.{element}.{attr}",()=>{var m=new GenericProviderMember(t,new NullProvider(element));return attr switch{"converter"=>Converter(m.TypeConverter),"serializer"=>Converter(m.ValueSerializer),"loader"=>Converter(m.DeferringLoader),"depends"=>m.DependsOn.Count,"brackets"=>m.MarkupExtensionBracketCharacters?.Count,_=>(int)m.SerializationVisibility};});
        return r;
    }
    static object[] Error(Exception e) => new object[]{e.GetType().FullName,(e as ArgumentException)?.ParamName,e.InnerException?.GetType().FullName};
    static string TypeName(XamlType t) => t?.UnderlyingType?.FullName ?? t?.Name;
    static object[] Converter<T>(XamlValueConverter<T> c) where T:class => c==null ? null : new object[]{c.ConverterType?.Name,TypeName(c.TargetType),c.Name};
    static Dictionary<string,object> Snapshot(XamlMember m) => new Dictionary<string,object> { ["name"]=m.Name,["valid"]=m.IsNameValid,["declaring"]=TypeName(m.DeclaringType),["target"]=TypeName(m.TargetType),["type"]=TypeName(m.Type),["unknown"]=m.IsUnknown,["attachable"]=m.IsAttachable,["directive"]=m.IsDirective,["event"]=m.IsEvent,["ambient"]=m.IsAmbient,["readOnly"]=m.IsReadOnly,["writeOnly"]=m.IsWriteOnly,["readPublic"]=m.IsReadPublic,["writePublic"]=m.IsWritePublic,["visibility"]=(int)m.SerializationVisibility,["depends"]=m.DependsOn.Select(x=>x.Name).ToArray(),["brackets"]=m.MarkupExtensionBracketCharacters?.OrderBy(x=>x.Key).Select(x=>$"{x.Key}{x.Value}").ToArray(),["converter"]=Converter(m.TypeConverter),["serializer"]=Converter(m.ValueSerializer),["loader"]=Converter(m.DeferringLoader),["underlying"]=m.UnderlyingMember?.Name,["namespaces"]=m.GetXamlNamespaces().ToArray(),["preferred"]=m.PreferredXamlNamespace,["text"]=m.ToString(),["invokerUnknown"]=ReferenceEquals(m.Invoker,XamlMemberInvoker.UnknownInvoker),["allowed"]=m is XamlDirective d?(int)d.AllowedLocation:null };
    public class CustomInvoker:XamlMemberInvoker { }
    public class LocalConverter:TypeConverter{}
    static PropertyInfo MakeDuplicateProperty(Type attributeType,object[] first,object[] second)
    {
        var a=System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("XamlMemberParity.Duplicate"+attributeType.Name),System.Reflection.Emit.AssemblyBuilderAccess.Run);
        var t=a.DefineDynamicModule("Module").DefineType("DuplicateFixture",TypeAttributes.Public);
        var p=t.DefineProperty("Value",PropertyAttributes.None,typeof(string),Type.EmptyTypes);
        var getter=t.DefineMethod("get_Value",MethodAttributes.Public|MethodAttributes.SpecialName|MethodAttributes.HideBySig,typeof(string),Type.EmptyTypes);
        var il=getter.GetILGenerator();il.Emit(System.Reflection.Emit.OpCodes.Ldnull);il.Emit(System.Reflection.Emit.OpCodes.Ret);p.SetGetMethod(getter);
        var ctor=attributeType.GetConstructor(new[]{typeof(Type)});
        p.SetCustomAttribute(new System.Reflection.Emit.CustomAttributeBuilder(ctor,first));p.SetCustomAttribute(new System.Reflection.Emit.CustomAttributeBuilder(ctor,second));
        return t.CreateType().GetProperty("Value");
    }
    public class GenericProviderMember:XamlMember
    {readonly ICustomAttributeProvider provider;public GenericProviderMember(XamlType t,ICustomAttributeProvider provider):base("Provided",t,false){this.provider=provider;}protected override bool LookupIsUnknown()=>false;protected override ICustomAttributeProvider LookupCustomAttributeProvider()=>provider;}
    public class WrongProvider:ICustomAttributeProvider
    {public object[] GetCustomAttributes(bool inherit)=>new object[]{new AmbientAttribute()};public object[] GetCustomAttributes(Type t,bool inherit)=>GetCustomAttributes(inherit);public bool IsDefined(Type t,bool inherit)=>true;}
    public class PropertyProviderMember:XamlMember
    {public AttributeProvider Provider;public int Lookups;public PropertyProviderMember(PropertyInfo p,XamlSchemaContext c,AttributeProvider provider):base(p,c){Provider=provider;}protected override ICustomAttributeProvider LookupCustomAttributeProvider(){Lookups++;return Provider;}}
    public class NullProvider:ICustomAttributeProvider
    {readonly bool element;public NullProvider(bool element){this.element=element;}public object[] GetCustomAttributes(bool inherit)=>element?new object[]{null}:null;public object[] GetCustomAttributes(Type t,bool inherit)=>GetCustomAttributes(inherit);public bool IsDefined(Type t,bool inherit)=>false;}
    public class KnownProbe:XamlMember
    {public KnownProbe(PropertyInfo p,XamlSchemaContext c):base(p,c){}public object Read()=>new object[]{base.LookupUnderlyingMember()?.Name,base.LookupUnderlyingGetter()?.Name,base.LookupUnderlyingSetter()?.Name,LookupIsUnknown()};}
    public class AttachedOverride:XamlMember
    {
        public Dictionary<string,int> Calls=new();
        public AttachedOverride(XamlSchemaContext c,bool evt):base("A",evt?null:typeof(Fixture).GetMethod("GetAttached"),evt?typeof(Fixture).GetMethod("AddAttached"):typeof(Fixture).GetMethod("SetAttached"),c){}
        public AttachedOverride(XamlSchemaContext c):base("A",typeof(Fixture).GetMethod("AddAttached"),c){}
        protected override MethodInfo LookupUnderlyingGetter(){Calls["get"]=Calls.GetValueOrDefault("get")+1;return typeof(Fixture).GetProperty("Value").GetMethod;}
        protected override MethodInfo LookupUnderlyingSetter(){Calls["set"]=Calls.GetValueOrDefault("set")+1;return typeof(Fixture).GetProperty("Value").SetMethod;}
        public MethodInfo DirectGetter()=>base.LookupUnderlyingGetter();public MethodInfo DirectSetter()=>base.LookupUnderlyingSetter();
    }
    public class MethodAdapter:MethodInfo
    {
        readonly MethodInfo method;readonly bool nullDeclaring;public MethodAdapter(MethodInfo method,bool nullDeclaring=false){this.method=method;this.nullDeclaring=nullDeclaring;}
        public override Type ReturnType=>null;
        public override ICustomAttributeProvider ReturnTypeCustomAttributes=>method.ReturnTypeCustomAttributes;
        public override string Name=>method.Name;
        public override Type DeclaringType=>nullDeclaring?null:method.DeclaringType;
        public override Type ReflectedType=>method.ReflectedType;
        public override MethodAttributes Attributes=>method.Attributes;
        public override RuntimeMethodHandle MethodHandle=>method.MethodHandle;
        public override MethodInfo GetBaseDefinition()=>this;
        public override MethodImplAttributes GetMethodImplementationFlags()=>method.GetMethodImplementationFlags();
        public override ParameterInfo[] GetParameters()=>method.GetParameters();
        public override object Invoke(object obj,BindingFlags invokeAttr,Binder binder,object[] parameters,System.Globalization.CultureInfo culture)=>method.Invoke(obj,invokeAttr,binder,parameters,culture);
        public override object[] GetCustomAttributes(bool inherit)=>method.GetCustomAttributes(inherit);
        public override object[] GetCustomAttributes(Type type,bool inherit)=>method.GetCustomAttributes(type,inherit);
        public override bool IsDefined(Type type,bool inherit)=>method.IsDefined(type,inherit);
        public override IList<CustomAttributeData> GetCustomAttributesData()=>method.GetCustomAttributesData();
    }
    public class RawMember:XamlMember
    {readonly MemberInfo member;public RawMember(XamlType t,MemberInfo member,bool attach):base("Raw",t,attach){this.member=member;}protected override bool LookupIsUnknown()=>false;protected override MemberInfo LookupUnderlyingMember()=>member;}
    public class DirectiveNamespaces:XamlDirective
    {public DirectiveNamespaces():base("urn:original","A"){}public override IList<string> GetXamlNamespaces()=>new[]{"urn:overridden"};}
    public sealed class RaceMember:XamlMember,IDisposable
    {
        readonly System.Threading.CountdownEvent gate=new(2);public int Calls;public RaceMember(XamlType t):base("Race",t,false){}
        protected override bool LookupIsUnknown()=>false;
        public void Dispose()=>gate.Dispose();
        protected override XamlType LookupType(){Interlocked.Increment(ref Calls);gate.Signal();if(!gate.Wait(TimeSpan.FromSeconds(10)))throw new InvalidOperationException("Concurrent lookup did not enter.");return XamlLanguage.String;}
    }
    public class AccessorMember:XamlMember
    {
        readonly bool nulls;public Dictionary<string,int> Calls=new();public AccessorMember(XamlType t,bool nulls):base("Accessor",t,false){this.nulls=nulls;}
        protected override bool LookupIsUnknown()=>false;
        protected override XamlMemberInvoker LookupInvoker()=>new XamlMemberInvoker(this);
        protected override MemberInfo LookupUnderlyingMember()=>typeof(Fixture).GetProperty("Value");
        protected override MethodInfo LookupUnderlyingGetter(){Calls["get"]=Calls.GetValueOrDefault("get")+1;return nulls?null:typeof(Fixture).GetProperty("Value").GetMethod;}
        protected override MethodInfo LookupUnderlyingSetter(){Calls["set"]=Calls.GetValueOrDefault("set")+1;return nulls?null:typeof(Fixture).GetProperty("Value").SetMethod;}
    }
    public class RetryMember:XamlMember
    {
        readonly string key;public Dictionary<string,int> Calls=new();public RetryMember(XamlType t,string key):base("Retry",t,true){this.key=key;}
        T Hit<T>(string name,T value){Calls[name]=Calls.GetValueOrDefault(name)+1;if(name==key&&Calls[name]==1)throw new InvalidOperationException();return value;}
        protected override bool LookupIsUnknown()=>Hit("unknown",false);
        protected override bool LookupIsAmbient()=>Hit("ambient",true);
        protected override bool LookupIsEvent()=>Hit("event",true);
        protected override bool LookupIsReadOnly()=>Hit("readOnly",true);
        protected override bool LookupIsWriteOnly()=>Hit("writeOnly",true);
        protected override bool LookupIsReadPublic()=>Hit("readPublic",true);
        protected override bool LookupIsWritePublic()=>Hit("writePublic",true);
        protected override XamlType LookupType()=>Hit<XamlType>("type",null);
        protected override XamlType LookupTargetType()=>Hit<XamlType>("target",null);
        protected override XamlMemberInvoker LookupInvoker()=>Hit("invoker",new XamlMemberInvoker(this));
        protected override MemberInfo LookupUnderlyingMember()=>Hit<MemberInfo>("underlying",key is "getter" or "setter"?typeof(Fixture).GetProperty("Value"):null);
        protected override MethodInfo LookupUnderlyingGetter()=>Hit<MethodInfo>("getter",null);
        protected override MethodInfo LookupUnderlyingSetter()=>Hit<MethodInfo>("setter",null);
        protected override ICustomAttributeProvider LookupCustomAttributeProvider()=>Hit<ICustomAttributeProvider>("provider",null);
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter()=>Hit<XamlValueConverter<TypeConverter>>("converter",null);
        protected override XamlValueConverter<ValueSerializer> LookupValueSerializer()=>Hit<XamlValueConverter<ValueSerializer>>("serializer",null);
        protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()=>Hit<XamlValueConverter<XamlDeferringLoader>>("loader",null);
        protected override IList<XamlMember> LookupDependsOn()=>Hit<IList<XamlMember>>("depends",null);
        protected override IReadOnlyDictionary<char,char> LookupMarkupExtensionBracketCharacters()=>Hit<IReadOnlyDictionary<char,char>>("brackets",null);
        public object Evaluate(string name)=>name switch {"unknown"=>IsUnknown,"ambient"=>IsAmbient,"event"=>IsEvent,"readOnly"=>IsReadOnly,"writeOnly"=>IsWriteOnly,"readPublic"=>IsReadPublic,"writePublic"=>IsWritePublic,"type"=>TypeName(Type),"target"=>TypeName(TargetType),"invoker"=>ReferenceEquals(Invoker,XamlMemberInvoker.UnknownInvoker),"underlying"=>UnderlyingMember?.Name,"getter"=>Invoker.UnderlyingGetter?.Name,"setter"=>Invoker.UnderlyingSetter?.Name,"provider"=>(int)SerializationVisibility,"converter"=>Converter(TypeConverter),"serializer"=>Converter(ValueSerializer),"loader"=>Converter(DeferringLoader),"depends"=>DependsOn.Count,"brackets"=>MarkupExtensionBracketCharacters?.Count,_=>throw new InvalidOperationException()};
    }
    public class BaseProbe:XamlMember
    {
        public BaseProbe(XamlType t,bool attach=true):base("Base",t,attach){}
        public object Read()=>new object[]{LookupIsAmbient(),LookupIsEvent(),LookupIsReadOnly(),LookupIsReadPublic(),LookupIsUnknown(),LookupIsWriteOnly(),LookupIsWritePublic(),LookupDependsOn()?.Count,LookupCustomAttributeProvider()?.GetType().Name,LookupUnderlyingMember()?.Name,LookupUnderlyingGetter()?.Name,LookupUnderlyingSetter()?.Name,LookupInvoker()?.GetType().Name,Converter(LookupTypeConverter()),Converter(LookupValueSerializer()),Converter(LookupDeferringLoader()),TypeName(LookupTargetType()),TypeName(LookupType()),LookupMarkupExtensionBracketCharacters()?.Count};
    }
    public class DirectiveProbe:XamlDirective
    {
        public DirectiveProbe():base(new[]{"urn:a"},"A",XamlLanguage.String,null,AllowedMemberLocations.Any){}
        public object Read()=>new object[]{LookupIsAmbient(),LookupIsEvent(),LookupIsReadOnly(),LookupIsReadPublic(),LookupIsUnknown(),LookupIsWriteOnly(),LookupIsWritePublic(),LookupDependsOn()?.Count,LookupCustomAttributeProvider()?.GetType().Name,LookupUnderlyingMember()?.Name,LookupUnderlyingGetter()?.Name,LookupUnderlyingSetter()?.Name,ReferenceEquals(LookupInvoker(),XamlMemberInvoker.UnknownInvoker),Converter(LookupTypeConverter()),Converter(LookupDeferringLoader()),TypeName(LookupTargetType()),TypeName(LookupType())};
    }
    public class BaseFixture
    {
        [Ambient,TypeConverter(typeof(Int32Converter)),DependsOn("Value")]public virtual int Inherited {get;set;}
        public string Value {get;set;}
        [TypeConverter(typeof(Int32Converter))]public virtual event EventHandler InheritedEvent {add{}remove{}}
        [Ambient]public virtual string InheritedGetter(Fixture target)=>target.Value;
    }
    public class Derived:BaseFixture
    {
        public override int Inherited {get;set;}
        public override event EventHandler InheritedEvent {add{}remove{}}
        public override string InheritedGetter(Fixture target)=>target.Value;
    }
    public class Fixture
    {
        public string Value {get;set;}="start";
        public string Field;
        public string this[int index] {get=>Value;set=>Value=value;}
        public static string Shared {get;set;}
        public string ReadOnly => Value;
        public string WriteOnly {set{Value=value;}}
        public string PrivateGet {private get;set;}
        public string PrivateSet {get;private set;}
        private string Private {get;set;}
        public event EventHandler Changed {add{} remove{}}
        [Ambient,DependsOn("Value"),DependsOn("Missing"),DependsOn("ReadOnly"),DesignerSerializationVisibility(DesignerSerializationVisibility.Content),MarkupExtensionBracketCharacters('(',')'),MarkupExtensionBracketCharacters('[',']'),TypeConverter(typeof(Int32Converter))]
        public int Attributed {get;set;}
        [TypeConverter("System.ComponentModel.Int32Converter, System.ComponentModel.TypeConverter")]
        public int StringConverter {get;set;}
        [ValueSerializer(typeof(TestSerializer))] public string Serialized {get;set;}
        [XamlDeferLoad(typeof(TestLoader),typeof(string))] public string Deferred {get;set;}
        [TypeConverter("No.Such.Converter, MissingAssembly")] public string BadConverter {get;set;}
        [ValueSerializer("XamlMemberParityV43.MemberParityCases+TestSerializer, XamlMemberParity.CanonicalCaller")] public string SerializedString {get;set;}
        [XamlDeferLoad("XamlMemberParityV43.MemberParityCases+TestLoader, XamlMemberParity.CanonicalCaller","System.String")] public string DeferredString {get;set;}
        [TypeConverter("XamlMemberParityV43.MemberParityCases+LocalConverter")] public string ShortConverter {get;set;}
        [TypeConverter("System.ComponentModel.Int32Converter")] public int ShortBclConverter {get;set;}
        [TypeConverter("")] public string EmptyConverter {get;set;}
        [TypeConverter((string)null)] public string NullConverter {get;set;}
        [ValueSerializer((string)null)] public string NullSerializer {get;set;}
        [TypeConverter("Missing.Type, MissingAssembly, PublicKeyToken=123")] public string BadTokenConverter {get;set;}
        [TypeConverter("Missing.Type, MissingAssembly, Version=bad")] public string BadVersionConverter {get;set;}
        [TypeConverter("Missing.Type, /tmp/not.dll")] public string BadPathConverter {get;set;}
        public static string GetAttached(Fixture target)=>target.Value;
        public static void SetAttached(Fixture target,string value)=>target.Value=value;
        public static void AddAttached(Fixture target,EventHandler handler){}
        public static void NoArgs(){}
        public static void VoidGetter(Fixture target){}
        public static string TwoArgs(Fixture target,string a)=>a;
        public string NonstaticGetter(Fixture target)=>target.Value;
        public void NonstaticSetter(Fixture target,string value)=>target.Value=value;
        public static string ReturningSetter(Fixture target,string value)=>value;
        public static string RefGetter(ref Fixture target)=>target.Value;
        public static void RefSetter(ref Fixture target,string value)=>target.Value=value;
    }
    class Hidden { public string Value {get;set;} }
    public class TestSerializer:ValueSerializer{}
    public class TestLoader:XamlDeferringLoader { public override object Load(XamlReader r,IServiceProvider p)=>null;public override XamlReader Save(object v,IServiceProvider p)=>null; }
    public class OverrideMember:XamlMember
    {
        public Dictionary<string,int> Calls=new();readonly bool unknown,nulls;public bool Throw;
        public OverrideMember(XamlType t,bool unknown,bool nulls):base("Override",t,true){this.unknown=unknown;this.nulls=nulls;}
        T Hit<T>(string key,T value){Calls[key]=Calls.GetValueOrDefault(key)+1;if(Throw){Throw=false;throw new InvalidOperationException();}return value;}
        protected override bool LookupIsUnknown()=>Hit("unknown",unknown);
        protected override bool LookupIsAmbient()=>Hit("ambient",true);
        protected override bool LookupIsEvent()=>Hit("event",true);
        protected override bool LookupIsReadOnly()=>Hit("readOnly",true);
        protected override bool LookupIsWriteOnly()=>Hit("writeOnly",true);
        protected override bool LookupIsReadPublic()=>Hit("readPublic",false);
        protected override bool LookupIsWritePublic()=>Hit("writePublic",false);
        protected override XamlType LookupType()=>Hit("type",nulls?null:XamlLanguage.String);
        protected override XamlType LookupTargetType()=>Hit("target",nulls?null:XamlLanguage.String);
        protected override XamlMemberInvoker LookupInvoker()=>Hit("invoker",nulls?null:new CustomInvoker());
        protected override MemberInfo LookupUnderlyingMember()=>Hit<MemberInfo>("underlying",nulls?null:typeof(Fixture).GetProperty("Value"));
        protected override MethodInfo LookupUnderlyingGetter()=>Hit("getter",nulls?null:typeof(Fixture).GetProperty("Value").GetMethod);
        protected override MethodInfo LookupUnderlyingSetter()=>Hit("setter",nulls?null:typeof(Fixture).GetProperty("Value").SetMethod);
        protected override ICustomAttributeProvider LookupCustomAttributeProvider()=>Hit<ICustomAttributeProvider>("provider",null);
        protected override XamlValueConverter<TypeConverter> LookupTypeConverter()=>Hit("converter",nulls?null:new XamlValueConverter<TypeConverter>(typeof(StringConverter),null));
        protected override XamlValueConverter<ValueSerializer> LookupValueSerializer()=>Hit("serializer",nulls?null:new XamlValueConverter<ValueSerializer>(typeof(TestSerializer),null));
        protected override XamlValueConverter<XamlDeferringLoader> LookupDeferringLoader()=>Hit("loader",nulls?null:new XamlValueConverter<XamlDeferringLoader>(typeof(TestLoader),null));
        protected override IList<XamlMember> LookupDependsOn()=>Hit<IList<XamlMember>>("depends",nulls?null:new List<XamlMember>{new XamlMember("Value",DeclaringType,false)});
        protected override IReadOnlyDictionary<char,char> LookupMarkupExtensionBracketCharacters()=>Hit<IReadOnlyDictionary<char,char>>("brackets",nulls?null:new Dictionary<char,char>{{'(',')'}});
    }
    public sealed class AttributeProvider:ICustomAttributeProvider
    { readonly object[] attrs;public Dictionary<string,int> Calls=new();public AttributeProvider(params object[] attrs){this.attrs=attrs;} public object[] GetCustomAttributes(bool inherit){Calls["all"]=Calls.GetValueOrDefault("all")+1;return attrs;}public object[] GetCustomAttributes(Type t,bool inherit){Calls[t.Name]=Calls.GetValueOrDefault(t.Name)+1;return attrs.Where(t.IsInstanceOfType).ToArray();}public bool IsDefined(Type t,bool inherit){Calls["defined."+t.Name]=Calls.GetValueOrDefault("defined."+t.Name)+1;return attrs.Any(t.IsInstanceOfType);} }
    public sealed class ProviderMember:XamlMember
    { public AttributeProvider Provider;public ProviderMember(XamlType t,AttributeProvider p):base("Provided",t,false){Provider=p;}protected override bool LookupIsUnknown()=>false;protected override ICustomAttributeProvider LookupCustomAttributeProvider()=>Provider; }
}
