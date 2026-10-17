using System.Xaml;
namespace XamlObjectWriterParityV186;
public static partial class Program
{
    static void HookCases()
    {
        foreach(var mode in new[]{"default","handled","throw"})Observe("hooks."+mode,()=>{var w=new HookWriter(new XamlSchemaContext(),mode);Simple(w);return Graph(w.Result);});
        foreach(var external in new[]{false,true})Observe("rootscope."+external,()=>{var names=new Names();var w=new XamlObjectWriter(new XamlSchemaContext(),new(){ExternalNameScope=external?names:null,RegisterNamesOnExternalNamescope=external});var before=Snapshot(()=>w.RootNameScope is not null);w.WriteStartObject(w.SchemaContext.GetXamlType(typeof(Item)));Set(w,XamlLanguage.Name,"root");w.WriteEndObject();var scope=w.RootNameScope;return new{Before=before,After=scope is not null,SameExternal=ReferenceEquals(scope,names),NamedRoot=ReferenceEquals(scope?.FindName("root"),w.Result),Names=names.Keys};});
    }
}
