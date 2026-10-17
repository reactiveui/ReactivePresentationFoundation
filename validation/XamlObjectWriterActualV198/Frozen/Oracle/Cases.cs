using System.Reflection;
using System.Globalization;
using System.ComponentModel;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Permissions;

namespace XamlObjectWriterParityV186;
public sealed class Failure(string message): Exception(message);
public class Item : ISupportInitialize
{
    string? name; int count; object? child;
    public Item(){Program.Log("ctor:Item");}
    public string? Name {get=>name;set{Program.Log("set:Name:"+value);name=value;}}
    public int Count {get=>count;set{Program.Log("set:Count:"+value);count=value;}}
    public object? Child {get=>child;set{Program.Log("set:Child:"+value?.GetType().Name);child=value;}}
    public object? Other {get;set;}
    public List<object> Items {get;}=[];
    public Dictionary<string,object> Map {get;}=[];
    [Ambient] public string? Theme {get;set;}
    public Converted? Converted {get;set;}
    public void BeginInit(){Program.Log("BeginInit");}
    public void EndInit(){Program.Log("EndInit");}
}
public class ThrowItem : ISupportInitialize
{
    public static string? Point;
    public ThrowItem(){Program.Log("ctor:ThrowItem");if(Point=="ctor")throw new Failure("ctor");}
    public string Name {get=>"";set{Program.Log("throw-set");if(Point=="setter")throw new Failure("setter");}}
    public void BeginInit(){Program.Log("throw-begin");if(Point=="begin")throw new Failure("begin");}
    public void EndInit(){Program.Log("throw-end");if(Point=="end")throw new Failure("end");}
}
[TypeConverter(typeof(Converter))] public sealed class Converted(string value){public string Value{get;}=value;}
public sealed class Converter: TypeConverter
{
    public static bool Can;
    public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t){Program.Log("CanConvert:"+t.FullName);return Can&&t==typeof(string);}
    public override object ConvertFrom(ITypeDescriptorContext? c,CultureInfo? culture,object value){Program.Log("Convert:"+value);Program.Services(c,true);return new Converted("converted:"+value);}
}
public sealed class ProbeExtension: MarkupExtension
{
    public string? Text {get;set;}
    public bool Throw {get;set;}
    public override object ProvideValue(IServiceProvider serviceProvider){Program.Log("ProvideValue:"+Text);Program.Services(serviceProvider);if(Throw)throw new Failure("provide");return "provided:"+Text;}
}
public sealed class Names: INameScope
{
    readonly Dictionary<string,object> names=[];
    public object? FindName(string name){Program.Log("FindName:"+name);return names.GetValueOrDefault(name);}
    public void RegisterName(string name,object value){Program.Log("RegisterName:"+name);names.Add(name,value);}
    public void UnregisterName(string name){Program.Log("UnregisterName:"+name);names.Remove(name);}
    public string[] Keys=>names.Keys.Order().ToArray();
}
public sealed class ErrorData
{
    public string Type{get;set;}="";public string Message{get;set;}="";public int HResult{get;set;}
    public string? ParamName{get;set;}public string? ObjectName{get;set;}public int? LineNumber{get;set;}public int? LinePosition{get;set;}
    public string Raw{get;set;}="";public ErrorData? Inner{get;set;}
}
public sealed class Observation
{
    public string Id{get;set;}="";public object? Result{get;set;}public ErrorData? Error{get;set;}public string[] Trace{get;set;}=[];public object? State{get;set;}
}
public static partial class Program
{
    static readonly List<Observation> Rows=[];static readonly List<string> Trace=[];
    public static void Log(string value)=>Trace.Add(value);
    public static void Services(IServiceProvider? provider,bool convert=false)
    {
        if(provider is null){Log("services:null");return;}
        foreach(var t in new[]{typeof(IProvideValueTarget),typeof(IRootObjectProvider),typeof(IXamlSchemaContextProvider),typeof(IXamlNameResolver),typeof(IXamlNamespaceResolver),typeof(IXamlTypeResolver),typeof(IDestinationTypeProvider),typeof(IAmbientProvider),typeof(IXamlObjectWriterFactory),typeof(IUriContext)})
        {
            var s=provider.GetService(t);Log("service:"+t.Name+":"+(s is not null));
            if(t==typeof(IProvideValueTarget) && s is IProvideValueTarget target)Log("target:"+target.TargetObject?.GetType().FullName+":"+(target.TargetProperty as PropertyInfo)?.Name);
            if(t==typeof(IRootObjectProvider) && s is IRootObjectProvider root)Log("root:"+root.RootObject?.GetType().FullName);
            if(t==typeof(IDestinationTypeProvider) && convert && s is IDestinationTypeProvider destination)Log("destination:"+destination.GetDestinationType()?.FullName);
            if(t==typeof(IXamlNameResolver) && s is IXamlNameResolver resolver)Log("resolve:absent:"+(resolver.Resolve("absent") is null));
            if(t==typeof(IXamlNamespaceResolver) && s is IXamlNamespaceResolver ns)Log("namespaces:"+string.Join(",",ns.GetNamespacePrefixes().Select(n=>n.Prefix+"="+n.Namespace).Order()));
            if(t==typeof(IAmbientProvider) && s is IAmbientProvider ambient){var sc=((IXamlSchemaContextProvider)provider.GetService(typeof(IXamlSchemaContextProvider))!).SchemaContext;var item=sc.GetXamlType(typeof(Item));var values=ambient.GetAllAmbientValues(null,false,Array.Empty<XamlType>(),new[]{item.GetMember("Theme")}).ToArray();Log("ambient-values:"+string.Join(",",values.Select(v=>v.Value?.ToString())));}
            if(s is IXamlObjectWriterFactory factory){var settings=factory.GetParentSettings();Log("factory-settings:"+settings.SkipDuplicatePropertyCheck);using var child=factory.GetXamlObjectWriter(new XamlObjectWriterSettings());Log("factory-schema:"+(child.SchemaContext is not null));}
        }
        Log("service:unsupported:"+(provider.GetService(typeof(Program)) is null));
    }
    static ErrorData Error(Exception e)=>new(){Type=e.GetType().FullName!,Message=e.Message,HResult=e.HResult,ParamName=(e as ArgumentException)?.ParamName,ObjectName=(e as ObjectDisposedException)?.ObjectName,LineNumber=(e as XamlException)?.LineNumber,LinePosition=(e as XamlException)?.LinePosition,Raw=e.ToString(),Inner=e.InnerException is null?null:Error(e.InnerException)};
    static void Observe(string id,Func<object?> call,Func<object?>? state=null)
    {
        Trace.Clear();Console.Error.WriteLine(id);var row=new Observation{Id=id};try{row.Result=call();}catch(Exception e){row.Error=Error(e);}row.Trace=Trace.ToArray();row.State=state?.Invoke();Rows.Add(row);
    }
    static object? Graph(object? value)
    {
        var seen=new Dictionary<object,int>(ReferenceEqualityComparer.Instance);
        object? Visit(object? v){if(v is null)return null;if(v is string||v.GetType().IsPrimitive)return new{Type=v.GetType().FullName,Value=v};if(seen.TryGetValue(v,out var prior))return new{Ref=prior};int id=seen.Count+1;seen.Add(v,id);if(v is Item i)return new{Id=id,Type=v.GetType().FullName,i.Name,i.Count,Child=Visit(i.Child),Other=Visit(i.Other),Items=i.Items.Select(Visit).ToArray(),Map=i.Map.OrderBy(p=>p.Key).Select(p=>new{p.Key,Value=Visit(p.Value)}).ToArray(),i.Theme,Converted=i.Converted?.Value};if(v is ProbeExtension p)return new{Id=id,Type=v.GetType().FullName,p.Text,p.Throw};if(v is System.Collections.IDictionary dict)return new{Id=id,Type=v.GetType().FullName,Entries=dict.Keys.Cast<object>().Select(k=>new{Key=Visit(k),Value=Visit(dict[k])}).ToArray()};if(v is System.Collections.IEnumerable en)return new{Id=id,Type=v.GetType().FullName,Items=en.Cast<object?>().Select(Visit).ToArray()};return new{Id=id,Type=v.GetType().FullName};}
        return Visit(value);
    }
    static object Settings(XamlObjectWriterSettings s)=>new{s.IgnoreCanConvert,s.PreferUnconvertedDictionaryKeys,s.RegisterNamesOnExternalNamescope,s.SkipDuplicatePropertyCheck,s.SkipProvideValueOnRoot,Root=Graph(s.RootObjectInstance),Source=s.SourceBamlUri?.OriginalString,Assembly=s.AccessLevel?.AssemblyAccessToAssemblyName.FullName,PrivateType=s.AccessLevel?.PrivateAccessToTypeName,AfterBegin=s.AfterBeginInitHandler is not null,BeforeProperties=s.BeforePropertiesHandler is not null,AfterProperties=s.AfterPropertiesHandler is not null,AfterEnd=s.AfterEndInitHandler is not null,SetValue=s.XamlSetValueHandler is not null,ExternalScope=s.ExternalNameScope is not null};
    static XamlObjectWriterSettings Callbacks(string? fail=null,bool handled=false)
    {
        void Event(string name,object? sender,XamlObjectEventArgs e){Log("event:"+name+":"+sender?.GetType().FullName+":"+e.Instance?.GetType().FullName);if(fail==name)throw new Failure(name);}
        return new(){AfterBeginInitHandler=(s,e)=>Event("AfterBegin",s,e),BeforePropertiesHandler=(s,e)=>Event("BeforeProperties",s,e),AfterPropertiesHandler=(s,e)=>Event("AfterProperties",s,e),AfterEndInitHandler=(s,e)=>Event("AfterEnd",s,e),XamlSetValueHandler=(s,e)=>{Log("event:SetValue:"+e.Member.Name+":"+e.Value+":"+e.Handled);e.Handled=handled;if(fail=="SetValue")throw new Failure("SetValue");}};
    }
    static void Set(XamlObjectWriter w,XamlMember member,object? value){w.WriteStartMember(member);w.WriteValue(value);w.WriteEndMember();}
    static void Simple(XamlObjectWriter w,Type? type=null){var t=w.SchemaContext.GetXamlType(type??typeof(Item));w.WriteStartObject(t);Set(w,t.GetMember("Name"),"alpha");w.WriteEndObject();}
    public static void Collect(string output)
    {
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("en-US");CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("en-US");Rows.Clear();
        var pre=new[]{typeof(XamlObjectWriter).Assembly,Assembly.Load("WindowsBase"),Assembly.Load("System.Windows.Extensions")}.Select(Identity).ToArray();
        SettingsCases();WriterCases();StateCases();GraphCases();HookCases();
        if(Rows.Select(r=>r.Id).Distinct().Count()!=Rows.Count)throw new InvalidOperationException("Duplicate id");
        Save(output+".provenance.json",new{ReadyToRun=Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),Caller=Identity(typeof(Program).Assembly),RuntimeBefore=pre,RuntimeAfter=AppDomain.CurrentDomain.GetAssemblies().Where(a=>!a.IsDynamic&&!string.IsNullOrEmpty(a.Location)).OrderBy(a=>a.FullName,StringComparer.Ordinal).Select(Identity).ToArray()});
        Save(output,new{Format="XamlObjectWriterParityV186.public-api.v1",Culture="en-US",UICulture="en-US",RowCount=Rows.Count,Rows});
    }
    static void SettingsCases()
    {
        Observe("settings.default",()=>Settings(new()));Observe("settings.copy-null",()=>Settings(new((XamlObjectWriterSettings)null!)));
        for(int flags=0;flags<32;flags++){var bits=flags;Observe("settings.flags."+bits,()=>{var s=Callbacks();s.IgnoreCanConvert=(bits&1)!=0;s.PreferUnconvertedDictionaryKeys=(bits&2)!=0;s.RegisterNamesOnExternalNamescope=(bits&4)!=0;s.SkipDuplicatePropertyCheck=(bits&8)!=0;s.SkipProvideValueOnRoot=(bits&16)!=0;s.RootObjectInstance=new Item();s.SourceBamlUri=new Uri("relative.xaml",UriKind.Relative);s.ExternalNameScope=new Names();s.AccessLevel=XamlAccessLevel.AssemblyAccessTo(typeof(Program).Assembly);var c=new XamlObjectWriterSettings(s);s.IgnoreCanConvert=!s.IgnoreCanConvert;return new{Copy=Settings(c),SameRoot=ReferenceEquals(c.RootObjectInstance,s.RootObjectInstance),SameScope=ReferenceEquals(c.ExternalNameScope,s.ExternalNameScope),SameCallback=ReferenceEquals(c.AfterBeginInitHandler,s.AfterBeginInitHandler)};});}
        foreach(var kind in new[]{"assembly","assembly-name","private","private-name","null-assembly","null-name","null-type","null-private-name","bad-private-name"})Observe("access."+kind,()=>{var level=kind switch{"assembly"=>XamlAccessLevel.AssemblyAccessTo(typeof(Program).Assembly),"assembly-name"=>XamlAccessLevel.AssemblyAccessTo(typeof(Program).Assembly.GetName()),"private"=>XamlAccessLevel.PrivateAccessTo(typeof(Item)),"private-name"=>XamlAccessLevel.PrivateAccessTo(typeof(Item).AssemblyQualifiedName!),"null-assembly"=>XamlAccessLevel.AssemblyAccessTo((Assembly)null!),"null-name"=>XamlAccessLevel.AssemblyAccessTo((AssemblyName)null!),"null-type"=>XamlAccessLevel.PrivateAccessTo((Type)null!),"null-private-name"=>XamlAccessLevel.PrivateAccessTo((string)null!),_=>XamlAccessLevel.PrivateAccessTo("bad")};return new{Assembly=level.AssemblyAccessToAssemblyName.FullName,level.PrivateAccessToTypeName};});
    }
    static void WriterCases()
    {
        Observe("ctor.null-schema",()=>new XamlObjectWriter(null!));Observe("ctor.null-both",()=>new XamlObjectWriter(null!,null!));
        foreach(var kind in new[]{"default","null-settings","callbacks","root","wrong-root","access","source","handled"})
        {
            XamlObjectWriter? w=null;object? root=null;
            Observe("writer."+kind,()=>{var sc=new XamlSchemaContext();var s=Callbacks(handled:kind=="handled");if(kind=="root")s.RootObjectInstance=root=new Item{Name="prior"};if(kind=="wrong-root")s.RootObjectInstance=root="wrong";if(kind=="access")s.AccessLevel=XamlAccessLevel.PrivateAccessTo(typeof(Item));if(kind=="source")s.SourceBamlUri=new Uri("http://example.test/a.xaml");w=kind=="default"?new(sc):new(sc,kind=="null-settings"?null:s);Log("initial-result:"+(w.Result is null));Log("schema-same:"+ReferenceEquals(sc,w.SchemaContext));Log("line-consumer:"+w.ShouldProvideLineInfo);Simple(w);return Graph(w.Result);},()=>new{Result=Graph(w?.Result),SameRoot=root is not null&&ReferenceEquals(root,w?.Result)});
        }
        foreach(var point in new[]{"AfterBegin","BeforeProperties","AfterProperties","AfterEnd","SetValue","ctor","begin","end","setter"})
        {
            XamlObjectWriter? w=null;Observe("failure."+point,()=>{ThrowItem.Point=point;w=new(new XamlSchemaContext(),Callbacks(point));w.SetLineInfo(17,23);Simple(w,typeof(ThrowItem));return Graph(w.Result);},()=>Graph(w?.Result));ThrowItem.Point=null;
        }
        foreach(var skip in new[]{false,true})foreach(var same in new[]{false,true})Observe("duplicate."+skip+"."+same,()=>{var w=new XamlObjectWriter(new XamlSchemaContext(),new(){SkipDuplicatePropertyCheck=skip});var t=w.SchemaContext.GetXamlType(typeof(Item));w.WriteStartObject(t);Set(w,t.GetMember("Name"),"one");Set(w,t.GetMember(same?"Name":"Count"),same?"two":2);w.WriteEndObject();return Graph(w.Result);});
        foreach(var ignore in new[]{false,true})foreach(var can in new[]{false,true})Observe("converter."+ignore+"."+can,()=>{Converter.Can=can;var w=new XamlObjectWriter(new XamlSchemaContext(),new(){IgnoreCanConvert=ignore});var t=w.SchemaContext.GetXamlType(typeof(Item));w.WriteStartObject(t);Set(w,t.GetMember("Converted"),"sample");w.WriteEndObject();return Graph(w.Result);});
        foreach(var root in new[]{false,true})foreach(var skip in new[]{false,true})foreach(var throwing in new[]{false,true})Observe("extension."+root+"."+skip+"."+throwing,()=>{var w=new XamlObjectWriter(new XamlSchemaContext(),new(){SkipProvideValueOnRoot=skip});var sc=w.SchemaContext;var t=sc.GetXamlType(typeof(Item));var p=sc.GetXamlType(typeof(ProbeExtension));w.WriteNamespace(new("urn:example","p"));if(!root){w.WriteStartObject(t);w.WriteStartMember(t.GetMember("Child"));}w.WriteStartObject(p);Set(w,p.GetMember("Text"),"x");Set(w,p.GetMember("Throw"),throwing);w.WriteEndObject();if(!root){w.WriteEndMember();w.WriteEndObject();}return Graph(w.Result);});
    }
    static object Snapshot(Func<object?> call){try{return new{Value=call(),Error=(ErrorData?)null};}catch(Exception e){return new{Value=(object?)null,Error=Error(e)};}}
    static void Operation(XamlObjectWriter w,string operation)
    {
        switch(operation){case"start-null":w.WriteStartObject(null!);break;case"start":w.WriteStartObject(w.SchemaContext.GetXamlType(typeof(Item)));break;case"member-null":w.WriteStartMember(null!);break;case"member":w.WriteStartMember(w.SchemaContext.GetXamlType(typeof(Item)).GetMember("Name"));break;case"value":w.WriteValue("x");break;case"null-value":w.WriteValue(null);break;case"end-member":w.WriteEndMember();break;case"end-object":w.WriteEndObject();break;case"get-object":w.WriteGetObject();break;case"namespace-null":w.WriteNamespace(null!);break;case"namespace":w.WriteNamespace(new("urn:test","p"));break;case"close":w.Close();break;case"clear":w.Clear();break;case"line":w.SetLineInfo(-1,-2);break;}
    }
    static void StateCases()
    {
        foreach(var stage in new[]{"empty","object","member","value","complete","closed"})foreach(var op in new[]{"start-null","start","member-null","member","value","null-value","end-member","end-object","get-object","namespace-null","namespace","close","clear","line"})
        {
            XamlObjectWriter? w=null;Observe("state."+stage+"."+op,()=>{w=new(new XamlSchemaContext());var t=w.SchemaContext.GetXamlType(typeof(Item));if(stage is "object" or "member" or "value"){w.WriteStartObject(t);if(stage is "member" or "value")w.WriteStartMember(t.GetMember("Name"));if(stage=="value")w.WriteValue("before");}if(stage=="complete")Simple(w);if(stage=="closed")w.Close();Operation(w,op);return Graph(w.Result);},()=>new{Result=Snapshot(()=>Graph(w?.Result)),Schema=Snapshot(()=>w?.SchemaContext is not null),Line=Snapshot(()=>w?.ShouldProvideLineInfo)});
        }
        foreach(var stage in new[]{"empty","object","member","value","complete"})Observe("reuse."+stage,()=>{var w=new XamlObjectWriter(new XamlSchemaContext());if(stage!="empty"){w.WriteStartObject(w.SchemaContext.GetXamlType(typeof(Item)));if(stage is "member" or "value")w.WriteStartMember(w.SchemaContext.GetXamlType(typeof(Item)).GetMember("Name"));if(stage=="value")w.WriteValue("old");if(stage=="complete")w.WriteEndObject();}w.Clear();Log("clear-result:"+(w.Result is null));Simple(w);return Graph(w.Result);});
        Observe("line.error",()=>{var w=new XamlObjectWriter(new XamlSchemaContext());w.SetLineInfo(31,47);w.WriteEndMember();return null;});
        Observe("dispose.twice",()=>{var w=new XamlObjectWriter(new XamlSchemaContext());((IDisposable)w).Dispose();((IDisposable)w).Dispose();return Graph(w.Result);});
    }
    static void GraphCases()
    {
        const string x="http://schemas.microsoft.com/winfx/2006/xaml";
        const string c="clr-namespace:XamlObjectWriterParityV186;assembly=XamlObjectWriterParity.CanonicalV186";
        var shapes=new Dictionary<string,string>{["nested"]="<Item.Child><Item Name='child'/></Item.Child>",["items"]="<Item.Items><x:String>a</x:String><Item Name='b'/></Item.Items>",["map"]="<Item.Map><x:String x:Key='a'>value</x:String></Item.Map>",["map-duplicate"]="<Item.Map><x:String x:Key='a'>one</x:String><x:String x:Key='a'>two</x:String></Item.Map>",["reference"]="<Item.Child><Item x:Name='shared'/></Item.Child><Item.Other><x:Reference Name='shared'/></Item.Other>",["forward"]="<Item.Child><x:Reference Name='shared'/></Item.Child><Item.Other><Item x:Name='shared'/></Item.Other>",["unresolved"]="<Item.Child><x:Reference Name='absent'/></Item.Child>",["self"]="<Item.Other><x:Reference Name='root'/></Item.Other>",["null"]="<Item.Child><x:Null/></Item.Child>",["bad-int"]="<Item.Count>bad</Item.Count>",["unknown-member"]="<Item.Missing>x</Item.Missing>",["ambient-extension"]="<Item.Child><Item Theme='dark'><Item.Child><ProbeExtension Text='ambient'/></Item.Child></Item></Item.Child>"};
        foreach(var pair in shapes)foreach(var register in new[]{false,true})
        {
            XamlObjectWriter? w=null;var ns=new Names();Observe("graph."+pair.Key+"."+register,()=>{var settings=Callbacks();settings.ExternalNameScope=ns;settings.RegisterNamesOnExternalNamescope=register;using var reader=new XamlXmlReader(new StringReader($"<Item xmlns='{c}' xmlns:x='{x}' x:Name='root'>{pair.Value}</Item>"));w=new(reader.SchemaContext,settings);while(reader.Read())w.WriteNode(reader);w.Close();return Graph(w.Result);},()=>new{Result=Graph(w?.Result),Names=ns.Keys});
        }
        foreach(var prefer in new[]{false,true})Observe("dictionary.int-key."+prefer,()=>{using var reader=new XamlXmlReader(new StringReader($"<scg:Dictionary xmlns:scg='clr-namespace:System.Collections.Generic;assembly=System.Private.CoreLib' xmlns:x='{x}' x:TypeArguments='x:Int32,x:String'><x:String x:Key='3'>three</x:String></scg:Dictionary>"));var w=new XamlObjectWriter(reader.SchemaContext,new(){PreferUnconvertedDictionaryKeys=prefer});while(reader.Read())w.WriteNode(reader);return Graph(w.Result);});
    }
}
public sealed class HookWriter(XamlSchemaContext schema,string mode): XamlObjectWriter(schema)
{
    protected override void OnAfterBeginInit(object value){Program.Log("hook:AfterBegin");base.OnAfterBeginInit(value);}
    protected override void OnBeforeProperties(object value){Program.Log("hook:BeforeProperties");base.OnBeforeProperties(value);}
    protected override void OnAfterProperties(object value){Program.Log("hook:AfterProperties");base.OnAfterProperties(value);}
    protected override void OnAfterEndInit(object value){Program.Log("hook:AfterEnd");base.OnAfterEndInit(value);}
    protected override bool OnSetValue(object target,XamlMember member,object value){Program.Log("hook:SetValue:"+member.Name);if(mode=="throw")throw new Failure("hook-set");return mode=="handled"||base.OnSetValue(target,member,value);}
}
