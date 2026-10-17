using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xaml;

namespace XamlObjectWriterParityV186;
public static partial class Program
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = true };
    const string Base = "/workspace/ReactivePresentationFoundation/validation/XamlObjectWriterParity";
    const string Refs = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
    const string SX = "dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48";
    const string WB = "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713";
    const string Extensions = "265c3db543caa843d108d9cd4679908900ca5df9958e989462ae65ae18ed8b90";
    static string Hash(string p) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(p))).ToLowerInvariant();
    static object Identity(Assembly a) => new { a.FullName, Path = a.Location, Sha256 = Hash(a.Location), Mvid = a.ManifestModule.ModuleVersionId, FileVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(a.Location).FileVersion, IsReference = a.GetCustomAttributesData().Any(c => c.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute") };
    static void Save(string path, object value) { using var f = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(f, value, Json); }
    static object TypeId(Type t) => new { t.FullName, t.AssemblyQualifiedName, Assembly = t.Assembly.FullName, t.IsArray, t.IsByRef, t.IsPointer, GenericArguments = t.IsGenericType ? t.GetGenericArguments().Select(TypeId).ToArray() : Array.Empty<object>() };
    static object Arg(CustomAttributeTypedArgument a) => new { Type = TypeId(a.ArgumentType), Value = a.Value is IList<CustomAttributeTypedArgument> l ? (object)l.Select(Arg).ToArray() : a.Value is Type t ? TypeId(t) : a.Value?.ToString() };
    static object Attr(CustomAttributeData a) => new { Type = TypeId(a.AttributeType), Constructor = a.Constructor.ToString(), Arguments = a.ConstructorArguments.Select(Arg).ToArray(), Named = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, Value = Arg(n.TypedValue) }).ToArray() };
    static object Parameter(ParameterInfo p) => new { p.Name, p.Position, Type = TypeId(p.ParameterType), Flags = (int)p.Attributes, Attributes = p.Attributes.ToString(), p.IsOptional, p.HasDefaultValue, Default = p.HasDefaultValue ? new { Type = p.RawDefaultValue?.GetType().FullName, Value = p.RawDefaultValue?.ToString() } : null, RequiredModifiers = p.GetRequiredCustomModifiers().Select(TypeId).ToArray(), OptionalModifiers = p.GetOptionalCustomModifiers().Select(TypeId).ToArray(), CustomAttributes = p.GetCustomAttributesData().Select(Attr).ToArray() };
    static object Method(MethodBase m) => new { m.Name, Signature = m.ToString(), Flags = (int)m.Attributes, Attributes = m.Attributes.ToString(), ImplFlags = (int)m.GetMethodImplementationFlags(), ImplAttributes = m.GetMethodImplementationFlags().ToString(), m.CallingConvention, m.IsGenericMethod, Parameters = m.GetParameters().Select(Parameter).ToArray(), Return = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null, CustomAttributes = m.GetCustomAttributesData().Select(Attr).ToArray() };
    static bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
    static object Metadata(Type t)
    {
        const BindingFlags f = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly;
        return new { Type = TypeId(t), BaseType = t.BaseType is null ? null : TypeId(t.BaseType), Flags = (int)t.Attributes, Attributes = t.Attributes.ToString(), Interfaces = t.GetInterfaces().Select(TypeId).ToArray(), CustomAttributes = t.GetCustomAttributesData().Select(Attr).ToArray(), Constructors = t.GetConstructors(f).Where(Visible).Select(Method).ToArray(), Methods = t.GetMethods(f).Where(Visible).OrderBy(m=>m.ToString(),StringComparer.Ordinal).Select(Method).ToArray(), Properties = t.GetProperties(f).Where(p=>p.GetAccessors(true).Any(Visible)).Select(p=> new { p.Name, Type = TypeId(p.PropertyType), Flags = (int)p.Attributes, Parameters = p.GetIndexParameters().Select(Parameter).ToArray(), CustomAttributes = p.GetCustomAttributesData().Select(Attr).ToArray(), Accessors = p.GetAccessors(true).Where(Visible).Select(Method).ToArray() }).ToArray(), Events = t.GetEvents(f).Where(e=>e.GetAddMethod(true) is MethodInfo a && Visible(a)).Select(e=>new {e.Name, Type = TypeId(e.EventHandlerType!), CustomAttributes = e.GetCustomAttributesData().Select(Attr).ToArray()}).ToArray(), Fields = t.GetFields(f).Where(x=>x.IsPublic||x.IsFamily||x.IsFamilyOrAssembly).Select(x=>new { x.Name, Type=TypeId(x.FieldType), Flags=(int)x.Attributes, CustomAttributes=x.GetCustomAttributesData().Select(Attr).ToArray() }).ToArray() };
    }
    public static void Main(string[] a)
    {
        if (a[0] == "metadata") { using var mlc = new MetadataLoadContext(new PathAssemblyResolver(Directory.GetFiles(Refs,"*.dll").Concat(Directory.GetFiles("/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0","*.dll"))), "System.Runtime"); var asm = mlc.LoadFromAssemblyPath(Path.Combine(Refs,"System.Xaml.dll")); Save(a[1],new {Source=Identity(asm), Types=new[]{"System.Xaml.XamlObjectWriter","System.Xaml.XamlObjectWriterSettings","System.Xaml.IXamlObjectWriterFactory","System.Xaml.Permissions.XamlAccessLevel"}.Select(n=>Metadata(asm.GetType(n,true)!)).ToArray()}); return; }
        if(a[0]=="freeze") { Freeze(a[1]); return; }
        if(a[0]=="verify") { Verify(a[1],a[2],a[3]); return; }
        if(a[0]=="controls") { Controls(a[1],a[2]); return; }
        if(a[0]=="genuine") { Genuine(a); return; }
        throw new ArgumentException("Unknown mode");
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Genuine(string[] a)
    {
            if(Environment.GetEnvironmentVariable("COMPlus_ReadyToRun")!="0") throw new InvalidOperationException("Genuine execution requires COMPlus_ReadyToRun=0");
            var frozen = JsonNode.Parse(File.ReadAllText(a[2]))!;
            if(Hash(Assembly.GetExecutingAssembly().Location)!=frozen["Caller"]!["Sha256"]!.GetValue<string>()) throw new InvalidOperationException("Caller hash guard failed");
            var sx=typeof(XamlServices).Assembly;
            var wb=System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory,"WindowsBase.dll"));
            var extensions=System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory,"System.Windows.Extensions.dll"));
            if(Hash(extensions.Location)!=Extensions || extensions.FullName!="System.Windows.Extensions, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51") throw new InvalidOperationException("Genuine System.Windows.Extensions identity guard failed");
            if(Hash(sx.Location)!=SX || sx.FullName!="System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" || Hash(wb.Location)!=WB || wb.FullName!="WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35") throw new InvalidOperationException("Full genuine SX/WB identity guard failed");
            Collect(a[1]); return;
    }
    static void Freeze(string output)
    {
        var dll=Assembly.GetExecutingAssembly().Location;
        using var pe=new PEReader(File.OpenRead(dll));
        using var provider=MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(dll,".pdb")));
        var pdb=provider.GetMetadataReader();
        var docs=pdb.Documents.Select(h=>{var d=pdb.GetDocument(h);var p=pdb.GetString(d.Name);var recorded=Convert.ToHexString(pdb.GetBlobBytes(d.Hash)).ToLowerInvariant();return new {Path=p,Algorithm=pdb.GetGuid(d.HashAlgorithm),Recorded=recorded,Actual=Hash(p),Match=recorded==Hash(p)};}).ToArray();
        if(docs.Any(d=>!d.Match)) throw new InvalidOperationException("PDB source checksum mismatch");
        Save(output,new {Caller=Identity(Assembly.GetExecutingAssembly()), PdbSha256=Hash(Path.ChangeExtension(dll,".pdb")), PdbId=Convert.ToHexString(pdb.DebugMetadataHeader!.Id.ToArray()).ToLowerInvariant(), DebugDirectory=pe.ReadDebugDirectory().Select(d=>new {d.Type,d.Stamp,d.MajorVersion,d.MinorVersion,CodeView=d.Type==DebugDirectoryEntryType.CodeView?(object)pe.ReadCodeViewDebugDirectoryData(d):null,Checksum=d.Type==DebugDirectoryEntryType.PdbChecksum?(object)new {pe.ReadPdbChecksumDebugDirectoryData(d).AlgorithmName,Value=Convert.ToHexString(pe.ReadPdbChecksumDebugDirectoryData(d).Checksum.ToArray()).ToLowerInvariant()}:null}).ToArray(), Documents=docs, Files=Directory.GetFiles(Base,"*",SearchOption.AllDirectories).Where(p=>p.EndsWith(".cs")&&!p.Contains("/obj/")||p.EndsWith(".csproj")||p.EndsWith(".props")||p.EndsWith(".targets")).Concat(new[]{dll,Path.ChangeExtension(dll,".pdb"),Path.ChangeExtension(dll,".deps.json"),Path.ChangeExtension(dll,".runtimeconfig.json")}).Distinct().Order().Select(p=>new {Path=p,Sha256=Hash(p)}).ToArray()});
    }
}
