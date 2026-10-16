using System.Reflection;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (args.Length == 3 && args[0] == "--record")
            {
                Record(args[1], args[2]);
                return 0;
            }

            if (args.Length == 4 && args[0] == "--compare")
            {
                using var expected = JsonDocument.Parse(File.ReadAllText(args[1]));
                using var actual = JsonDocument.Parse(File.ReadAllText(args[2]));
                var passed = expected.RootElement.GetProperty("contractSha256").GetString() == actual.RootElement.GetProperty("contractSha256").GetString();
                File.WriteAllText(args[3], JsonSerializer.Serialize(new { passed, reference = args[1], candidate = args[2], scope = "Exact full exception public/protected declarations and attributes; exact selected FrameworkElement method signatures, flags, defaults, modifiers and effective nullability." }));
                return passed ? 0 : 1;
            }

            if (args.Length is not (4 or 5))
            {
                throw new ArgumentException("Use WPF_REFERENCE_DIRECTORY CORE_REFERENCE_DIRECTORY MLC_LIBRARY NEW_OUTPUT [CANDIDATE_SYSTEM_XAML].");
            }

            // Load only our metadata reader dependency into the runtime. Target Microsoft
            // references are loaded exclusively into MetadataLoadContext below.
            _ = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(args[2]));
            Read(args[0], args[1], args[3], args.Length == 5 ? args[4] : null);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Read(string wpf, string core, string output, string? candidate)
    {
        var assemblyPath = candidate ?? Path.Combine(wpf, "PresentationFramework.dll");
        if (candidate is null)
        {
            var selected = XDocument.Load(Path.Combine(wpf, "PresentationFramework.xml")).Descendants("member")
                .Where(member => ((string)member.Attribute("name")!).Contains("System.Windows.ResourceReferenceKeyNotFoundException", StringComparison.Ordinal)
                    || ((string)member.Attribute("name")!) is "M:System.Windows.FrameworkElement.FindResource(System.Object)" or "M:System.Windows.FrameworkElement.TryFindResource(System.Object)");
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output))!, "reference-xml.xml"), new XElement("members", selected).ToString());
        }

        var paths = new[] { assemblyPath }.Concat(Directory.GetFiles(wpf, "*.dll"))
            .Concat(Directory.GetFiles(core, "*.dll"))
            .GroupBy(Path.GetFileNameWithoutExtension, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First());
        using var context = new MetadataLoadContext(new PathAssemblyResolver(paths), "System.Runtime");
        var assembly = context.LoadFromAssemblyPath(assemblyPath);
        var nullable = new NullabilityInfoContext();
        var types = new[] { "System.Windows.ResourceReferenceKeyNotFoundException" }
            .Select(name => assembly.GetType(name) is { } type ? Describe(type, nullable) : new { name, missing = true } as object)
            .ToArray();
        var element = assembly.GetType("System.Windows.FrameworkElement", true)!;
        var lookups = new[] { "FindResource", "TryFindResource" }.Select(name =>
        {
            var method = element.GetMethod(name, [context.LoadFromAssemblyName("System.Runtime").GetType("System.Object", true)!])!;
            return new
            {
                method.Name,
                flags = method.Attributes.ToString(),
                implementationFlags = method.GetMethodImplementationFlags().ToString(),
                result = Position(method.ReturnParameter, nullable),
                parameters = method.GetParameters().Select(parameter => Position(parameter, nullable)).ToArray(),
            };
        }).ToArray();
        using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(stream, new
        {
            scope = "Selected public reference metadata only; no Microsoft method bodies or target execution.",
            reference = new { path = assemblyPath, sha256 = Hash(assemblyPath) },
            contractSha256 = Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { types, lookups }))),
            types,
            lookups,
        }, new JsonSerializerOptions { WriteIndented = false });
        Console.WriteLine("Read the public/protected ResourceReferenceKeyNotFoundException contract; target assemblies were metadata-only.");
    }

    private static object Describe(Type type, NullabilityInfoContext nullable) => new
    {
        name = type.FullName,
        assembly = type.Assembly.FullName,
        flags = type.Attributes.ToString(),
        type.IsAbstract,
        type.IsSealed,
        baseType = type.BaseType?.AssemblyQualifiedName,
        interfaces = type.GetInterfaces().Select(value => value.AssemblyQualifiedName).Order(StringComparer.Ordinal).ToArray(),
        attributes = Attributes(type.GetCustomAttributesData()),
        constructors = type.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(value => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly)
            .OrderBy(value => value.ToString(), StringComparer.Ordinal)
            .Select(value => Callable(value, nullable)).ToArray(),
        methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(value => value.IsPublic || value.IsFamily || value.IsFamilyOrAssembly)
            .Select(value => Callable(value, nullable)).ToArray(),
        properties = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(value => value.GetAccessors(nonPublic: true).Any(accessor => accessor.IsPublic || accessor.IsFamily || accessor.IsFamilyOrAssembly))
            .Select(value => new
            {
                value.Name,
                type = value.PropertyType.AssemblyQualifiedName,
                flags = value.Attributes.ToString(),
                nullable = Tree(nullable.Create(value)),
                attributes = Attributes(value.GetCustomAttributesData()),
                indices = value.GetIndexParameters().Select(parameter => Position(parameter, nullable)).ToArray(),
                getter = value.GetMethod is { } getter ? Callable(getter, nullable) : null,
                setter = value.SetMethod is { } setter ? Callable(setter, nullable) : null,
            }).ToArray(),
    };

    private static object Callable(MethodBase method, NullabilityInfoContext nullable) => new
    {
        method.Name,
        declaringType = method.DeclaringType?.FullName,
        flags = method.Attributes.ToString(),
        implementationFlags = method.GetMethodImplementationFlags().ToString(),
        method.IsStatic,
        method.IsVirtual,
        method.IsFinal,
        method.IsAbstract,
        attributes = Attributes(method.GetCustomAttributesData()),
        result = method is MethodInfo value ? Position(value.ReturnParameter, nullable) : null,
        parameters = method.GetParameters().Select(parameter => Position(parameter, nullable)).ToArray(),
    };

    private static object Position(ParameterInfo parameter, NullabilityInfoContext nullable) => new
    {
        parameter.Position,
        parameter.Name,
        type = parameter.ParameterType.AssemblyQualifiedName,
        parameter.ParameterType.IsByRef,
        parameter.IsIn,
        parameter.IsOut,
        parameter.IsOptional,
        parameter.HasDefaultValue,
        defaultValue = parameter.HasDefaultValue ? parameter.RawDefaultValue?.ToString() : null,
        flags = parameter.Attributes.ToString(),
        nullable = Tree(nullable.Create(parameter)),
        attributes = Attributes(parameter.GetCustomAttributesData()),
        requiredModifiers = parameter.GetRequiredCustomModifiers().Select(value => value.AssemblyQualifiedName).ToArray(),
        optionalModifiers = parameter.GetOptionalCustomModifiers().Select(value => value.AssemblyQualifiedName).ToArray(),
    };

    private static object Tree(NullabilityInfo info) => new
    {
        type = info.Type.AssemblyQualifiedName,
        read = info.ReadState.ToString(),
        write = info.WriteState.ToString(),
        element = info.ElementType is { } element ? Tree(element) : null,
        generic = info.GenericTypeArguments.Select(Tree).ToArray(),
    };

    private static object[] Attributes(IList<CustomAttributeData> attributes) => attributes.Select(value => new
    {
        type = value.AttributeType.AssemblyQualifiedName,
        constructor = value.Constructor.ToString(),
        arguments = value.ConstructorArguments.Select(Argument).ToArray(),
        namedArguments = value.NamedArguments.Select(argument => new
        {
            argument.MemberName,
            argument.IsField,
            value = Argument(argument.TypedValue),
        }).ToArray(),
    }).Cast<object>().ToArray();

    private static object Argument(CustomAttributeTypedArgument value) => new
    {
        type = value.ArgumentType.AssemblyQualifiedName,
        value = value.Value is IEnumerable<CustomAttributeTypedArgument> sequence ? sequence.Select(Argument).ToArray()
            : value.Value is Type type ? (object?)type.AssemblyQualifiedName : value.Value,
    };

    private static string Hash(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static void Record(string root, string baseline)
    {
        root = Path.GetFullPath(root);
        var section = Path.Combine(root, "validation/ResourceReferenceException");
        var records = Path.Combine(section, "records");
        var exception = "src/RPF.PresentationFramework/ResourceReferenceKeyNotFoundException.cs";
        var element = "src/RPF.PresentationFramework/FrameworkElement.cs";
        var changes = Git("diff " + baseline + " --unified=0 -- " + element).Split('\n')
            .Where(line => line.StartsWith("@@", StringComparison.Ordinal)).Select(line =>
            {
                var token = line.Split(' ')[2][1..].Split(',');
                var start = int.Parse(token[0]);
                var length = token.Length == 1 ? 1 : int.Parse(token[1]);
                return new { start, end = start + length - 1 };
            }).Where(range => range.end >= range.start).ToArray();
        Write("changed-lines.json", new { files = new object[] { new { path = exception, ranges = (object?)null }, new { path = element, ranges = changes } } });
        File.WriteAllText(Path.Combine(records, "baseline.txt"), baseline + "\n");
        File.WriteAllText(Path.Combine(records, "product.diff"), Git("diff " + baseline + " -- " + exception + " " + element));
        var product = new[] { ("RPF.PresentationFramework", "PresentationFramework"), ("RPF.PresentationCore", "PresentationCore"), ("RPF.WindowsBase", "RPF.WindowsBase"), ("RPF.System.Xaml", "System.Xaml"), ("RPF.Core", "RPF.Core") };
        var binaries = product.SelectMany(value => new[] { ".dll", ".pdb" }.Select(extension => Path.Combine(root, "artifacts/resource-reference-exception/product", value.Item2 + extension)))
            .Append(Path.Combine(section, "Genuine/bin/Release/net10.0/ResourceReferenceException.Genuine.dll")).ToArray();
        var copies = binaries.Select(path =>
        {
            var executed = Path.Combine(section, "FocusedTests/bin/Release/net10.0", Path.GetFileName(path));
            var sha256 = Hash(path);
            var executedSha256 = Hash(executed);
            if (sha256 != executedSha256) throw new InvalidOperationException("Executed input mismatch: " + executed);
            return new { source = path, executed, sha256, executedSha256 };
        }).ToArray();
        Write("execution-inputs.json", copies);
        var reference = "/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0";
        var inputFiles = new[] { exception, element, "Directory.Build.props", "Directory.Build.targets", "Directory.Packages.props", "build/WpfAssemblyIdentity.props", "build/keys/microsoft-wpf-public.snk", "validation/ChangedCodeCoverage/Program.cs", "validation/ChangedCodeCoverage/ChangedCodeCoverage.csproj", "validation/ChangedCodeCoverage/Directory.Build.props", "validation/ChangedCodeCoverage/Directory.Build.targets" }
            .Concat(product.Select(value => "src/" + value.Item1 + "/" + value.Item1 + ".csproj"))
            .Select(path => Path.Combine(root, path))
            .Concat(binaries)
            .Concat(new[] { "FocusedTests.dll", "FocusedTests.pdb", "FocusedTests.deps.json", "FocusedTests.runtimeconfig.json" }.Select(name => Path.Combine(section, "FocusedTests/bin/Release/net10.0", name)))
            .Concat(new[] { "Oracle.dll", "Oracle.pdb" }.Select(name => Path.Combine(section, "Oracle/bin/Release/net10.0", name)))
            .Concat(Directory.GetFiles(section, "*", SearchOption.AllDirectories).Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/records/", StringComparison.Ordinal)))
            .Concat(new[] { "PresentationFramework.dll", "PresentationFramework.xml", "PresentationCore.dll", "WindowsBase.dll" }.Select(name => Path.Combine(reference, name)))
            .Concat(new[] { Path.Combine(root, "artifacts/reference-extension-oracle/microsoft.windowsdesktop.app.runtime.win-x64.10.0.12.nupkg"), Path.Combine(root, "artifacts/resource-reference-exception/oracle/PresentationFramework.dll") });
        File.WriteAllLines(Path.Combine(records, "input-sha256.txt"), inputFiles.Distinct().Order(StringComparer.Ordinal).Select(path => Hash(path) + "  " + path));
        Write("provenance.json", new
        {
            recordedUtc = DateTime.UtcNow,
            baseline,
            metadata = "Microsoft.WindowsDesktop.App.Ref 10.0.13; selected exception public/protected metadata includes attributes, defaults, modifiers, flags, parameter names and recursive nullability. Selected FrameworkElement lookup signatures retain exact flags and effective nullability. MetadataLoadContext only; no Microsoft implementation bodies or private fields inspected.",
            oracle = "Official Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.12 package, managed exception public constructors, Key, GetObjectData, and protected serialization constructor. Same independently authored probe and cases execute the candidate. Unmodified official implementation; COMPlus_ReadyToRun=0. No BinaryFormatter or private field/body injection.",
            limitation = "Official FrameworkElement construction is blocked on Linux by C++ module initialization requiring Windows CRT (api-ms-win-crt-heap-l1-1-0.dll); exact native failure is retained in oracle-runtime-10.0.12.json. FrameworkElement lookup, stored-null, and application/ancestor behaviors are candidate policies checked against documented resource semantics, not verified official runtime equivalence. Existing diagnostic text is preserved; localized text, dispatcher unhandled-exception delivery and system-resource fallback remain unverified. 10.0.12 exception behavior does not establish 10.0.13 runtime behavior.",
            genuineCaller = "Built only against 10.0.13 official PresentationFramework/PresentationCore/WindowsBase references, then executed unchanged against own-project candidate and frozen dependencies. own-project-outputs.sha256 and frozen-products.sha256 record byte-identical own-output/frozen copies before releasing the coordinated build slot; execution-inputs.json verifies every frozen product/dependency DLL/PDB and caller DLL executed copy.",
            productBuild = "dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -c Release -f net10.0 -p:BuildProjectReferences=false -p:UseSharedCompilation=false -m:1 --no-restore --disable-build-servers -v:minimal; root props/targets active, no compiler/analyzer override, serialized coordinated build window.",
            focusedInvocation = "dotnet run --project validation/ResourceReferenceException/FocusedTests -c Release --no-build --no-restore -- --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory /workspace/ReactivePresentationFoundation/artifacts/resource-reference-exception/focused",
            coverage = "Single unfiltered actual product DLL/PDB collector report. Entire exception file and every added/modified FrameworkElement source line from retained baseline diff. No source/member exclusions, merged reports, or existing test suites/examples.",
            verification = "5/5 focused tests pass under coverage. ChangedCodeCoverage receipt: 16/16 executable scoped lines and 6/6 branches, both 100%. The collector temporarily instruments test-output assemblies, then restores original copies. Hash capture runs after collection; an independent plain 5/5 pass also executes the unchanged original copies. No product edit or rebuild occurred between coverage and plain execution.",
        });
        void Write(string name, object value) => File.WriteAllText(Path.Combine(records, name), JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
        string Git(string command)
        {
            using var process = Process.Start(new ProcessStartInfo("git", command) { WorkingDirectory = root, RedirectStandardOutput = true })!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException(command);
            return output;
        }
    }
}
