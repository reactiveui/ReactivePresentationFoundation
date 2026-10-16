using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
var root = Path.GetFullPath(args[0]);
var loader = new AssemblyLoadContext("genuine", true);
loader.Resolving += (_, name) => File.Exists(Path.Combine(root, name.Name + ".dll")) ? loader.LoadFromAssemblyPath(Path.Combine(root, name.Name + ".dll")) : null;
try
{
    var assembly = loader.LoadFromAssemblyPath(Path.Combine(root, "PresentationCore.dll"));
    var type = assembly.GetType("System.Windows.Markup.XmlLanguage", true)!;
    var get = type.GetMethod("GetLanguage", [typeof(string)])!;
    foreach (var tag in new[] { "", "EN-us", "und", "en_US", "zz-123" })
    {
        try { var result = get.Invoke(null, [tag]); Console.WriteLine(JsonSerializer.Serialize(new { tag, result = result?.ToString() })); }
        catch (Exception error) { Console.WriteLine(JsonSerializer.Serialize(new { tag, error = error.ToString() })); }
    }
}
catch (Exception error) { Console.WriteLine(JsonSerializer.Serialize(new { status = "blocked", scope = "Public GetLanguage only; no private inspection", actor = root, error = error.ToString() })); }
