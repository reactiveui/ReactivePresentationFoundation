using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.XamlTypeParity;
public static partial class TypeParityCases
{
    private static void CoverageCases(Dictionary<string,object> rows,XamlSchemaContext context)
    {
        void Row(string name,Func<object> action)=>rows[name]=Safe(action);
        foreach(var type in new[]{typeof(string[]),typeof(List<string>),typeof(Dictionary<string,int>),typeof(AttributedFixture),typeof(WhitespaceList),typeof(VisibilityFixture),typeof(InterfaceWithoutAbstract)}) Row("protected.trace."+type.Name,()=>{var t=new ExposedType("Custom",context){RuntimeType=type};try{_=t.Defaults();return new{step=t.LastStep,error=(string)null};}catch(Exception e){return new{step=t.LastStep,error=e.GetType().FullName};}});
        Row("unknown.args.fresh",()=>{var arguments=new List<XamlType>{new XamlType(typeof(string),context)};var t=new XamlType("urn","T",arguments,context);arguments.Clear();return new{count=t.TypeArguments.Count,readOnly=t.TypeArguments.IsReadOnly,text=t.ToString()};});
        foreach(var type in new[]{typeof(object),typeof(string[]),typeof(List<string>),typeof(Dictionary<string,int>),typeof(AttributedFixture),typeof(ReturnExtension),typeof(WhitespaceList),typeof(XmlFixture),typeof(ScopeFixture),typeof(VisibilityFixture),typeof(InternalPrivateConstructor),typeof(InternalProtectedConstructor),typeof(InternalMixedConstructor),typeof(StringWrappedList),typeof(DuckWrappedList),typeof(DerivedWrappedList),typeof(List<>).GetGenericArguments()[0],typeof(InterfaceWithoutAbstract)})
        {
            Row("protected.runtime."+type.Name,()=>new ExposedType("Custom",context){RuntimeType=type}.Defaults());
            Row("coverage.shape."+type.Name,()=>TypeShape(context.GetXamlType(type)));
        }
        foreach(var type in new[]{typeof(XmlFixture),typeof(ScopeFixture),typeof(TypeFixture),typeof(WhitespaceList)})
            Row("protected.basis."+type.Name,()=>new ExposedType("Custom",context){Basis=context.GetXamlType(type)}.Defaults());
        Row("protected.provider.only",()=>new ExposedType("Custom",context){Provider=new ProviderType(context,new XamlSetMarkupExtensionAttribute("SetMarkup"),new XamlSetTypeConverterAttribute("SetConverter"),new ContentWrapperAttribute(typeof(TypeFixture)),new ContentPropertyAttribute("Missing"),new MarkupExtensionReturnTypeAttribute(typeof(string)),new TypeConverterAttribute(typeof(ProbeConverter)),new ValueSerializerAttribute(typeof(ProbeSerializer)),new XamlDeferLoadAttribute(typeof(ProbeLoader),typeof(string)))}.Defaults());
        foreach(var name in new[]{"Void","Wrong","Mismatch","MismatchTarget","Items","Scalar","SetterReturns","Bad","Event","Private","Protected","Assembly","Mixed","Indexer","WriteOnly"})
        {
            Row("coverage.attachable."+name,()=>context.GetXamlType(typeof(VisibilityFixture)).GetAttachableMember(name)?.Name);
            Row("coverage.member."+name,()=>context.GetXamlType(typeof(VisibilityFixture)).GetMember(name)?.Name);
        }
        Row("coverage.members.visibility",()=>context.GetXamlType(typeof(VisibilityFixture)).GetAllMembers().Select(x=>x.Name).Order().ToArray());
        Row("coverage.attached.visibility",()=>context.GetXamlType(typeof(VisibilityFixture)).GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray());
        Row("coverage.constructor.interfaceflags",()=>TypeShape(new XamlType(new InterfaceWithoutAbstract(),context)));
        Row("coverage.namespaces.empty",()=>new EmptyNamespaces(context).PreferredXamlNamespace);
        Row("coverage.namespaces.custom",()=>{var t=new ExposedType("Custom",context);var before=t.ToString();_=t.GetXamlNamespaces();return new{before,after=t.ToString(),t.PreferredXamlNamespace};});
        Row("coverage.hash.custom.known",()=>{var t=new ExposedType("Custom",context);return t.GetHashCode()==System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(t);});
        Row("coverage.namespace.equality",()=>{var t=new ExposedType("Custom",context);var u=new ExposedType("Custom",context);_=t.GetXamlNamespaces();return new{equal=t==u,reverse=u==t};});
        Row("coverage.positional.culture",()=>{var t=new OverrideType(context,true,XamlCollectionKind.None);var original=System.Globalization.CultureInfo.CurrentCulture;try{_=t.GetPositionalParameters(-1);var culture=(System.Globalization.CultureInfo)original.Clone();culture.NumberFormat.NegativeSign="~";System.Globalization.CultureInfo.CurrentCulture=culture;_=t.GetPositionalParameters(-1);return t.Calls;}finally{System.Globalization.CultureInfo.CurrentCulture=original;}});
        Row("coverage.generic.array",()=>new XamlType(typeof(List<string>[,][]),context).Name);
    }
    private sealed class EmptyNamespaces(XamlSchemaContext c):XamlType("Empty",null,c){public override IList<string> GetXamlNamespaces()=>Array.Empty<string>();}
}
internal class InternalPrivateConstructor {private InternalPrivateConstructor(){} }
internal class InternalProtectedConstructor {protected InternalProtectedConstructor(){} }
internal class InternalMixedConstructor {protected internal InternalMixedConstructor(){} }
[ContentWrapper(typeof(TypeFixture)),ContentWrapper(typeof(EmptyContent))]public class StringWrappedList:List<string>{}
[ContentWrapper(typeof(TypeFixture))]public class DuckWrappedList:DuckCollection{}
[ContentWrapper(typeof(TypeFixture))]public class DerivedWrappedList:WrappedList{}
public class VisibilityFixture
{
    public string Scalar=>"";public List<string> Items{get;}=new();public string WriteOnly{set{}}
    private string Private{get;set;}protected string Protected{get;set;}internal string Assembly{get;set;}protected internal string Mixed{get;set;}public string this[int index]{get=>"";set{}}
    public event EventHandler Event{add{}remove{}}private event EventHandler PrivateEvent{add{}remove{}}protected event EventHandler ProtectedEvent{add{}remove{}}internal event EventHandler AssemblyEvent{add{}remove{}}protected internal event EventHandler MixedEvent{add{}remove{}}
    public static void GetVoid(object target){}public static string GetWrong(object target,int index)=>"";public static void SetWrong(object target){}
    public static int GetMismatch(object target)=>0;public static void SetMismatch(object target,string value){}
    public static string GetMismatchTarget(object target)=>"";public static void SetMismatchTarget(TypeFixture target,string value){}
    public static List<string> GetItems(object target)=>new();public static string GetScalar(object target)=>"";
    public static int SetSetterReturns(object target,string value)=>0;public static void AddBadHandler(object target,string value){}
    private static string GetPrivate(object target)=>"";protected static string GetProtected(object target)=>"";internal static string GetAssembly(object target)=>"";protected internal static string GetMixed(object target)=>"";
}
public class InterfaceWithoutAbstract:TypeDelegator
{
    public InterfaceWithoutAbstract():base(typeof(object)){}
    protected override TypeAttributes GetAttributeFlagsImpl()=>TypeAttributes.Public|TypeAttributes.Interface;
}
