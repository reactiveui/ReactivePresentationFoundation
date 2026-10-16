using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using System.ComponentModel;
using System.Globalization;

var root = Path.GetFullPath(args[0]);
var family = Path.Combine(root, "validation/RepeatBehaviorValueParity");
string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
var canonical = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.dll";
var runtime = Path.Combine(root, "artifacts/resource-reference-exception/oracle/PresentationCore.dll");
var sourceBase = "https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/";
var sources = new[]
{
    new { file = "RepeatBehavior.canonical.cs", url = sourceBase + "System/Windows/Media/Animation/RepeatBehavior.cs" },
    new { file = "RepeatBehaviorConverter.canonical.cs", url = sourceBase + "System/Windows/Media/Animation/RepeatBehaviorConverter.cs" },
    new { file = "PresentationCore.Strings.resx", url = sourceBase + "Resources/Strings.resx" },
    new { file = "LICENSE.TXT", url = "https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT" },
};
File.WriteAllText(Path.Combine(family, "records/provenance.json"), JsonSerializer.Serialize(new
{
    canonicalDeclaration = new { path = canonical, sha256 = Hash(canonical), owner = "PresentationCore", version = "10.0.13", typeConverterAttributeConstructor = "System.Type", nullableContext = "Oblivious: no nullable context or parameter attributes on these declarations", referenceLayoutSize = 1, referenceLayoutMeaning = "Field-stripped ClassLayout stub; not a runtime size oracle" },
    genuinePublicAttempt = new { path = runtime, sha256 = Hash(runtime), package = "Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.12", result = "blocked", blocker = "PresentationCore mixed native module cannot initialize: api-ms-win-crt-heap-l1-1-0.dll unavailable on Linux", evidence = "genuine-public-attempt-no-r2r.txt", observedBehavior = false },
    implementationGuidance = sources.Select(s => new { s.file, s.url, sha256 = Hash(Path.Combine(family, "Guidance", s.file)), license = "MIT", revision = "dotnet/wpf v10.0.0" }),
    claims = "Exact declaration comparison uses 10.0.13 metadata. Behavior and runtime storage expectations use retained public MIT WPF v10.0.0 C# source and resource guidance; no genuine runtime behavior parity claim.",
    runtimeLayoutGuidance = "Readonly sequential double, TimeSpan, Int32 enum fields, in that order; focused runtime assertions check managed/native size 24. The reference size 1 is ignored honestly.",
}, new JsonSerializerOptions { WriteIndented = true }));
var xml = XDocument.Load("/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/PresentationCore.xml");
new XDocument(new XElement("members", xml.Descendants("member").Where(e => ((string?)e.Attribute("name"))?.Contains("System.Windows.Media.Animation.RepeatBehavior", StringComparison.Ordinal) == true))).Save(Path.Combine(family, "records/reference-xml.xml"));
File.WriteAllText(Path.Combine(family, "records/consumer-audit.json"), JsonSerializer.Serialize(new
{
    ownership = "One RepeatBehavior definition in PresentationCore/Animation and one new RepeatBehaviorConverter in the same canonical namespace/assembly. Repository-wide duplicate search found none.",
    consumers = new[]
    {
        new { path = "src/RPF.PresentationCore/Animation/Timeline.cs", sha256 = Hash(Path.Combine(root, "src/RPF.PresentationCore/Animation/Timeline.cs")), review = "Dependency property default new RepeatBehavior(1) remains count mode. Setter stores boxed public value; layout change remains internal to value storage. Timeline copies/frozen copies preserve the boxed value. No caller changes required." },
        new { path = "src/RPF.PresentationCore/Animation/Clock.cs", sha256 = Hash(Path.Combine(root, "src/RPF.PresentationCore/Animation/Clock.cs")), review = "ResolveActiveTicks uses public HasDuration/Duration, then HasCount/Count; all valid-state semantics remain compatible. Finite count zero produces zero active ticks; durations use elapsed ticks; Forever remains infinite. Clock never accesses storage or uses old randomized hash. No caller changes required." },
        new { path = "src/RPF.PresentationCore/MediaTimeline.cs", sha256 = Hash(Path.Combine(root, "src/RPF.PresentationCore/MediaTimeline.cs")), review = "Three-argument public constructor forwards RepeatBehavior to Timeline; no private layout, formatting or hashing assumptions." },
        new { path = "src/RPF.Baml/BamlKnownTypes.cs", sha256 = Hash(Path.Combine(root, "src/RPF.Baml/BamlKnownTypes.cs")), review = "Known-type names already include RepeatBehavior and RepeatBehaviorConverter. The new converter now supplies the canonical type in PresentationCore; no table edit required." },
    },
    canonicalTypedCaller = new { path = "validation/RepeatBehaviorValueParity/Genuine/Calls.cs", sourceSha256 = Hash(Path.Combine(family, "Genuine/Calls.cs")), dllSha256 = Hash(Path.Combine(family, "Genuine/bin/Release/net10.0/RepeatBehaviorValueParity.Genuine.dll")), compileAgainst = canonical, substitution = "Same unchanged canonical-compiled DLL executes against released actual actor through RunGuarded.sh; no rebuild against actor." },
    defensiveStorageCoverage = "Unsafe.BitCast generates invalid tags only to cover retained source defensive branches; these cases cannot be constructed by public API and make no genuine runtime claim.",
}, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("Provenance, public XML, ownership, typed caller and animation consumer review recorded.");
var delegatedCases = new List<object>();
foreach (var text in new string?[] { "", " ", "forever", "FOREVER", "2X", "x", "no", "2.5", "xx", "1", null })
{
    try
    {
        var result = TypeDescriptor.GetConverter(typeof(TimeSpan)).ConvertFrom(null, CultureInfo.InvariantCulture, text!);
        delegatedCases.Add(new { text, result = result?.ToString(), exception = (string?)null });
    }
    catch (Exception error)
    {
        delegatedCases.Add(new { text, result = (string?)null, exception = error.GetType().FullName });
    }
}
File.WriteAllText(Path.Combine(family, "records/bcl-delegate-observations.json"), JsonSerializer.Serialize(new { scope = "BCL TimeSpanConverter public calls only; no genuine WPF runtime observation", delegatedCases }, new JsonSerializerOptions { WriteIndented = true }));
var numericCases = new List<object>();
foreach (var text in new[] { "", "invalid", "NaN", "Infinity", "-0", "2.5 " })
{
    try
    {
        var result = TypeDescriptor.GetConverter(typeof(double)).ConvertFrom(null, CultureInfo.InvariantCulture, text);
        numericCases.Add(new { text, result = result?.ToString(), exception = (string?)null });
    }
    catch (Exception error)
    {
        numericCases.Add(new { text, result = (string?)null, exception = error.GetType().FullName });
    }
}
File.WriteAllText(Path.Combine(family, "records/bcl-numeric-observations.json"), JsonSerializer.Serialize(new { scope = "BCL DoubleConverter public calls only; no genuine WPF runtime observation", numericCases }, new JsonSerializerOptions { WriteIndented = true }));
