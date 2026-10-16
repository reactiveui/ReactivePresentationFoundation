using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;

var json = new JsonSerializerOptions { WriteIndented = true };
if (args.Length >= 3 && args[0] == "inspect")
{
    using var context = new MetadataLoadContext(new PathAssemblyResolver(Directory.GetFiles(args[1], "*.dll").Concat(Directory.GetFiles(args[2], "*.dll"))), "System.Runtime");
    var selected = args.Length > 3 ? args.Skip(3).Select(value => { var parts = value.Split(':', 2); return (parts[0], parts[1]); }).ToArray() : new[] {
        ("WindowsBase", "System.Windows.Threading.DispatcherFrame"), ("WindowsBase", "System.Windows.Threading.Dispatcher"),
        ("System.Xaml", "System.Windows.Markup.Reference"), ("PresentationFramework", "System.Windows.FrameworkContentElement"),
        ("PresentationFramework", "System.Windows.Controls.PasswordBox") };
    foreach (var (owner, name) in selected)
    {
        var type = context.LoadFromAssemblyPath(Path.GetFullPath(Path.Combine(args[1], owner + ".dll"))).GetType(name, true)!;
        Console.WriteLine($"TYPE {type.FullName}: {type.Attributes}; base={type.BaseType}");
        Console.WriteLine("  INTERFACES " + string.Join(", ", type.GetInterfaces().Select(value => value.ToString())));
        Attributes(type.GetCustomAttributesData());
        foreach (var member in type.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
        {
            if (name.EndsWith("Dispatcher", StringComparison.Ordinal) && member.Name is not ("PushFrame" or "ExitAllFrames" or "BeginInvoke")) continue;
            if (name.EndsWith("FrameworkContentElement", StringComparison.Ordinal) && member.Name is not ("Name" or "NameProperty" or "get_Name" or "set_Name")) continue;
            if (name.EndsWith("PasswordBox", StringComparison.Ordinal) && member.Name != "OnPasswordChanged") continue;
            if (member is MethodBase method)
            {
                if (!method.IsPublic && !method.IsFamily && !method.IsFamilyOrAssembly) continue;
                Console.WriteLine($"  METHOD {method.Attributes} {(method as MethodInfo)?.ReturnType} {method.Name}({string.Join(", ", method.GetParameters().Select(p => $"{p.ParameterType} {p.Name} [{p.Attributes}]"))})");
            }
            else if (member is PropertyInfo property) Console.WriteLine($"  PROPERTY {property.PropertyType} {property.Name}");
            else if (member is FieldInfo field && (field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly)) Console.WriteLine($"  FIELD {field.Attributes} {field.FieldType} {field.Name}");
            else continue;
            Attributes(member.GetCustomAttributesData());
        }
    }
    return 0;
}

if (args.Length >= 4 && args[0] == "capture")
{
    var root = Path.GetFullPath(args[1]);
    var output = Path.GetFullPath(args[3]);
    if (Directory.Exists(output)) throw new IOException("Output must be fresh.");
    Directory.CreateDirectory(Path.Combine(output, "products"));
    var candidates = new List<object>();
    var producers = new List<object>();
    foreach (var (project, assembly) in new[] { ("RPF.Core", "RPF.Core"), ("RPF.WindowsBase", "RPF.WindowsBase"), ("RPF.WindowsBase.Facade", "WindowsBase"), ("RPF.PresentationCore", "PresentationCore"), ("RPF.PresentationFramework", "PresentationFramework"), ("RPF.System.Xaml", "System.Xaml") })
    {
        var source = Path.Combine(root, "src", project, "bin", "Release", "net10.0", assembly + ".dll");
        var frozen = Path.Combine(output, "products", assembly + ".dll");
        File.Copy(source, frozen);
        if (Hash(source) != Hash(frozen)) throw new IOException("Producer changed during copy: " + source);
        candidates.Add(new { role = "rpf", requireReferenceAssembly = false, file = Guard(frozen) });
        producers.Add(new { project, framework = "net10.0", configuration = "Release", original = Guard(source), frozen = Guard(frozen), sourceOutputLastWriteUtc = File.GetLastWriteTimeUtc(source) });
    }
    var sources = Git("ls-files", "-z", "--cached", "--others", "--exclude-standard").Split('\0', StringSplitOptions.RemoveEmptyEntries)
        .Where(path => path.StartsWith("src/", StringComparison.Ordinal) || path.StartsWith("native/", StringComparison.Ordinal) || path.StartsWith("build/", StringComparison.Ordinal) || path.StartsWith("schema/", StringComparison.Ordinal) || path.StartsWith("tools/", StringComparison.Ordinal) || path.StartsWith("Directory.", StringComparison.Ordinal) || path == "global.json")
        .Select(path => Guard(Path.Combine(root, path))).ToArray();
    var receipts = new List<object>();
    for (var i = 4; i < args.Length; i++)
    {
        var receipt = Path.Combine(output, $"build-receipt-{i - 4}-{Path.GetFileName(args[i])}");
        File.Copy(args[i], receipt);
        receipts.Add(Guard(receipt));
    }
    var provenance = Path.Combine(output, "source-provenance.json");
    Write(provenance, new { capturedUtc = DateTimeOffset.UtcNow, repository = root, commit = Git("rev-parse", "HEAD").Trim(), status = Git("status", "--porcelain=v1"), sources, producers, buildReceipts = receipts,
        limitation = "Own-project Release net10.0 outputs copied after root confirms all product builds are complete. Source fingerprints and assembly hashes identify inputs; review build logs separately for compiler/command correspondence. No behavioral parity inferred." });
    var inventory = Path.Combine(root, "docs", "wpf-control-compatibility.json");
    Write(Path.Combine(output, "core-inputs.json"), new { reference = Array.Empty<object>(), candidate = candidates, evidence = new[] { Guard(provenance), Guard(inventory) }.Concat(receipts), frameworkReferenceDirectory = Path.GetFullPath(args[2]), controlInventoryPath = inventory });
    return 0;

    string Git(params string[] arguments)
    {
        var start = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, UseShellExecute = false };
        foreach (var argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        var text = process.StandardOutput.ReadToEnd(); process.WaitForExit();
        if (process.ExitCode != 0) throw new IOException("Git provenance capture failed.");
        return text;
    }
}

if (args.Length == 3 && args[0] == "summarize")
{
    var rows = File.ReadLines(Path.Combine(args[1], "type-comparisons.jsonl")).Select(line => JsonNode.Parse(line)!).ToArray();
    var present = rows.Where(row => !row["missingType"]!.GetValue<bool>()).ToArray();
    Write(args[2], new {
        scope = "22 reference assemblies; six RPF core/facade producer assemblies; metadata-only declared rows, including accessor rows. No functional parity percentage.",
        referenceTypes = rows.Length, presentTypes = present.Length, absentTypes = rows.Length - present.Length,
        scannerLogicalOwnerMatchedPresentTypes = present.Count(row => row["assemblyOwnerMatchesOrForwarded"]!.GetValue<bool>()),
        allReferenceRows = rows.Sum(row => Count(row, "referenceDeclarationRows")),
        presentTypeReferenceRows = present.Sum(row => Count(row, "referenceDeclarationRows")),
        sdkMatchedRows = present.Sum(row => Count(row, "referenceDeclarationRows") - Count(row, "missingSdkSignatureRows")),
        strictMatchedRows = present.Sum(row => Count(row, "referenceDeclarationRows") - Count(row, "missingExactDeclarationRows")),
        missingSdkRowsOnPresentTypes = present.Sum(row => Count(row, "missingSdkSignatureRows")),
        missingStrictRowsOnPresentTypes = present.Sum(row => Count(row, "missingExactDeclarationRows")),
        assemblies = rows.GroupBy(row => row["assembly"]!.GetValue<string>()).Select(group => new {
            assembly = group.Key, referenceTypes = group.Count(), presentTypes = group.Count(row => !row["missingType"]!.GetValue<bool>()),
            referenceRows = group.Sum(row => Count(row, "referenceDeclarationRows")),
            sdkMatchedRows = group.Sum(row => Count(row, "referenceDeclarationRows") - Count(row, "missingSdkSignatureRows")),
            strictMatchedRows = group.Sum(row => Count(row, "referenceDeclarationRows") - Count(row, "missingExactDeclarationRows")),
        }),
        largestPresentTypeSdkGaps = present.OrderByDescending(row => Count(row, "missingSdkSignatureRows")).Take(20),
        largestPresentTypeStrictGaps = present.OrderByDescending(row => Count(row, "missingExactDeclarationRows")).Take(20),
        largestMissingTypes = rows.Where(row => row["missingType"]!.GetValue<bool>()).OrderByDescending(row => Count(row, "referenceDeclarationRows")).Take(20),
    });
    return 0;
}
throw new ArgumentException("Use inspect DESKTOP_REFS CORE_REFS | capture REPOSITORY CORE_REFS NEW_OUTPUT | summarize AUDIT_OUTPUT NEW_SUMMARY.");

void Attributes(IList<CustomAttributeData> attributes)
{
    foreach (var attribute in attributes) Console.WriteLine("    ATTRIBUTE " + attribute.AttributeType.FullName
        + "(" + string.Join(", ", attribute.ConstructorArguments.Select(argument => $"{argument.ArgumentType}: {argument.Value}")) + ")"
        + string.Join(", ", attribute.NamedArguments.Select(argument => $" {argument.MemberName}={argument.TypedValue.Value}")));
}
void Write(string path, object value)
{
    using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
    JsonSerializer.Serialize(stream, value, json);
}
object Guard(string path) => new { path = Path.GetFullPath(path), sha256 = Hash(path), bytes = new FileInfo(path).Length };
string Hash(string path) { using var stream = File.OpenRead(path); return Convert.ToHexStringLower(SHA256.HashData(stream)); }
int Count(JsonNode row, string property) => row[property]!.GetValue<int>();
