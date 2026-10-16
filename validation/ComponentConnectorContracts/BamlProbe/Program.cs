using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using RPF.Wpf.Compatibility;

if (args is not [var fixtureArgument, var bamlArgument, var newOutput])
{
    throw new ArgumentException("Supply unchanged genuine caller, genuine BAML and a new report path.");
}

var fixture = Path.GetFullPath(fixtureArgument);
var baml = Path.GetFullPath(bamlArgument);
var before = Hash(fixture);
var marker = WpfCompatibilityHost.Run(fixture, "ComponentConnectorContracts.Calls", "Run");
var assembly = AssemblyLoadContext.All.Where(loadContext => loadContext != AssemblyLoadContext.Default)
    .SelectMany(loadContext => loadContext.Assemblies).Single(candidate => candidate.Location == fixture);
var context = AssemblyLoadContext.GetLoadContext(assembly) ?? throw new InvalidOperationException();
var rootType = assembly.GetType("ComponentConnectorContracts.BamlRoot", throwOnError: true)
    ?? throw new InvalidOperationException();
var root = Activator.CreateInstance(rootType) ?? throw new InvalidOperationException();
var loaderAssemblyPath = Path.Combine(Path.GetDirectoryName(fixture)!, "RPF.Baml.dll");
var loaderAssembly = context.LoadFromAssemblyPath(loaderAssemblyPath);
var loaderType = loaderAssembly.GetType("RPF.Baml.BamlComponentLoader", throwOnError: true)
    ?? throw new InvalidOperationException();
var loader = Activator.CreateInstance(loaderType) ?? throw new InvalidOperationException();
using var input = File.OpenRead(baml);
loaderType.GetMethod("Load", [typeof(object), typeof(Stream)])!.Invoke(loader, [root, input]);
var content = rootType.GetProperty("Content")!.GetValue(root) ?? throw new InvalidOperationException();
var children = content.GetType().GetProperty("Children")!.GetValue(content) ?? throw new InvalidOperationException();
var count = (int)children.GetType().GetProperty("Count")!.GetValue(children)!;
var text = children.GetType().GetProperty("Item")!.GetValue(children, [0]) ?? throw new InvalidOperationException();
var textValue = (string?)text.GetType().GetProperty("Text")!.GetValue(text);
var connected = rootType.GetProperty("Connected")!.GetValue(root);
var named = rootType.GetMethod("FindName")!.Invoke(root, ["ProbeText"]);
var passed = marker == 31 && count == 2 && textValue == "Genuine Microsoft compiled BAML"
    && ReferenceEquals(connected, text) && ReferenceEquals(named, text) && before == Hash(fixture);
var actors = context.Assemblies.Where(candidate => candidate.GetName().Name is "System.Xaml" or "PresentationFramework" or "PresentationCore" or "RPF.WindowsBase" or "RPF.Core" or "RPF.Baml")
    .Select(candidate => new { identity = candidate.FullName, path = candidate.Location, sha256 = Hash(candidate.Location), isDefaultContext = AssemblyLoadContext.GetLoadContext(candidate) == AssemblyLoadContext.Default }).ToArray();
using var output = new FileStream(newOutput, FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(output, new
{
    passed, marker, count, textValue,
    actualConnectionIdentity = ReferenceEquals(connected, text),
    actualNameIdentity = ReferenceEquals(named, text),
    fixture, fixtureSha256 = before, baml, bamlSha256 = Hash(baml), actors,
    framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
    scope = "Existing actual BamlComponentLoader consumes the unchanged genuine IComponentConnector implementation; no BAML/product algorithm edits or native WPF runtime claim.",
}, new JsonSerializerOptions { WriteIndented = true });
return passed ? 0 : 1;

static string Hash(string path)
{
    using var digestStream = File.OpenRead(path);
    return Convert.ToHexStringLower(SHA256.HashData(digestStream));
}
