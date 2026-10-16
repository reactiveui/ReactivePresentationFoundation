using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
var reference = Path.Combine(Environment.GetEnvironmentVariable("NUGET_PACKAGES")!, "microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0");
var core = Directory.GetDirectories(Path.Combine(Environment.GetEnvironmentVariable("DOTNET_ROOT")!, "packs/Microsoft.NETCore.App.Ref")).Where(p => Directory.Exists(Path.Combine(p,"ref/net10.0"))).OrderDescending().First() + "/ref/net10.0";
var target = Path.GetFullPath(args[0]); var output = Path.GetFullPath(args[1]);
var paths = new[] { target }.Concat(Directory.GetFiles(Path.GetDirectoryName(target)!, "*.dll")).Concat(Directory.GetFiles(reference, "*.dll")).Concat(Directory.GetFiles(core, "*.dll")).GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase).Select(g => g.First());
using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
var type = context.LoadFromAssemblyPath(target).GetType("System.Windows.ContentElement", true)!;
var nullability = new NullabilityInfoContext();
var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Where(m => m.Name is "AddHandler" or "RemoveHandler" or "RaiseEvent").OrderBy(m => m.Name).ThenBy(m => m.GetParameters().Length).Select(m => new {m.Name, flags=m.Attributes.ToString(),returnType=m.ReturnType.FullName,returnNullability=nullability.Create(m.ReturnParameter).ReadState.ToString(),parameters=m.GetParameters().Select(p=>new {p.Name,type=p.ParameterType.FullName,flags=p.Attributes.ToString(),p.HasDefaultValue,read=nullability.Create(p).ReadState.ToString(),write=nullability.Create(p).WriteState.ToString()}).ToArray()}).ToArray();
File.WriteAllText(output, JsonSerializer.Serialize(new { scope="Selected public ContentElement declarations and effective nullability only. No implementation bodies or private fields inspected. Three flag gaps for AddHandler(two arguments), RemoveHandler and RaiseEvent are expected: reference Public Final Virtual NewSlot versus candidate ordinary nonvirtual C#. No full IInputElement claim.",target,sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(target))),methods },new JsonSerializerOptions {WriteIndented=true}));
if (args.Length > 2) { var names=new[]{"M:System.Windows.ContentElement.AddHandler(System.Windows.RoutedEvent,System.Delegate)","M:System.Windows.ContentElement.AddHandler(System.Windows.RoutedEvent,System.Delegate,System.Boolean)","M:System.Windows.ContentElement.RemoveHandler(System.Windows.RoutedEvent,System.Delegate)","M:System.Windows.ContentElement.RaiseEvent(System.Windows.RoutedEventArgs)"}; var xml=XDocument.Load(Path.Combine(reference,"PresentationCore.xml")); File.WriteAllText(args[2],string.Join(Environment.NewLine,xml.Descendants("member").Where(m=>names.Contains((string?)m.Attribute("name"))).Select(m=>m.ToString()))); }
Console.WriteLine(output);
if(args.Length>3)
{
    using var expectedDocument=JsonDocument.Parse(File.ReadAllText(args[3]));using var actualDocument=JsonDocument.Parse(File.ReadAllText(output));
    var expected=expectedDocument.RootElement.GetProperty("methods").EnumerateArray().ToArray();var actual=actualDocument.RootElement.GetProperty("methods").EnumerateArray().ToArray();var gaps=new List<object>();var passed=expected.Length==4&&actual.Length==4;
    for(var index=0;index<Math.Min(expected.Length,actual.Length);index++)
    {
        var left=expected[index];var right=actual[index];var exact=left.GetRawText()==right.GetRawText();var known=left.GetProperty("Name").GetString()!="AddHandler"||left.GetProperty("parameters").GetArrayLength()==2;
        var normalizedLeft=JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(left.GetRawText())!;var normalizedRight=JsonSerializer.Deserialize<Dictionary<string,JsonElement>>(right.GetRawText())!;normalizedLeft.Remove("flags");normalizedRight.Remove("flags");
        var declarationMatches=JsonSerializer.Serialize(normalizedLeft)==JsonSerializer.Serialize(normalizedRight);var flagMatches=known?left.GetProperty("flags").GetString()=="Public, Final, Virtual, HideBySig, VtableLayoutMask"&&right.GetProperty("flags").GetString()=="Public, HideBySig":left.GetProperty("flags").GetString()==right.GetProperty("flags").GetString();
        passed &= declarationMatches&&flagMatches;
        if(known)gaps.Add(new{method=left.GetProperty("Name").GetString(),parameterCount=left.GetProperty("parameters").GetArrayLength(),expectedFlags=left.GetProperty("flags").GetString(),actualFlags=right.GetProperty("flags").GetString(),allOtherSelectedMetadataExact=declarationMatches});
        else passed &= exact;
    }
    File.WriteAllText(Path.Combine(Path.GetDirectoryName(output)!,"metadata-comparison.json"),JsonSerializer.Serialize(new{passed,scope="Selected public declarations/NRT; AddHandler(3 args) exact. Three explicit flag differences; no full ContentElement or IInputElement compatibility claim.",exactThreeArgumentAddHandler=passed,knownFlagDifferences=gaps},new JsonSerializerOptions{WriteIndented=true}));Environment.ExitCode=passed?0:1;
}
