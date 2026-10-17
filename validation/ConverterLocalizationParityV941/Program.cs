using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

var candidateDir = Path.GetFullPath(args.Length > 0 ? args[0] : Assembly.GetExecutingAssembly()
    .GetCustomAttributes<AssemblyMetadataAttribute>().Single(x => x.Key == "CandidateDir").Value!);
var provenance = Path.Combine(AppContext.BaseDirectory, "Provenance");
var cultures = File.ReadAllLines(Path.Combine(provenance, "source-cultures.txt"))
    .Select(x => x[8..^4]).ToArray();
var keys = new[] { "Image_SizeOptionsAngle", "General_BadType" };
Dictionary<string, string> Read(string name, bool neutral = false) => XDocument.Parse("<root>" +
    File.ReadAllText(Path.Combine(provenance, name)) + "</root>").Root!.Elements()
    .ToDictionary(x => (string)x.Attribute(neutral ? "name" : "id")!,
        x => x.Element(neutral ? "value" : "target")!.Value);
var source = cultures.ToDictionary(x => x, x => Read($"Strings.{x}.xlf"));
source[""] = Read("Strings.resx.excerpt", true);
using var actor = new ActorContext(candidateDir);
var assembly = actor.LoadFromAssemblyPath(Path.Combine(candidateDir, "PresentationCore.dll"));
var bitmap = assembly.GetType("System.Windows.Media.Imaging.BitmapSizeOptions", true)!;
var rotation = assembly.GetType("System.Windows.Media.Imaging.Rotation", true)!;
var converter = assembly.GetType("System.Windows.Media.RequestCachePolicyConverter", true)!;
var bitmapCall = bitmap.GetMethod("FromRotation")!;
var cacheCall = converter.GetMethod("ConvertFrom", [typeof(System.ComponentModel.ITypeDescriptorContext), typeof(CultureInfo), typeof(object)])!;
var cache = Activator.CreateInstance(converter)!;
var rows = new List<object>();
int failures = 0;
var originalCulture = CultureInfo.CurrentCulture;
var originalUi = CultureInfo.CurrentUICulture;
try
{
    var cases = cultures.Select(c => (Ui: c, Expected: c)).Concat(new[] {
        ("fr-CA", "fr"), ("de-DE", "de"), ("zh-CN", "zh-Hans"), ("zh-Hans", "zh-Hans"),
        ("zh-TW", "zh-Hant"), ("zh-Hant", "zh-Hant"), ("tr-CY", "tr"), ("pt-PT", ""), ("ar-SA", "") });
    foreach (var (ui, expectedCulture) in cases)
    foreach (var formatting in new[] { "en-US", "ar-SA", "tr-TR" })
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(ui);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(formatting);
        for (int i = 0; i < keys.Length; i++)
        {
            var template = source[expectedCulture][keys[i]];
            var expected = i == 0 ? template : string.Format(CultureInfo.CurrentCulture, template, "ConvertFrom");
            Exception? error = null;
            try
            {
                if (i == 0) bitmapCall.Invoke(null, [Enum.ToObject(rotation, 99)]);
                else cacheCall.Invoke(cache, [null, CultureInfo.GetCultureInfo("ja-JP"), 42]);
            }
            catch (TargetInvocationException e) { error = e.InnerException; }
            var parameter = i == 0 ? "rotation" : "value";
            var pass = Matches(error, expected, parameter);
            if (!pass) failures++;
            rows.Add(new { ui, formatting, key = keys[i], expectedCulture, sourceTemplate = template,
                expectedMessage = expected, actualType = error?.GetType().FullName,
                actualMessage = error?.Message, actualParamName = (error as ArgumentException)?.ParamName, pass });
            // Reject a wrong-language expectation using the very same actual product exception.
            var wrong = source[expectedCulture == "de" ? "fr" : "de"][keys[i]];
            if (i == 1) wrong = string.Format(CultureInfo.CurrentCulture, wrong, "ConvertFrom");
            if (Matches(error, wrong, parameter)) throw new InvalidOperationException("Wrong-culture control accepted.");
        }
    }
    foreach (var type in new[] { bitmap, converter })
    {
        var manager = new ResourceManager(type);
        if (manager.GetString("__missing_key_v941__", CultureInfo.GetCultureInfo("de")) is not null)
            throw new InvalidOperationException("Missing-key control accepted.");
    }
}
finally { CultureInfo.CurrentCulture = originalCulture; CultureInfo.CurrentUICulture = originalUi; }
Console.WriteLine(JsonSerializer.Serialize(new { candidate = assembly.Location,
    sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(assembly.Location))),
    oracle = "dotnet/wpf v10.0.0 source excerpts; not a native all-language runtime capture",
    productLineCoverage = "N/A: resource-only additions", failures, rows }));
return failures == 0 ? 0 : 1;

static bool Matches(Exception? error, string expected, string parameter) =>
    error?.GetType() == typeof(ArgumentException) && ((ArgumentException)error).ParamName == parameter &&
    error.Message == new ArgumentException(expected, parameter).Message;

sealed class ActorContext(string directory) : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        var path = string.IsNullOrEmpty(name.CultureName)
            ? Path.Combine(directory, name.Name + ".dll")
            : Path.Combine(directory, name.CultureName, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
    public void Dispose() => Unload();
}
