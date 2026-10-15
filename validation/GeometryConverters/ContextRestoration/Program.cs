using System.Runtime.Loader;
using System.Text.Json;
using RPF.Wpf.Compatibility;

if (args.Length != 2 || Directory.Exists(args[1])) throw new ArgumentException("Pass unchanged genuine fixture path and a new report directory.");
var fixture = Path.GetFullPath(args[0]);
var output = Path.GetFullPath(args[1]);
Directory.CreateDirectory(output);
var records = new List<object>();
var accepted = true;
var initial = AssemblyLoadContext.CurrentContextualReflectionContext;
RunCases("initial");
using (AssemblyLoadContext.Default.EnterContextualReflection())
{
    RunCases("outer-default");
    var outer = new AssemblyLoadContext("converter-restoration-sentinel", isCollectible: true);
    using (outer.EnterContextualReflection()) RunCases("nested-sentinel");
    var restored = ReferenceEquals(AssemblyLoadContext.CurrentContextualReflectionContext, AssemblyLoadContext.Default);
    records.Add(new { operation = "nested-scope-LIFO", restored });
    accepted &= restored;
    outer.Unload();
}
var initialRestored = ReferenceEquals(initial, AssemblyLoadContext.CurrentContextualReflectionContext);
accepted &= initialRestored;
File.WriteAllText(Path.Combine(output, "restoration.json"), JsonSerializer.Serialize(new { accepted, initialRestored, scope = "Synchronous public host calls only; no async/unload claims for product contexts.", records }, new JsonSerializerOptions { WriteIndented = true }));
return accepted ? 0 : 1;

void RunCases(string label)
{
    var context = AssemblyLoadContext.CurrentContextualReflectionContext;
    var previousReport = Environment.GetEnvironmentVariable("RPF_CONVERTER_REPORT_DIRECTORY");
    try
    {
        Environment.SetEnvironmentVariable("RPF_CONVERTER_REPORT_DIRECTORY", Path.Combine(output, label));
        Run("success", "TypeDescriptorFindsFunctionalConverters", null);
        Run("missing-lookup", "MissingConverterEntryPoint", typeof(MissingMethodException));
        Run("invalid-signature", "Converters", typeof(InvalidOperationException));
        var blocked = Path.Combine(output, label + "-report-path-is-file");
        File.WriteAllText(blocked, "A file deliberately blocks fixture report directory creation.");
        Environment.SetEnvironmentVariable("RPF_CONVERTER_REPORT_DIRECTORY", blocked);
        Run("entry-exception", "ObserveAcceptedTypesAndErrors", typeof(IOException));
    }
    finally { Environment.SetEnvironmentVariable("RPF_CONVERTER_REPORT_DIRECTORY", previousReport); }

    void Run(string operation, string method, Type? expectedException)
    {
        int? marker = null;
        Exception? error = null;
        try { marker = WpfCompatibilityHost.Run(fixture, "NameCompatibilityFixture.KnownSignatureGaps", method); }
        catch (Exception exception) { error = exception; }
        var restored = ReferenceEquals(context, AssemblyLoadContext.CurrentContextualReflectionContext);
        var result = expectedException is null ? error is null && marker == 31 : error?.GetType() == expectedException;
        accepted &= result && restored;
        records.Add(new { label, operation, marker, exceptionType = error?.GetType().FullName, expectedException = expectedException?.FullName, restored, result, priorContext = context?.Name });
    }
}
