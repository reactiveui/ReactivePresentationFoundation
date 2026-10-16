using System.Diagnostics;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Xaml;

[NotInParallel]
public sealed class Contracts
{
    [Test]
    public async Task FrozenCanonicalCallerMatchesAllTwentyFiveOriginalScenarios()
    {
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "oracle.json")));
        var caller = Assembly.Load("Oracle");
        Require(caller.ManifestModule.ModuleVersionId.ToString() == expected.RootElement.GetProperty("caller").GetProperty("mvid").GetString(), "Original frozen caller MVID");
        var run = caller.GetType("Program", true)!.GetMethod("Run", BindingFlags.NonPublic | BindingFlags.Static)!;
        var observations = new Dictionary<string, JsonNode?>();
        foreach (var row in expected.RootElement.GetProperty("rows").EnumerateObject())
        {
            JsonNode? actual;
            if (row.Name == "read-no-start")
            {
                using var process = new Process { StartInfo = new ProcessStartInfo(Environment.ProcessPath!) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false } };
                process.StartInfo.ArgumentList.Add(caller.Location);
                process.StartInfo.ArgumentList.Add(row.Name);
                process.Start();
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                var exited = process.WaitForExit(12000);
                if (!exited) { process.Kill(true); process.WaitForExit(); }
                actual = exited ? JsonNode.Parse(await stdout) : JsonSerializer.SerializeToNode(new { timeout = true, stdout = await stdout, stderr = await stderr });
            }
            else
            {
                actual = await Task.Run(() => InvokeFrozen(run, row.Name)).WaitAsync(TimeSpan.FromSeconds(8));
            }

            observations.Add(row.Name, actual);
            Require(JsonNode.DeepEquals(JsonNode.Parse(row.Value.GetRawText()), actual), "Original genuine scenario " + row.Name + "\nExpected " + row.Value.GetRawText() + "\nActual " + actual);
        }

        Require(observations.Count == 25, "All original cases retained, including bounded no-start watchdog.");
        var output = Environment.GetEnvironmentVariable("XAML_BACKGROUND_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public async Task FrozenSupplementalCallerMatchesAllTenAdditionalGenuineScenarios()
    {
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "supplement-v2.json")));
        var caller = Assembly.Load("SupplementV2");
        Require(caller.ManifestModule.ModuleVersionId.ToString() == expected.RootElement.GetProperty("caller").GetProperty("mvid").GetString(), "V2 frozen caller MVID");
        var run = caller.GetType("Cases", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
        var observations = new Dictionary<string, JsonNode?>();
        foreach (var row in expected.RootElement.GetProperty("rows").EnumerateObject())
        {
            var actual = await Task.Run(() => InvokeFrozen(run, row.Name)).WaitAsync(TimeSpan.FromSeconds(8));
            observations.Add(row.Name, actual);
            Require(JsonNode.DeepEquals(JsonNode.Parse(row.Value.GetRawText()), actual), "Supplement V2 genuine scenario " + row.Name + "\nExpected " + row.Value.GetRawText() + "\nActual " + actual);
        }

        Require(observations.Count == 10, "All ten V2 scenarios retained.");
        var output = Environment.GetEnvironmentVariable("XAML_BACKGROUND_SUPPLEMENT_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public async Task FrozenThirdCallerMatchesAllTwelveSynchronizationAndFailureScenarios()
    {
        using var expected = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "supplement-v3.json")));
        var caller = Assembly.Load("SupplementV3");
        Require(caller.ManifestModule.ModuleVersionId.ToString() == expected.RootElement.GetProperty("caller").GetProperty("mvid").GetString(), "V3 frozen caller MVID");
        var run = caller.GetType("CasesV3", true)!.GetMethod("Run", BindingFlags.Public | BindingFlags.Static)!;
        var observations = new Dictionary<string, JsonNode?>();
        foreach (var row in expected.RootElement.GetProperty("rows").EnumerateObject())
        {
            var actual = await Task.Run(() => InvokeFrozen(run, row.Name)).WaitAsync(TimeSpan.FromSeconds(8));
            observations.Add(row.Name, actual);
            Require(JsonNode.DeepEquals(JsonNode.Parse(row.Value.GetRawText()), actual), "Supplement V3 genuine scenario " + row.Name + "\nExpected " + row.Value.GetRawText() + "\nActual " + actual);
        }

        Require(observations.Count == 12, "All twelve V3 scenarios retained.");
        var output = Environment.GetEnvironmentVariable("XAML_BACKGROUND_V3_OBSERVATIONS");
        if (output is not null) File.WriteAllText(output, JsonSerializer.Serialize(observations, new JsonSerializerOptions { WriteIndented = true }));
    }

    [Test]
    public void RuntimeAssembliesMatchIndependentPrelaunchPins()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("XAML_BACKGROUND_MANIFEST") ?? throw new InvalidOperationException("Independent manifest required.")));
        var bindings = manifest.RootElement.GetProperty("bindings").EnumerateArray().ToArray();
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic))
        {
            var binding = bindings.SingleOrDefault(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            if (binding.ValueKind == JsonValueKind.Undefined) continue;
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Loaded dependency path " + assembly.Location);
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Loaded MVID " + assembly.Location);
        }

        foreach (var assembly in new[] { typeof(XamlBackgroundReader).Assembly, Assembly.Load("Oracle"), Assembly.Load("SupplementV2"), Assembly.Load("SupplementV3") })
        {
            var binding = bindings.Single(b => Path.GetFileName(b.GetProperty("runtime").GetString()) == Path.GetFileName(assembly.Location));
            Require(assembly.Location == binding.GetProperty("runtime").GetString(), "Required runtime path");
            Require(assembly.ManifestModule.ModuleVersionId.ToString() == binding.GetProperty("mvid").GetString(), "Required runtime MVID");
        }
    }

    [Test]
    public void DeclaredPublicAndProtectedContractMatchesCanonicalMetadata()
    {
        var type = typeof(XamlBackgroundReader);
        Require(type.IsPublic && !type.IsSealed && !type.IsAbstract && type.BaseType == typeof(XamlReader), "Public extensible XamlReader subtype");
        Require(type.GetInterfaces().OrderBy(t => t.FullName).SequenceEqual(new[] { typeof(IDisposable), typeof(IXamlLineInfo) }.OrderBy(t => t.FullName)), "Interfaces");
        var constructors = type.GetConstructors();
        Require(constructors.Length == 1 && constructors[0].GetParameters().Single().Name == "wrappedReader" && constructors[0].GetParameters()[0].ParameterType == typeof(XamlReader), "Single canonical constructor");
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        var methods = type.GetMethods(flags).Where(m => m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly).ToArray();
        Require(methods.Length == 14, "Fourteen declared methods");
        Require(type.GetProperties(flags).Select(p => p.Name).Order().SequenceEqual(new[] { "HasLineInfo", "IsEof", "LineNumber", "LinePosition", "Member", "Namespace", "NodeType", "SchemaContext", "Type", "Value" }), "Ten get-only properties");
        Require(type.GetProperties(flags).All(p => p.SetMethod is null), "No setters");
        Require(!type.GetFields(flags).Any(f => f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly), "No exposed fields");
        var nullable = new NullabilityInfoContext();
        foreach (var method in methods)
        {
            var lineInfo = method.Name is "get_HasLineInfo" or "get_LineNumber" or "get_LinePosition";
            Require(method.IsPublic == (method.Name != "Dispose") && method.IsFamily == (method.Name == "Dispose"), "Method visibility " + method.Name);
            Require(!method.IsStatic && !method.IsAbstract, "Instance concrete methods");
            Require(method.IsVirtual == (method.Name != "StartThread") && method.IsFinal == lineInfo, "Virtual/final flags " + method.Name);
            Require((method.Attributes & MethodAttributes.NewSlot) != 0 == lineInfo, "New-slot flags " + method.Name);
            foreach (var parameter in method.GetParameters().Append(method.ReturnParameter))
            {
                if (!parameter.ParameterType.IsValueType) Require(nullable.Create(parameter).ReadState == NullabilityState.Unknown, "Oblivious reference nullability");
            }
        }

        Require(methods.Single(m => m.Name == "Dispose").GetParameters().Single().Name == "disposing", "Dispose parameter name");
        Require(methods.Single(m => m.Name == "StartThread" && m.GetParameters().Length == 1).GetParameters()[0].Name == "threadName", "Thread name parameter");
    }

    private static JsonNode? InvokeFrozen(MethodInfo method, string name)
    {
        object Call()
        {
            try { return method.Invoke(null, new object[] { name })!; }
            catch (TargetInvocationException exception)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException!).Throw();
                throw;
            }
        }

        var safe = method.DeclaringType!.GetMethod("Safe", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;
        return JsonSerializer.SerializeToNode(safe.Invoke(null, new object[] { (Func<object>)Call }));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
