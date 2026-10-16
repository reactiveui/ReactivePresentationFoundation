using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Reflection.Emit;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

[assembly: XmlnsDefinition("urn:context:a", "ContextFixture")]
[assembly: XmlnsDefinition("urn:context:b", "ContextFixture")]
[assembly: XmlnsPrefix("urn:context:a", "long")]
[assembly: XmlnsCompatibleWith("urn:context:old", "urn:context:a")]
[assembly: XmlnsCompatibleWith("urn:context:older", "urn:context:old")]
[assembly: XmlnsDefinition("urn:context:forward", "System", AssemblyName = "System.Private.CoreLib")]

public static class ContextParityCases
{
    public static Dictionary<string,object> Run()
    {
        var rows = new Dictionary<string,object>();
        void Add(string n, Func<object> f) { try { rows[n]=f(); } catch(Exception e) { rows[n]=new {error=e.GetType().FullName,param=(e as ArgumentException)?.ParamName}; } }
        Assembly own=typeof(ContextFixture.Widget).Assembly;
        var c=new ContextAccess(new[]{own,typeof(string).Assembly,typeof(XamlLanguage).Assembly});
        var empty=new ContextAccess(Array.Empty<Assembly>());
        var defaults=new ContextAccess();
        Add("settings.defaults",()=>new object[]{defaults.FullyQualifyAssemblyNamesInClrNamespaces,defaults.SupportMarkupExtensionsWithDuplicateArity,defaults.ReferenceAssemblies});
        var settings=new XamlSchemaContextSettings{FullyQualifyAssemblyNamesInClrNamespaces=true,SupportMarkupExtensionsWithDuplicateArity=true};
        var refs=new List<Assembly>{own};var snapshot=new ContextAccess(refs,settings);refs.Clear();settings.FullyQualifyAssemblyNamesInClrNamespaces=false;settings.SupportMarkupExtensionsWithDuplicateArity=false;
        Add("settings.snapshot",()=>new object[]{snapshot.ReferenceAssemblies.Count,snapshot.FullyQualifyAssemblyNamesInClrNamespaces,snapshot.SupportMarkupExtensionsWithDuplicateArity});
        Add("settings.readonly",()=>{snapshot.ReferenceAssemblies.Clear();return false;});
        foreach(var pair in new[]{("null",(string)null),("unknown","urn:absent"),("xaml",XamlLanguage.Xaml2006Namespace),("xml",XamlLanguage.Xml1998Namespace),("mapped","urn:context:a"),("old","urn:context:old"),("older","urn:context:older"),("clr","clr-namespace:ContextFixture;assembly="+own.GetName().Name),("local","clr-namespace:ContextFixture")})
        {
            Add("prefix."+pair.Item1,()=>c.GetPreferredPrefix(pair.Item2));
            Add("compat."+pair.Item1,()=>new object[]{c.TryGetCompatibleXamlNamespace(pair.Item2,out string compatible),compatible});
            Add("types."+pair.Item1,()=>c.GetAllXamlTypes(pair.Item2).Select(x=>x.Name).Order().ToArray());
        }
        foreach(string ns in new[]{"clr-namespace:Xml.Long;assembly=Unused","clr-namespace:X;assembly=Unused","clr-namespace:;assembly=Unused","clr-namespace:One..Two;assembly=Unused","clr-namespace:NoAssembly","clr-namespace:System;wrong=X","clr-namespace:System;assembly=","CLR-namespace:System;assembly=X",""}) Add("prefix.value."+ns,()=>c.GetPreferredPrefix(ns));
        Add("namespaces",()=>c.GetAllXamlNamespaces().Where(x=>x.StartsWith("urn:context:")).Order().ToArray());
        Add("namespaces.cache",()=>ReferenceEquals(c.GetAllXamlNamespaces(),c.GetAllXamlNamespaces()));
        Add("types.cache",()=>ReferenceEquals(c.GetAllXamlTypes("urn:context:a"),c.GetAllXamlTypes("urn:context:a")));
        Add("namespaces.readonly",()=>{((IList<string>)c.GetAllXamlNamespaces()).Clear();return false;});
        Add("types.readonly",()=>{c.GetAllXamlTypes("urn:context:a").Clear();return false;});
        Add("type.null",()=>c.GetXamlType((Type)null));
        Add("type.cache",()=>new[]{ReferenceEquals(c.GetXamlType(typeof(string)),c.GetXamlType(typeof(string))),ReferenceEquals(c.GetXamlType(typeof(string)),XamlLanguage.String),ReferenceEquals(c.GetXamlType(typeof(string)),new XamlSchemaContext().GetXamlType(typeof(string))),c.GetXamlType(typeof(string)).Equals(new XamlSchemaContext().GetXamlType(typeof(string)))});
        foreach(var name in new[]{"Widget","WidgetExtension","Box","Missing","Outer.Inner","Outer+Inner","Member","Property"}) Add("lookup.mapped."+name,()=>Type(c.Named("urn:context:a",name)));
        Add("lookup.generic",()=>Type(c.Named("urn:context:a","Box",c.GetXamlType(typeof(string)))));
        Add("lookup.generic.badarity",()=>Type(c.Named("urn:context:a","Box",c.GetXamlType(typeof(string)),c.GetXamlType(typeof(int)))));
        Add("lookup.generic.unknown",()=>Type(c.Named("urn:context:a","Box",new XamlType("urn:missing","Unknown",null,c))));
        Add("lookup.generic.nullitem",()=>c.Named("urn:context:a","Box",new XamlType[]{null}));
        Add("lookup.generic.open",()=>Type(c.Named("urn:context:a","Box",c.GetXamlType(typeof(List<>)))));
        Add("lookup.nullns",()=>c.Named(null,"Widget"));Add("lookup.nullname",()=>c.Named("urn:context:a",null));
        Add("lookup.forward",()=>Type(c.Named("urn:context:forward","String")));
        Add("lookup.clr",()=>Type(c.Named("clr-namespace:ContextFixture;assembly="+own.GetName().Name,"Widget")));
        Add("lookup.clr.local",()=>Type(c.Named("clr-namespace:ContextFixture","Widget")));
        Add("lookup.clr.emptyasm",()=>Type(c.Named("clr-namespace:ContextFixture;assembly=","Widget")));
        Add("lookup.clr.nested",()=>Type(c.Named("clr-namespace:ContextFixture;assembly="+own.GetName().Name,"Outer+Inner")));
        Add("lookup.clr.missing",()=>Type(c.Named("clr-namespace:System;assembly=This.Assembly.Does.Not.Exist","String")));
        Add("lookup.empty.direct",()=>Type(empty.GetXamlType(typeof(string))));
        Add("lookup.empty.named",()=>Type(empty.Named("clr-namespace:System;assembly=System.Private.CoreLib","String")));
        Add("lookup.empty.builtin",()=>ReferenceEquals(empty.Named(XamlLanguage.Xaml2006Namespace,"String"),XamlLanguage.String));
        Add("lookup.qualified.builtin",()=>new[]{ReferenceEquals(snapshot.Named(XamlLanguage.Xaml2006Namespace,"String"),XamlLanguage.String),snapshot.Named(XamlLanguage.Xaml2006Namespace,"String").PreferredXamlNamespace.Contains("Version=")});
        Add("typename.null",()=>c.GetXamlType((XamlTypeName)null));Add("typename.empty",()=>c.GetXamlType(new XamlTypeName()));
        Add("typename.nullname",()=>c.GetXamlType(new XamlTypeName("urn:x",null)));Add("typename.nullns",()=>c.GetXamlType(new XamlTypeName(null,"X")));
        Add("typename.generic",()=>Type(c.GetXamlType(new XamlTypeName("urn:context:a","Box",new[]{new XamlTypeName(XamlLanguage.Xaml2006Namespace,"String")}))));
        Add("typename.unknownarg",()=>Type(c.GetXamlType(new XamlTypeName("urn:context:a","Box",new[]{new XamlTypeName("urn:missing","Unknown")}))));
        Add("typename.nullarg",()=>{var n=new XamlTypeName("urn:context:a","Box");n.TypeArguments.Add(null);return c.GetXamlType(n);});
        foreach(string name in new[]{"String","Array","ArrayExtension","Null","NullExtension","Reference","ReferenceExtension","Static","StaticExtension","Type","TypeExtension","Member","Property","MemberDefinition","PropertyDefinition","Unknown"}) Add("language.lookup."+name,()=>Type(c.Named(XamlLanguage.Xaml2006Namespace,name)));
        Add("language.types",()=>XamlLanguage.AllTypes.Select(t=>new object[]{t.Name,TypeName(t.UnderlyingType),t.GetXamlNamespaces().Contains(XamlLanguage.Xaml2006Namespace)}).ToArray());
        Add("language.public.types",()=>new[]{XamlLanguage.Array,XamlLanguage.Member,XamlLanguage.Null,XamlLanguage.Property,XamlLanguage.Reference,XamlLanguage.Static,XamlLanguage.Type,XamlLanguage.String,XamlLanguage.Double,XamlLanguage.Int16,XamlLanguage.Int32,XamlLanguage.Int64,XamlLanguage.Boolean,XamlLanguage.XData,XamlLanguage.Object,XamlLanguage.Char,XamlLanguage.Single,XamlLanguage.Byte,XamlLanguage.Decimal,XamlLanguage.Uri,XamlLanguage.TimeSpan}.Select(t=>new object[]{Type(t),ReferenceEquals(t,c.Named(XamlLanguage.Xaml2006Namespace,t.Name))}).ToArray());
        Add("language.public.directives",()=>new[]{XamlLanguage.Arguments,XamlLanguage.AsyncRecords,XamlLanguage.Class,XamlLanguage.ClassModifier,XamlLanguage.Code,XamlLanguage.ConnectionId,XamlLanguage.FactoryMethod,XamlLanguage.FieldModifier,XamlLanguage.Initialization,XamlLanguage.Items,XamlLanguage.Key,XamlLanguage.Members,XamlLanguage.ClassAttributes,XamlLanguage.Name,XamlLanguage.PositionalParameters,XamlLanguage.Shared,XamlLanguage.Subclass,XamlLanguage.SynchronousMode,XamlLanguage.TypeArguments,XamlLanguage.Uid,XamlLanguage.UnknownContent,XamlLanguage.Base,XamlLanguage.Lang,XamlLanguage.Space}.Select(t=>t.Name).ToArray());
        Add("language.directives",()=>XamlLanguage.AllDirectives.Select(d=>new object[]{d.Name,d.PreferredXamlNamespace,TypeName(d.Type.UnderlyingType),d.TypeConverter?.ConverterType?.FullName,(int)d.AllowedLocation,d.IsUnknown,ReferenceEquals(d,c.GetXamlDirective(d.PreferredXamlNamespace,d.Name))}).ToArray());
        Add("language.types.readonly",()=>{((IList<XamlType>)XamlLanguage.AllTypes).Clear();return false;});Add("language.namespaces.readonly",()=>{XamlLanguage.XamlNamespaces.Clear();return false;});Add("language.xmlnamespaces.readonly",()=>{XamlLanguage.XmlNamespaces.Clear();return false;});Add("language.directives.readonly",()=>{((IList<XamlDirective>)XamlLanguage.AllDirectives).Clear();return false;});
        Add("directive.nullns",()=>c.GetXamlDirective(null,"Name"));Add("directive.nullname",()=>c.GetXamlDirective("urn:x",null));Add("directive.unknownns",()=>c.GetXamlDirective("urn:x","Name"));Add("directive.unknownname",()=>c.GetXamlDirective(XamlLanguage.Xaml2006Namespace,"unknown"));Add("directive.xmlunknown",()=>c.GetXamlDirective(XamlLanguage.Xml1998Namespace,"unknown"));
        Add("directive.wrongns",()=>new object[]{c.GetXamlDirective(XamlLanguage.Xml1998Namespace,"Name"),c.GetXamlDirective(XamlLanguage.Xaml2006Namespace,"base")});
        Add("type.namespaces",()=>c.GetXamlType(typeof(ContextFixture.Widget)).GetXamlNamespaces().ToArray());
        Add("type.namespaces.qualified",()=>snapshot.GetXamlType(typeof(ContextFixture.Widget)).GetXamlNamespaces().Select(x=>x.StartsWith("clr-namespace:")?x.Split(';')[0]+";qualified="+x.Contains("Version="):x).ToArray());
        Add("type.namespaces.builtin",()=>c.GetXamlType(typeof(string)).GetXamlNamespaces().ToArray());
        Add("type.namespaces.aliases",()=>new[]{c.GetXamlType(typeof(MemberDefinition)).Name,c.GetXamlType(typeof(PropertyDefinition)).Name});
        Add("constructors.settings",()=>new XamlSchemaContext(new XamlSchemaContextSettings{SupportMarkupExtensionsWithDuplicateArity=true}).SupportMarkupExtensionsWithDuplicateArity);
        Add("constructors.nulls",()=>new XamlSchemaContext((IEnumerable<Assembly>)null,(XamlSchemaContextSettings)null).ReferenceAssemblies);
        Add("type.referencekey",()=>ReferenceEquals(c.GetXamlType(typeof(string)),c.GetXamlType(new TypeDelegator(typeof(string)))));
        Add("type.namespaces.readonly",()=>{c.GetXamlType(typeof(ContextFixture.Widget)).GetXamlNamespaces().Clear();return false;});
        Add("lookup.array",()=>Type(c.Named("clr-namespace:System;assembly=System.Private.CoreLib","String[]")));
        Add("lookup.constraint",()=>Type(c.Named("urn:context:a","StructBox",c.GetXamlType(typeof(string)))));
        Add("lookup.extensiononly",()=>Type(c.Named("urn:context:a","Only")));
        Add("lookup.nonextension",()=>Type(c.Named("urn:context:a","Ordinary")));
        Add("lookup.extensiongeneric",()=>Type(c.Named("urn:context:a","Generic",c.GetXamlType(typeof(string)))));
        Add("lookup.clr.memberalias",()=>Type(c.Named("clr-namespace:System.Windows.Markup;assembly=System.Xaml","Member")));
        Add("lookup.clr.propertyalias",()=>Type(c.Named("clr-namespace:System.Windows.Markup;assembly=System.Xaml","Property")));
        Add("lookup.clr.noalias",()=>Type(c.Named("clr-namespace:System.Windows.Markup;assembly=System.Xaml","Unknown")));
        Add("lookup.argsnull",()=>Type(c.Named(XamlLanguage.Xaml2006Namespace,"String",(XamlType[])null)));
        Add("compat.repeat",()=>new object[]{c.TryGetCompatibleXamlNamespace("urn:context:old",out string first),first,c.TryGetCompatibleXamlNamespace("urn:context:old",out string second),second});
        Add("compat.empty.xaml",()=>new object[]{empty.TryGetCompatibleXamlNamespace(XamlLanguage.Xaml2006Namespace,out string ns),ns});
        Add("prefix.reserved",()=>c.GetPreferredPrefix("clr-namespace:X.M.L;assembly=X"));
        Add("resolve.invalid",()=>c.Resolve("X, InvalidAttribute=Y"));
        Add("resolve.default.exact",()=>defaults.Resolve(typeof(string).Assembly.FullName)?.GetName().Name);
        Add("converter.cache",()=>{var t=c.GetXamlType(typeof(string));var v=c.Converter<TypeConverter>(typeof(StringConverter),t);return new[]{ReferenceEquals(v,c.Converter<TypeConverter>(typeof(StringConverter),t)),ReferenceEquals(v,c.Converter<TypeConverter>(typeof(StringConverter),new XamlSchemaContext().GetXamlType(typeof(string)))),ReferenceEquals(v,new ContextAccess().Converter<TypeConverter>(typeof(StringConverter),t))};});
        Add("converter.nulls",()=>c.Converter<TypeConverter>(null,null));Add("converter.nulltype",()=>c.Converter<TypeConverter>(null,XamlLanguage.String).Name);Add("converter.nulltarget",()=>c.Converter<TypeConverter>(typeof(StringConverter),null).Name);Add("converter.badtype",()=>c.Converter<TypeConverter>(typeof(object),null).ConverterInstance);
        Add("converter.targetidentity",()=>{var a=c.Converter<TypeConverter>(typeof(StringConverter),XamlLanguage.String);var b=c.Converter<object>(typeof(StringConverter),XamlLanguage.String);return new object[]{ReferenceEquals(a,b),a.Equals(b),a.ConverterInstance.GetType().FullName,b.ConverterInstance.GetType().FullName};});
        foreach(string name in new[]{null,"",own.GetName().Name,own.FullName,"Missing.Assembly",own.GetName().Name+", Version=99.0.0.0",own.GetName().Name+", Culture=fr",own.GetName().Name+", PublicKeyToken=0011223344556677"}) Add("resolve."+(name??"null"),()=>c.Resolve(name)?.GetName().Name);
        Add("resolve.default.loaded",()=>defaults.Resolve(own.GetName().Name)?.GetName().Name);Add("resolve.default.missing",()=>defaults.Resolve("Missing.Assembly"));Add("resolve.default.bcl",()=>defaults.Resolve("System.Collections, Version=99.0.0.0")?.GetName().Name);
        Add("override.resolve",()=>{var o=new ContextAccess(Array.Empty<Assembly>()){Resolved=own};return new object[]{Type(o.Named("clr-namespace:ContextFixture;assembly=Alias","Widget")),o.Resolves};});
        Add("override.resolve.cache",()=>{var o=new ContextAccess(Array.Empty<Assembly>()){Resolved=own};var one=o.Named("clr-namespace:ContextFixture;assembly=Alias","Widget");var two=o.Named("clr-namespace:ContextFixture;assembly=Alias","Outer");return new object[]{Type(one),Type(two),o.Resolves};});
        Add("override.resolve.retry",()=>{var o=new ContextAccess(Array.Empty<Assembly>());var one=o.Named("clr-namespace:ContextFixture;assembly=Alternate","Widget");o.Resolved=own;var two=o.Named("clr-namespace:ContextFixture;assembly=Alternate","Widget");return new object[]{Type(one),Type(two),o.Resolves};});
        Add("override.typename",()=>{var o=new ContextAccess(){OverrideType=XamlLanguage.Int32};return new object[]{Type(o.GetXamlType(new XamlTypeName("urn:override","Anything"))),o.NamedCalls};});
        Add("late.before",()=>new object[]{defaults.GetAllXamlTypes("urn:context:late").Count,defaults.TryGetCompatibleXamlNamespace("urn:context:late",out _),defaults.GetPreferredPrefix("urn:context:late")});
        Assembly late=Emit("Late", "urn:context:late","late");
        Add("late.after",()=>new object[]{defaults.GetAllXamlNamespaces().Contains("urn:context:late"),Type(defaults.Named("urn:context:late","Emitted")),defaults.GetPreferredPrefix("urn:context:late"),empty.GetAllXamlNamespaces().Contains("urn:context:late"),defaults.GetAllXamlTypes("urn:context:late").Select(t=>t.Name).ToArray()});
        Assembly conflict=Emit("Conflict","urn:context:a","a","urn:context:old","urn:context:b");
        var combined=new ContextAccess(new[]{own,conflict});
        Add("prefix.conflict",()=>combined.GetPreferredPrefix("urn:context:a"));Add("compat.conflict",()=>combined.TryGetCompatibleXamlNamespace("urn:context:old",out _));
        Assembly tie=Emit("Tie","urn:context:a","z");var tied=new ContextAccess(new[]{own,tie,conflict});
        Add("prefix.tie",()=>tied.GetPreferredPrefix("urn:context:a"));
        Add("compat.cached",()=>new object[]{defaults.TryGetCompatibleXamlNamespace("urn:context:a",out string ns),ns});
        return rows;
    }
    private static string Type(XamlType t)=>TypeName(t?.UnderlyingType);
    private static string TypeName(Type t)=>t is null?null:t.IsGenericType?t.GetGenericTypeDefinition().FullName+"("+string.Join(",",t.GetGenericArguments().Select(TypeName))+")":t.FullName;
    private static Assembly Emit(string name,string xmlns,string prefix,string old=null,string next=null)
    {
        var a=AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ContextParity"+name),AssemblyBuilderAccess.RunAndCollect);
        a.SetCustomAttribute(new CustomAttributeBuilder(typeof(XmlnsDefinitionAttribute).GetConstructor(new[]{typeof(string),typeof(string)}),new object[]{xmlns,"ContextDynamic"}));
        a.SetCustomAttribute(new CustomAttributeBuilder(typeof(XmlnsPrefixAttribute).GetConstructor(new[]{typeof(string),typeof(string)}),new object[]{xmlns,prefix}));
        if(old!=null)a.SetCustomAttribute(new CustomAttributeBuilder(typeof(XmlnsCompatibleWithAttribute).GetConstructor(new[]{typeof(string),typeof(string)}),new object[]{old,next}));
        a.DefineDynamicModule("Main").DefineType("ContextDynamic.Emitted",TypeAttributes.Public).CreateType();return a;
    }
    private sealed class ContextAccess:XamlSchemaContext
    {
        public Assembly Resolved;public XamlType OverrideType;public int Resolves;public int NamedCalls;
        public ContextAccess():base(){}public ContextAccess(IEnumerable<Assembly> assemblies):base(assemblies){}public ContextAccess(IEnumerable<Assembly> assemblies,XamlSchemaContextSettings settings):base(assemblies,settings){}
        public XamlType Named(string ns,string name,params XamlType[] args)=>GetXamlType(ns,name,args);
        public XamlValueConverter<T> Converter<T>(Type type,XamlType target) where T:class=>GetValueConverter<T>(type,target);
        public Assembly Resolve(string name)=>OnAssemblyResolve(name);
        protected override Assembly OnAssemblyResolve(string name){Resolves++;return Resolved??base.OnAssemblyResolve(name);}
        protected override XamlType GetXamlType(string ns,string name,params XamlType[] args){NamedCalls++;return OverrideType??base.GetXamlType(ns,name,args);}
    }
}
namespace ContextFixture
{
    public class Widget { }
    public class WidgetExtension:MarkupExtension { public override object ProvideValue(IServiceProvider serviceProvider)=>null; }
    public class Box<T> { }
    public class StructBox<T> where T:struct { }
    public class OnlyExtension:MarkupExtension { public override object ProvideValue(IServiceProvider serviceProvider)=>null; }
    public class GenericExtension<T>:MarkupExtension { public override object ProvideValue(IServiceProvider serviceProvider)=>null; }
    public class OrdinaryExtension { }
    public class Outer { public class Inner { } }
}
