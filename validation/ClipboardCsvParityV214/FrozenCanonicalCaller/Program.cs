using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Text.Json;
using System.Windows;

// The command-line directory MUST contain genuine implementation assemblies, never reference assemblies.
var runtime = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    var path = Path.Combine(runtime, name.Name + ".dll");
    return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
};
var rows = new List<object>();
Observe("DataFormats.CommaSeparatedValue", CsvName);
foreach (var format in new[] { -1, 0, 1, 2, 3, 4, 5, 6, int.MinValue, int.MaxValue })
{
    Observe($"ContainsText({format})", () => Contains(format));
    Observe($"GetText({format})", () => Get(format));
    foreach (var text in new string?[] { null, "", " ", "\t\r\n", "a,b\n世界,😀" })
        Observe($"SetText({JsonSerializer.Serialize(text)},{format})", () => Set(text, format));
}
Console.WriteLine(JsonSerializer.Serialize(new { runtime, scope = "Genuine public calls; native/type initialization failures are observations, not behavioral parity passes", rows }, new JsonSerializerOptions { WriteIndented = true }));
void Observe(string call, Func<object?> action)
{
    try { rows.Add(new { call, outcome = "returned", value = action() }); }
    catch (Exception error)
    {
        var chain = new List<object>();
        for (Exception? current = error; current is not null; current = current.InnerException)
            chain.Add(new { type = current.GetType().FullName, current.Message, parameter = (current as ArgumentException)?.ParamName });
        rows.Add(new { call, outcome = "exception", chain });
    }
}
[MethodImpl(MethodImplOptions.NoInlining)] static object CsvName() => DataFormats.CommaSeparatedValue;
[MethodImpl(MethodImplOptions.NoInlining)] static object Contains(int format) => Clipboard.ContainsText((TextDataFormat)format);
[MethodImpl(MethodImplOptions.NoInlining)] static object Get(int format) => Clipboard.GetText((TextDataFormat)format);
[MethodImpl(MethodImplOptions.NoInlining)] static object? Set(string? text, int format) { Clipboard.SetText(text!, (TextDataFormat)format); return null; }
