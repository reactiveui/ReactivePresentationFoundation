using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xaml;

namespace XamlXmlWriterParityV145;
public static partial class Program
{
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, IncludeFields = true };
    static readonly string Root = "/workspace/ReactivePresentationFoundation/validation/XamlXmlWriterParity/SupplementV145/Caller";
    static object Attr(CustomAttributeData a) => new { Type = a.AttributeType.FullName, Constructor = a.Constructor.ToString(), Arguments = a.ConstructorArguments.Select(Arg).ToArray(), Named = a.NamedArguments.Select(n => new { n.MemberName, n.IsField, Value = Arg(n.TypedValue) }).ToArray() };
    static object Arg(CustomAttributeTypedArgument a) => new { Type = a.ArgumentType.FullName, Value = a.Value is IList<CustomAttributeTypedArgument> list ? (object)list.Select(Arg).ToArray() : a.Value?.ToString() };
    static object Parameter(ParameterInfo p) => new { p.Name, Type = p.ParameterType.ToString(), Attributes = p.Attributes.ToString(), Default = p.HasDefaultValue ? p.RawDefaultValue?.ToString() : null, CustomAttributes = p.GetCustomAttributesData().Select(Attr).ToArray() };
    static bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly;
    static object Method(MethodBase m) => new { Signature = m.ToString(), Attributes = m.Attributes.ToString(), ImplAttributes = m.GetMethodImplementationFlags().ToString(), Parameters = m.GetParameters().Select(Parameter).ToArray(), Return = m is MethodInfo mi ? Parameter(mi.ReturnParameter) : null, CustomAttributes = m.GetCustomAttributesData().Select(Attr).ToArray() };
    static object Metadata(Type t)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        return new { t.FullName, BaseType = t.BaseType?.FullName, Attributes = t.Attributes.ToString(), Interfaces = t.GetInterfaces().Select(i => i.FullName).Order().ToArray(), CustomAttributes = t.GetCustomAttributesData().Select(Attr).ToArray(), Constructors = t.GetConstructors(flags).Where(Visible).Select(Method).ToArray(), Methods = t.GetMethods(flags).Where(Visible).OrderBy(m => m.ToString(), StringComparer.Ordinal).Select(Method).ToArray(), Properties = t.GetProperties(flags).Where(p => p.GetAccessors(true).Any(Visible)).Select(p => new { p.Name, Type = p.PropertyType.ToString(), Attributes = p.Attributes.ToString(), CustomAttributes = p.GetCustomAttributesData().Select(Attr).ToArray(), Accessors = p.GetAccessors(true).Where(Visible).Select(Method).ToArray() }).ToArray(), Fields = t.GetFields(flags).Where(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly).Select(f => new { f.Name, Type = f.FieldType.ToString(), Attributes = f.Attributes.ToString(), CustomAttributes = f.GetCustomAttributesData().Select(Attr).ToArray() }).ToArray(), Events = t.GetEvents(flags).Select(e => new { e.Name, Type = e.EventHandlerType?.ToString(), CustomAttributes = e.GetCustomAttributesData().Select(Attr).ToArray() }).ToArray() };
    }
    static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
    static object Identity(Assembly a) => new { a.FullName, Path = a.Location, Sha256 = Hash(a.Location), Mvid = a.ManifestModule.ModuleVersionId, FileVersion = System.Diagnostics.FileVersionInfo.GetVersionInfo(a.Location).FileVersion, IsReference = a.GetCustomAttributesData().Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute") };
    static object Error(Exception e) => new { Type = e.GetType().FullName, e.Message, e.HResult, ParamName = (e as ArgumentException)?.ParamName, ObjectName = (e as ObjectDisposedException)?.ObjectName, LineNumber = (e as XamlException)?.LineNumber ?? (e as System.Xml.XmlException)?.LineNumber, LinePosition = (e as XamlException)?.LinePosition ?? (e as System.Xml.XmlException)?.LinePosition, StackTrace = e.StackTrace, Raw = e.ToString(), Inner = e.InnerException is null ? null : Error(e.InnerException) };
    static void Save(string path, object value) { using var file = new FileStream(path, FileMode.CreateNew); JsonSerializer.Serialize(file, value, Json); }
    public static void Main(string[] args)
    {
        if (args[0] == "metadata")
        {
            string refs = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
            var paths = Directory.GetFiles(refs, "*.dll").Concat(Directory.GetFiles("/workspace/toolchains/dotnet/packs/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0", "*.dll"));
            using var mlc = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
            var asm = mlc.LoadFromAssemblyPath(Path.Combine(refs, "System.Xaml.dll"));
            Save(args[1], new { Source = Identity(asm), Types = new[] { "System.Xaml.XamlXmlWriter", "System.Xaml.XamlWriter", "System.Xaml.XamlXmlWriterSettings", "System.Xaml.XamlXmlWriterException", "System.Xaml.IXamlLineInfoConsumer" }.Select(n => Metadata(asm.GetType(n, true)!)).ToArray() });
            return;
        }
        if (args[0] == "freeze") { Freeze(args[1]); return; }
        var xa = typeof(XamlXmlWriter).Assembly;
        if (Hash(xa.Location) != "dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48") throw new InvalidOperationException("Genuine System.Xaml runtime hash guard failed");
        if (Environment.GetEnvironmentVariable("COMPlus_ReadyToRun") != "0") throw new InvalidOperationException("COMPlus_ReadyToRun must be 0");
        var wb = System.Runtime.Loader.AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "WindowsBase.dll"));
        if (Hash(wb.Location) != "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713") throw new InvalidOperationException("Genuine WindowsBase runtime hash guard failed");
        RuntimeGuard(xa, "System.Xaml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089", "dba0b135a53a2c7381bc36ad4d714ff4ecd88713127cdb2040b9d455ec921c48", "82506485-7970-479a-9c5a-1a8506ccd7a1");
        RuntimeGuard(wb, "WindowsBase, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35", "1bbb63072d40ee2c40792b20866742fed08283ef5484b1e344c4f24c3caac713", "c64c5f1b-39c7-40ef-b42a-e9e33936d496");
        RuntimeGuard(typeof(object).Assembly, "System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e", "26304a2985357b9ee277f273667fcd9c892edae3ee6eba76f739033e95eb39b3", "473d0ad3-441b-4fee-a00f-67c03eb1e2b3");
        RuntimeGuard(typeof(System.Xml.XmlWriter).Assembly, "System.Private.Xml, Version=10.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51", "61702d155227bfd6317170cce55dcdbfea69ba129e9b173ee2cadd1f5b5cde74", "88aee87d-df85-4b76-9dff-f7af9c9416cf");
        if (System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription != ".NET 10.0.12") throw new InvalidOperationException("Genuine framework version guard failed");
        Collect(args[1]);
    }
    static void RuntimeGuard(Assembly assembly, string fullName, string sha256, string mvid)
    {
        if (assembly.FullName != fullName || Hash(assembly.Location) != sha256 || assembly.ManifestModule.ModuleVersionId.ToString() != mvid || System.Diagnostics.FileVersionInfo.GetVersionInfo(assembly.Location).FileVersion != "10.0.1226.42308" || assembly.GetCustomAttributesData().Any(x => x.AttributeType.FullName == "System.Runtime.CompilerServices.ReferenceAssemblyAttribute")) throw new InvalidOperationException("Genuine runtime full identity guard failed: " + fullName);
    }
    static void Freeze(string output)
    {
        var dll = Assembly.GetExecutingAssembly().Location;
        using var pe = new PEReader(File.OpenRead(dll));
        var entries = pe.ReadDebugDirectory().Select(d => new { d.Type, d.Stamp, d.MajorVersion, d.MinorVersion, CodeView = d.Type == DebugDirectoryEntryType.CodeView ? (object)pe.ReadCodeViewDebugDirectoryData(d) : null, Checksum = d.Type == DebugDirectoryEntryType.PdbChecksum ? (object)new { pe.ReadPdbChecksumDebugDirectoryData(d).AlgorithmName, Value = Convert.ToHexString(pe.ReadPdbChecksumDebugDirectoryData(d).Checksum.ToArray()).ToLowerInvariant() } : null }).ToArray();
        using var provider = MetadataReaderProvider.FromPortablePdbStream(File.OpenRead(Path.ChangeExtension(dll, ".pdb")));
        var pdb = provider.GetMetadataReader();
        Save(output, new { Caller = Identity(Assembly.GetExecutingAssembly()), DebugDirectory = entries, PdbId = Convert.ToHexString(pdb.DebugMetadataHeader!.Id.ToArray()).ToLowerInvariant(), Documents = pdb.Documents.Select(h => { var d = pdb.GetDocument(h); return new { Name = pdb.GetString(d.Name), HashAlgorithm = pdb.GetGuid(d.HashAlgorithm), Hash = Convert.ToHexString(pdb.GetBlobBytes(d.Hash)).ToLowerInvariant() }; }).ToArray(), Files = Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Where(p => p.EndsWith(".cs") && !p.Contains("/obj/") || p.EndsWith(".csproj") || p.EndsWith(".props") || p.EndsWith(".targets")).Concat(new[] { dll, Path.ChangeExtension(dll, ".pdb"), Path.ChangeExtension(dll, ".deps.json"), Path.ChangeExtension(dll, ".runtimeconfig.json") }).Distinct().Order().Select(p => new { Path = p, Sha256 = Hash(p) }).ToArray() });
    }
}
