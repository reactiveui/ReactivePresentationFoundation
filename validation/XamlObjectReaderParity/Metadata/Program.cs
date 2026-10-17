using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
if(args.Length>1 && args[0]=="--report") {ReportTool.Run(args[1]); return;}
if(args.Length>1 && args[0]=="--summary") {SummaryTool.Run(args[1]); return;}
if(args.Length>0) {IdentityTool.Run(args); return;}
var reference = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
var core = "/workspace/toolchains/nuget/microsoft.netcore.app.ref/10.0.13/ref/net10.0";
var file = Path.Combine(reference, "System.Xaml.dll");
using var context = new MetadataLoadContext(new PathAssemblyResolver(Directory.GetFiles(reference,"*.dll").Concat(Directory.GetFiles(core,"*.dll"))), "System.Runtime");
var assembly = context.LoadFromAssemblyPath(file);
var type = assembly.GetType("System.Xaml.XamlObjectReader", true)!;
const BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
bool Visible(MethodBase m) => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly || m.IsFamilyAndAssembly;
object Attributes(IEnumerable<CustomAttributeData> a) => a.Select(x=>x.ToString()).ToArray();
object Parameter(ParameterInfo p) => new { p.Name, type=p.ParameterType.FullName, attributes=p.Attributes.ToString(), p.Position, p.HasDefaultValue, defaultValue=p.HasDefaultValue?p.RawDefaultValue:null, customAttributes=Attributes(p.GetCustomAttributesData()), requiredModifiers=p.GetRequiredCustomModifiers().Select(x=>x.FullName), optionalModifiers=p.GetOptionalCustomModifiers().Select(x=>x.FullName) };
object Method(MethodBase m) => new { signature=m.ToString(), attributes=m.Attributes.ToString(), implementation=m.MethodImplementationFlags.ToString(), callingConvention=m.CallingConvention.ToString(), parameters=m.GetParameters().Select(Parameter), returns=m is MethodInfo mi?Parameter(mi.ReturnParameter):null, customAttributes=Attributes(m.GetCustomAttributesData()) };
using var pe = new PEReader(File.OpenRead(file));
var md = pe.GetMetadataReader();
var result = new { source="10.0.13 canonical reference metadata only; no IL/body inspection", file, sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file))), mvid=md.GetGuid(md.GetModuleDefinition().Mvid), assembly=assembly.FullName, type=type.FullName, typeAttributes=type.Attributes.ToString(), baseType=type.BaseType?.FullName, interfaces=type.GetInterfaces().Select(x=>x.FullName), customAttributes=Attributes(type.GetCustomAttributesData()), constructors=type.GetConstructors(flags).Where(Visible).Select(Method), methods=type.GetMethods(flags).Where(Visible).Select(Method), properties=type.GetProperties(flags).Where(x=>x.GetAccessors(true).Any(Visible)).Select(x=>new {x.Name,type=x.PropertyType.FullName,attributes=x.Attributes.ToString(),getter=x.GetMethod?.ToString(),setter=x.SetMethod?.ToString(),customAttributes=Attributes(x.GetCustomAttributesData())}), fields=type.GetFields(flags).Where(x=>x.IsPublic||x.IsFamily).Select(x=>x.ToString()), events=type.GetEvents(flags).Select(x=>x.ToString()) };
Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions {WriteIndented=true}));
