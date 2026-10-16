using System.Collections;
using System.Xaml;
using System.Xaml.Schema;

namespace Rpf.XamlTypeParity;
public static partial class TypeParityCases
{
    private static void CollectionBoundaries(Dictionary<string,object> rows,XamlSchemaContext context)
    {
        void Row(string key,Func<object> read)=>rows[key]=Safe(read);
        foreach(var type in new[]{typeof(ManyArrayList),typeof(ManyHashtable),typeof(ICollection<string>),typeof(IDictionary<string,int>),typeof(InternalDuck),typeof(MixedDuck),typeof(ProtectedDuck),typeof(ProtectedAddDuck)})
            Row("boundary.collection."+type.Name,()=>{var t=context.GetXamlType(type);return new{shape=TypeShape(t),add=Safe(()=>t.Invoker.GetAddMethod(XamlLanguage.String)?.ToString()),enumerator=t.Invoker.GetEnumeratorMethod()?.ToString()};});
        foreach(var kind in new[]{XamlCollectionKind.Collection,XamlCollectionKind.Dictionary})
            Row("boundary.forced."+kind,()=>{var t=new ForcedCollection(context,kind);return new{t.IsCollection,t.IsDictionary,item=t.ItemType?.Name,key=t.KeyType?.Name,add=t.Invoker.GetAddMethod(XamlLanguage.Object)?.ToString(),enumerator=t.Invoker.GetEnumeratorMethod()?.ToString()};});
        Row("boundary.nullunderlying.enumerator",()=>new NullCollection(context).Invoker.GetEnumeratorMethod()?.ToString());
        foreach(var type in new[]{typeof(List<string>),typeof(Dictionary<string,int>),typeof(AttributedFixture),typeof(WhitespaceList),typeof(VisibilityFixture),typeof(StringWrappedList),typeof(DuckWrappedList)})
            Row("protected.prepared."+type.Name,()=>{var t=new ExposedType("Prepared",context){RuntimeType=type};_=t.GetAllMembers();return t.Defaults();});
        foreach(var type in new[]{typeof(AttributedFixture),typeof(VisibilityFixture)})Row("protected.prepared.trace."+type.Name,()=>{var t=new ExposedType("Prepared",context){RuntimeType=type};_=t.GetAllMembers();try{_=t.Defaults();return new{step=t.LastStep,error=(string)null};}catch(Exception e){return new{step=t.LastStep,error=e.GetType().FullName};}});
        Row("boundary.attached.missThenAll.trace",()=>{var t=new XamlType(typeof(ReadOnlyAttached),context);_=t.GetAttachableMember("Scalar");return new{all=Safe(()=>t.GetAllAttachableMembers().Select(x=>x?.Name).Order().ToArray()),after=t.GetAttachableMember("Scalar")?.Name};});
        Row("boundary.attached.missThenAll",()=>{var t=new XamlType(typeof(ReadOnlyAttached),context);var before=t.GetAttachableMember("Scalar")?.Name;return new{before,all=t.GetAllAttachableMembers().Select(x=>x.Name).Order().ToArray(),after=t.GetAttachableMember("Scalar")?.Name};});
        Row("serializers.string.nullcapability",()=>context.GetXamlType(typeof(string)).ValueSerializer.ConverterInstance.CanConvertToString(null,null));
        foreach(var value in new[]{""," ","\t"," 2024-02-03T04:05:06Z "})
            Row("boundary.date."+value,()=>Normalize(context.GetXamlType(typeof(DateTime)).TypeConverter.ConverterInstance.ConvertFrom(null,System.Globalization.CultureInfo.InvariantCulture,value)));
    }
    private sealed class ForcedCollection:XamlType
    {
        private readonly XamlCollectionKind _kind;
        public ForcedCollection(XamlSchemaContext context,XamlCollectionKind kind):base(typeof(object),context){_kind=kind;}
        protected override XamlCollectionKind LookupCollectionKind()=>_kind;
    }
    private sealed class NullCollection:XamlType
    {
        public NullCollection(XamlSchemaContext context):base("NullCollection",null,context){}
        protected override bool LookupIsUnknown()=>false;
        protected override XamlType LookupBaseType()=>null;
        protected override XamlCollectionKind LookupCollectionKind()=>XamlCollectionKind.Collection;
        protected override XamlTypeInvoker LookupInvoker()=>new(this);
    }
}
public class ManyArrayList:ArrayList {public void Add(string value){}public void Add(int value){} }
public class ManyHashtable:Hashtable {public void Add(string key,string value){}public void Add(int key,int value){} }
internal class InternalDuck {internal IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();internal void Add(string value){} }
internal class MixedDuck {protected internal IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();protected internal void Add(string value){} }
internal class ProtectedDuck {protected IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();public void Add(string value){} }
internal class ProtectedAddDuck {public IEnumerator GetEnumerator()=>Array.Empty<object>().GetEnumerator();protected void Add(string value){} }
