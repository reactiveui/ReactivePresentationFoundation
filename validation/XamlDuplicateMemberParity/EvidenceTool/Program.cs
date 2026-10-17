using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
const string Name="System.Xaml.XamlDuplicateMemberException";
const string Refs="/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var options=new JsonSerializerOptions {WriteIndented=true};
string Hash(string path)=>Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
void Save(string path,object? value){using var f=new FileStream(path,FileMode.CreateNew);JsonSerializer.Serialize(f,value,options);}
object Attr(CustomAttributeData a)=>new{Type=a.AttributeType.FullName,Constructor=a.Constructor.ToString(),Arguments=a.ConstructorArguments.Select(x=>new{Type=x.ArgumentType.FullName,Value=x.ToString()}).ToArray(),Named=a.NamedArguments.Select(x=>x.ToString()).ToArray()};
object Parameter(ParameterInfo p)=>new{p.Name,p.Position,Type=p.ParameterType.FullName,Flags=(int)p.Attributes,RequiredModifiers=p.GetRequiredCustomModifiers().Select(x=>x.FullName).ToArray(),OptionalModifiers=p.GetOptionalCustomModifiers().Select(x=>x.FullName).ToArray(),Attributes=p.GetCustomAttributesData().Select(Attr).ToArray()};
bool Visible(MethodBase m)=>m.IsPublic||m.IsFamily||m.IsFamilyOrAssembly;
object Method(MethodBase m)=>new{m.Name,Signature=m.ToString(),Flags=(int)m.Attributes,ImplFlags=(int)m.GetMethodImplementationFlags(),Parameters=m.GetParameters().Select(Parameter).ToArray(),Return=m is MethodInfo mi?Parameter(mi.ReturnParameter):null,Attributes=m.GetCustomAttributesData().Select(Attr).ToArray()};
object Contract(string path)
{
    using var context=new MetadataLoadContext(new PathAssemblyResolver(new[]{path}.Concat(Directory.GetFiles(Refs,"*.dll").Where(p=>Path.GetFileName(p)!="System.Xaml.dll")).Concat(Directory.GetFiles("/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0","*.dll"))),"System.Runtime");
    var t=context.LoadFromAssemblyPath(path).GetType(Name,true)!;
    const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
    return new{t.FullName,Base=t.BaseType!.FullName,Flags=(int)t.Attributes,Attributes=t.GetCustomAttributesData().Select(Attr).ToArray(),Constructors=t.GetConstructors(flags).Where(Visible).OrderBy(x=>x.ToString(),StringComparer.Ordinal).Select(Method).ToArray(),Methods=t.GetMethods(flags).Where(Visible).OrderBy(x=>x.ToString(),StringComparer.Ordinal).Select(Method).ToArray(),Properties=t.GetProperties(flags).Where(p=>p.GetAccessors(true).Any(Visible)).OrderBy(p=>p.Name,StringComparer.Ordinal).Select(p=>new{p.Name,Type=p.PropertyType.FullName,Flags=(int)p.Attributes,Attributes=p.GetCustomAttributesData().Select(Attr).ToArray(),Accessors=p.GetAccessors(true).Where(Visible).OrderBy(x=>x.ToString(),StringComparer.Ordinal).Select(Method).ToArray()}).ToArray(),Fields=t.GetFields(flags).Where(f=>f.IsPublic||f.IsFamily||f.IsFamilyOrAssembly).Select(f=>new{f.Name,Type=f.FieldType.FullName,Flags=(int)f.Attributes}).ToArray(),Events=t.GetEvents(flags).Where(e=>e.GetAddMethod(true) is MethodInfo m&&Visible(m)).Select(e=>e.Name).ToArray()};
}
object Raw(string path)
{
    using var pe=new PEReader(File.OpenRead(path));var r=pe.GetMetadataReader();
    var handle=r.TypeDefinitions.Single(h=>{var d=r.GetTypeDefinition(h);return r.GetString(d.Namespace)+"."+r.GetString(d.Name)==Name;});var t=r.GetTypeDefinition(handle);
    object Attributes(CustomAttributeHandleCollection handles)=>handles.Select(h=>{var a=r.GetCustomAttribute(h);return new{ConstructorToken=System.Reflection.Metadata.Ecma335.MetadataTokens.GetToken(a.Constructor),Blob=Convert.ToHexString(r.GetBlobBytes(a.Value)).ToLowerInvariant()};}).ToArray();
    bool Public(MethodDefinition m)=>(m.Attributes&MethodAttributes.MemberAccessMask) is MethodAttributes.Public or MethodAttributes.Family or MethodAttributes.FamORAssem;
    return new{TypeFlags=(int)t.Attributes,Attributes=Attributes(t.GetCustomAttributes()),Methods=t.GetMethods().Where(h=>Public(r.GetMethodDefinition(h))).Select(h=>{var m=r.GetMethodDefinition(h);return new{Name=r.GetString(m.Name),Flags=(int)m.Attributes,ImplFlags=(int)m.ImplAttributes,Signature=Convert.ToHexString(r.GetBlobBytes(m.Signature)).ToLowerInvariant(),Attributes=Attributes(m.GetCustomAttributes()),Parameters=m.GetParameters().Select(p=>{var d=r.GetParameter(p);return new{Name=r.GetString(d.Name),d.SequenceNumber,Flags=(int)d.Attributes,Attributes=Attributes(d.GetCustomAttributes())};}).ToArray()};}).ToArray(),Properties=t.GetProperties().Select(h=>{var p=r.GetPropertyDefinition(h);return new{Name=r.GetString(p.Name),Flags=(int)p.Attributes,Signature=Convert.ToHexString(r.GetBlobBytes(p.Signature)).ToLowerInvariant(),Attributes=Attributes(p.GetCustomAttributes())};}).ToArray()};
}
JsonNode Load(string path)=>JsonNode.Parse(File.ReadAllText(path))!;
string[] Compare(JsonNode expected,JsonNode actual,bool contract)
{
    if(contract)return JsonNode.DeepEquals(expected["Contract"],actual["Contract"])?Array.Empty<string>():new[]{"public-protected contract differs"};
    var errors=new List<string>();var er=expected["Rows"]!.AsArray();var ar=actual["Rows"]!.AsArray();var ids=new HashSet<string>(StringComparer.Ordinal);var expectedIds=er.Select(r=>r!["Id"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
    foreach(var row in ar){var id=row!["Id"]!.GetValue<string>();if(!ids.Add(id))errors.Add("duplicate:"+id);if(!expectedIds.Contains(id))errors.Add("extra:"+id);}
    foreach(var row in er){var id=row!["Id"]!.GetValue<string>();var found=ar.Where(r=>r!["Id"]!.GetValue<string>()==id).ToArray();if(found.Length==0)errors.Add("missing:"+id);else if(found.Length==1&&!JsonNode.DeepEquals(row,found[0]))errors.Add("row:"+id);}
    if(expected["Schema"]!.GetValue<string>()!=actual["Schema"]!.GetValue<string>())errors.Add("schema");if(actual["NativeBlocks"]!.GetValue<int>()!=0)errors.Add("native-blocks");return errors.ToArray();
}
if(args[0]=="metadata") {Save(args[2],new{Path=args[1],Sha256=Hash(args[1]),Contract=Contract(args[1]),Raw=Raw(args[1])});return;}
if(args[0]=="compare") {var failures=Compare(Load(args[1]),Load(args[2]),args[3]=="metadata");Save(args[4],new{Pass=failures.Length==0,Failures=failures});Environment.ExitCode=failures.Length==0?0:1;return;}
if(args[0]=="freeze-check") {var frozen=Load(args[1]);var failures=new List<string>();foreach(var f in frozen["Files"]!.AsArray()){var path=f!["Path"]!.GetValue<string>();if(Hash(path)!=f["Sha256"]!.GetValue<string>())failures.Add(path);}foreach(var d in frozen["Documents"]!.AsArray()){var path=d!["Path"]!.GetValue<string>();if(Hash(path)!=d["Recorded"]!.GetValue<string>())failures.Add(path);}Save(args[2],new{Pass=failures.Count==0,Failures=failures});Environment.ExitCode=failures.Count==0?0:1;return;}
if(args[0]=="controls")
{
    var baseline=Load(args[1]);var metadata=Load(args[2]);var rows=new List<object>();
    void Control(string id,JsonNode value,bool contract,Action<JsonNode> mutate,bool shouldPass=false){mutate(value);var errors=Compare(contract?metadata:baseline,value,contract);var pass=errors.Length==0;Save(Path.Combine(args[3],id+".json"),new{ExpectedPass=shouldPass,ActualPass=pass,ControlPass=pass==shouldPass,Failures=errors});rows.Add(new{Id=id,Pass=pass==shouldPass});}
    Directory.CreateDirectory(args[3]);
    Control("unchanged",baseline.DeepClone(),false,_=>{},true);
    Control("message",baseline.DeepClone(),false,n=>n["Rows"]![0]!["Result"]!["Message"]="changed");
    Control("hresult",baseline.DeepClone(),false,n=>n["Rows"]![0]!["Result"]!["HResult"]=0);
    Control("member-identity",baseline.DeepClone(),false,n=>n["Rows"]![11]!["Result"]!["MemberSame"]=false);
    Control("parent-identity",baseline.DeepClone(),false,n=>n["Rows"]![11]!["Result"]!["TypeSame"]=false);
    Control("inner",baseline.DeepClone(),false,n=>n["Rows"]![7]!["Result"]!["Inner"]!["Message"]="changed");
    Control("line",baseline.DeepClone(),false,n=>n["Rows"]![21]!["Result"]!["LineNumber"]=99);
    Control("serialization-order",baseline.DeepClone(),false,n=>{var a=n["Rows"]![25]!["Result"]!["Entries"]!.AsArray();var x=a[0]!.DeepClone();a.RemoveAt(0);a.Add(x);});
    Control("missing",baseline.DeepClone(),false,n=>n["Rows"]!.AsArray().RemoveAt(0));
    Control("extra",baseline.DeepClone(),false,n=>{var x=n["Rows"]![0]!.DeepClone();x["Id"]="extra";n["Rows"]!.AsArray().Add(x);});
    Control("duplicate",baseline.DeepClone(),false,n=>n["Rows"]!.AsArray().Add(n["Rows"]![0]!.DeepClone()));
    Control("raw-nonscope",baseline.DeepClone(),false,n=>n["RawDiagnostic"]="ignored",true);
    Control("metadata-unchanged",metadata.DeepClone(),true,_=>{},true);
    Control("metadata-missing-ctor",metadata.DeepClone(),true,n=>n["Contract"]!["Constructors"]!.AsArray().RemoveAt(0));
    Control("metadata-setter-visibility",metadata.DeepClone(),true,n=>n["Contract"]!["Properties"]![0]!["Accessors"]![1]!["Flags"]=2180);
    Control("metadata-serializable",metadata.DeepClone(),true,n=>n["Contract"]!["Flags"]=1064961);
    Control("metadata-obsolete",metadata.DeepClone(),true,n=>n["Contract"]!["Attributes"]!.AsArray().Add("Obsolete"));
    Control("metadata-nullability",metadata.DeepClone(),true,n=>n["Contract"]!["Constructors"]![1]!["Parameters"]![0]!["Attributes"]!.AsArray().Add("NullableAttribute"));
    Control("metadata-protected-serialization",metadata.DeepClone(),true,n=>n["Contract"]!["Constructors"]![1]!["Flags"]=6278);
    Control("metadata-raw-nonscope",metadata.DeepClone(),true,n=>n["Raw"]!["TypeFlags"]=0,true);
    Save(Path.Combine(args[3],"summary.json"),rows);return;
}
throw new ArgumentException("Unknown command");
