using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Markup;
using System.Xaml;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
var names = new[] {"null", "string", "empty-string", "int", "bool", "enum", "type", "date", "object", "poco", "poco-null", "content", "readonly-content", "list", "array", "dictionary", "non-generic-list", "non-generic-dictionary", "converter", "converter-throw", "hidden-default", "should-serialize", "attached", "shared", "cycle", "markup-extension", "getter-throw", "ctor-settings-null", "ctor-schema-null", "ctor-both-null", "ctor-null-schema-null", "ctor-context", "ctor-context-settings", "explicit-visibility", "strings-required", "all-reader-settings", "settings-mutated", "close-before", "close-middle", "close-after", "dispose-twice", "skip", "subtree", "derived"};
if (args.Length == 0 || args[0] == "--list") { foreach(var name in names) Console.WriteLine(name); return; }
var nameArg = args[0];
if(!names.Contains(nameArg)) throw new ArgumentException("Unknown bounded case", nameof(args));
var rows = new List<object>();
var identities = new Dictionary<object,int>(ReferenceEqualityComparer.Instance);
object? root = null;
XamlObjectReader? reader = null;
XamlSchemaContext? context = null;
var settings = new XamlObjectReaderSettings();
object? Describe(object? value) => value switch { null=>null, string or bool or int or long or double or decimal=>new {type=value.GetType().FullName, scalar=value}, Type t=>new {type="System.Type",represented=t.AssemblyQualifiedName}, _=>new {type=value.GetType().FullName,id=Identity(value),root=ReferenceEquals(value,root)} };
int Identity(object obj) { if(!identities.TryGetValue(obj,out var id)) identities[obj]=id=identities.Count+1; return id; }
object Error(Exception e) => new {type=e.GetType().FullName,e.Message,param=(e as ArgumentException)?.ParamName,e.HResult,raw=e.ToString(),inner=e.InnerException is null?null:Error(e.InnerException)};
object? Get(Func<object?> getter) {try{return getter();}catch(Exception e){return new {error=Error(e)};}}
void Snapshot(string phase, object? read = null) { rows.Add(new {phase, read, node=Get(()=>reader!.NodeType.ToString()),eof=Get(()=>reader!.IsEof), ns=Get(()=>reader!.Namespace is {} n?new {n.Prefix,n.Namespace}:null),type=Get(()=>reader!.Type is {} t?new {t.Name,t.PreferredXamlNamespace,clr=t.UnderlyingType?.AssemblyQualifiedName}:null),member=Get(()=>reader!.Member is {} m?new {m.Name,m.IsDirective,m.IsAttachable,declaring=m.DeclaringType?.Name,ns=m.PreferredXamlNamespace}:null),value=Get(()=>Describe(reader!.Value)),instance=Get(()=>Describe(reader!.Instance)),schema=Get(()=>new {type=reader!.SchemaContext.GetType().FullName,sameProvided=ReferenceEquals(context,reader.SchemaContext),sameAgain=ReferenceEquals(reader.SchemaContext,reader.SchemaContext)}), events=Events.Log.ToArray()}); }
void Action(string label, Action action) {try{action();rows.Add(new {phase=label,success=true,events=Events.Log.ToArray()});}catch(Exception e){rows.Add(new {phase=label,error=Error(e),events=Events.Log.ToArray()});}}
var stage="input";
try {
root = nameArg switch {
 "null" or "ctor-null-schema-null"=>null,"string"=>"hello", "empty-string"=>"", "int"=>42,"bool"=>true,"enum"=>DayOfWeek.Tuesday,"type"=>typeof(Poco),"date"=>new DateTime(2026,1,2,3,4,5,DateTimeKind.Utc),"object"=>new object(),
 "poco-null"=>new Poco {Text=null,Number=0},"content"=>new ContentHost { Child=new Poco {Text="child"}},"readonly-content"=>new CollectionHost(),
 "list"=>new List<string> {"one","two"},"array"=>new[] {"one","two"},"dictionary"=>new Dictionary<string,Poco> {{"key",new Poco {Text="value"}}},"non-generic-list"=>new ArrayList {"one",2},"non-generic-dictionary"=>new Hashtable {{"key","value"}},
 "converter"=>new Convertible {Text="converted"},"converter-throw"=>new BadConvertible(),"hidden-default"=>new VisibilityHost(),"should-serialize"=>new ShouldHost(),"shared"=>Shared(),"cycle"=>Cycle(),"markup-extension"=>new SampleExtension(),"getter-throw"=>new ThrowHost(),_=>new Poco {Text="hello",Number=7}};
if(nameArg=="attached") AttachablePropertyServices.SetProperty(root!,new AttachableMemberIdentifier(typeof(AttachedOwner),"Label"),"attached-value");
if(nameArg=="explicit-visibility") settings.RequireExplicitContentVisibility=true;
if(nameArg=="strings-required") settings.ValuesMustBeString=true;
if(nameArg=="all-reader-settings") { settings.AllowProtectedMembersOnRoot=true; settings.BaseUri=new Uri("https://example.invalid/base/"); settings.IgnoreUidsOnPropertyElements=true; settings.LocalAssembly=typeof(Poco).Assembly; settings.ProvideLineInfo=true; settings.ValuesMustBeString=true; }
stage="constructor";
reader=nameArg switch {"ctor-settings-null"=>new XamlObjectReader(root,(XamlObjectReaderSettings)null!),"ctor-schema-null" or "ctor-null-schema-null"=>new XamlObjectReader(root,(XamlSchemaContext)null!),"ctor-both-null"=>new XamlObjectReader(root,null!,null!),"ctor-context"=>new XamlObjectReader(root,context=new LoggedContext()),"ctor-context-settings"=>new XamlObjectReader(root,context=new LoggedContext(),settings),"derived"=>new DerivedReader(root), "explicit-visibility" or "strings-required" or "all-reader-settings" or "settings-mutated"=>new XamlObjectReader(root,settings),_=>new XamlObjectReader(root)};
Snapshot("constructed");
if(nameArg=="settings-mutated") {settings.RequireExplicitContentVisibility=true;settings.ValuesMustBeString=true;}
if(nameArg=="close-before"||nameArg=="dispose-twice") {Action("Close",reader.Close);Snapshot("closed-before"); if(nameArg=="dispose-twice") Action("Dispose-again",()=>((IDisposable)reader).Dispose());}
stage="read";
for(var i=0;i<128;i++) {
 bool next;
 try {next=reader.Read();Snapshot("read-"+i,next);}catch(Exception e){rows.Add(new {phase="read-"+i,error=Error(e),events=Events.Log.ToArray()});break;}
 if(i==1&&nameArg=="close-middle") {Action("Close-middle",reader.Close);Snapshot("closed-middle");}
 if(nameArg=="skip"&&reader.NodeType==XamlNodeType.StartObject){Action("Skip",reader.Skip);Snapshot("skipped");}
 if(nameArg=="subtree"&&reader.NodeType==XamlNodeType.StartObject){Action("ReadSubtree",()=> {using var sub=reader.ReadSubtree();for(int j=0;j<64;j++){bool b=sub.Read();rows.Add(new {phase="subtree-"+j,next=b,node=sub.NodeType.ToString(),value=Describe(sub.Value),type=sub.Type?.Name,member=sub.Member?.Name,sub.IsEof});if(!b)break;}});Snapshot("after-subtree");}
 if(!next) {Action("Read-again",()=>{var b=reader.Read();Snapshot("read-again",b);}); if(nameArg=="close-after") {Action("Close-after",reader.Close);Snapshot("closed-after");Action("Read-after-close",()=>{var b=reader.Read();Snapshot("read-after-close",b);});} break;}
 if(i==127) rows.Add(new {phase="BOUND",limit=128});
}
}catch(Exception e){rows.Add(new {phase=stage,error=Error(e),events=Events.Log.ToArray()});}
var asm=typeof(XamlObjectReader).Assembly;
Console.WriteLine(JsonSerializer.Serialize(new {name=nameArg,runtime=new {framework=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,os=System.Runtime.InteropServices.RuntimeInformation.OSDescription,assembly=asm.FullName,asm.Location,mvid=asm.ManifestModule.ModuleVersionId,sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(asm.Location))),loaded=AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name is "System.Xaml" or "WindowsBase" or "System.Private.CoreLib").Select(a=>new {assembly=a.FullName,a.Location,mvid=a.ManifestModule.ModuleVersionId,sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(a.Location)))}),readyToRun=Environment.GetEnvironmentVariable("COMPlus_ReadyToRun"),processors=Environment.GetEnvironmentVariable("DOTNET_PROCESSOR_COUNT")},rows}, new JsonSerializerOptions {WriteIndented=true}));
static Pair Shared(){var child=new Poco {Text="shared"};return new Pair {A=child,B=child};}
static Pair Cycle(){var p=new Pair();p.A=p;return p;}
public static class Events {public static List<string> Log {get;}=[];}
public class Poco { public string? Text {get;set;} public int Number {get;set;} }
[ContentProperty(nameof(Child))] public class ContentHost {public Poco? Child {get;set;}}
[ContentProperty(nameof(Children))] public class CollectionHost {[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)] public List<Poco> Children {get;}=[new Poco {Text="nested"}];}
public class Pair {public object? A {get;set;}public object? B {get;set;}}
public class VisibilityHost { [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)] public string Hidden {get;set;}="hidden";[DefaultValue(5)]public int Default {get;set;}=5;public int Visible {get;set;}=3;[DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]public List<string> Content {get;}=["a"]; }
public class ShouldHost {public string Text {get;set;}="x";public bool ShouldSerializeText(){Events.Log.Add("ShouldSerializeText");return false;}}
public class ThrowHost {public string Text {get {Events.Log.Add("getter");throw new InvalidOperationException("getter sentinel");}set{}}}
public class AttachedOwner {public static string GetLabel(object target)=>"unused";public static void SetLabel(object target,string value){}}
[TypeConverter(typeof(SampleConverter))]public class Convertible {public string? Text {get;set;}}
public class SampleConverter:TypeConverter {public override bool CanConvertTo(ITypeDescriptorContext? c,Type? t)=>t==typeof(string)||base.CanConvertTo(c,t);public override bool CanConvertFrom(ITypeDescriptorContext? c,Type t)=>t==typeof(string)||base.CanConvertFrom(c,t);public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type destinationType){Events.Log.Add("ConvertTo:"+destinationType.FullName);return ((Convertible)value!).Text;}}
[TypeConverter(typeof(BadConverter))]public class BadConvertible {}
public class BadConverter:SampleConverter {public override object? ConvertTo(ITypeDescriptorContext? c,CultureInfo? culture,object? value,Type destinationType)=>throw new InvalidOperationException("converter sentinel");}
public class SampleExtension:MarkupExtension {public string Text {get;set;}="extension";public override object ProvideValue(IServiceProvider serviceProvider)=>"provided";}
public class LoggedContext:XamlSchemaContext {public override XamlType GetXamlType(Type type){Events.Log.Add("GetXamlType:"+type.FullName);return base.GetXamlType(type);}}
public class DerivedReader(object? instance):XamlObjectReader(instance) {public bool Disposed=>IsDisposed;}
