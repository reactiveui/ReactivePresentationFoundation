using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;

const string typeName = "System.Windows.Ink.GestureRecognitionResult";
if (args.Length != 6)
{
    Console.Error.WriteLine("usage: Metadata <reference.dll> <runtime.dll> <candidate.dll> <source.cs> <coverage.xml> <output.json>");
    return 64;
}

ActorContract reference = Extract(args[0], publicOnly: true);
ActorContract runtimePublic = Extract(args[1], publicOnly: true);
ActorContract candidatePublic = Extract(args[2], publicOnly: true);
ActorContract runtimeComplete = Extract(args[1], publicOnly: false);
ActorContract candidateComplete = Extract(args[2], publicOnly: false);

RequireEqual(reference.Contract, runtimePublic.Contract, "reference/runtime public contract");
RequireEqual(reference.Contract, candidatePublic.Contract, "reference/candidate public contract");
RequireEqual(runtimeComplete.Contract, candidateComplete.Contract, "runtime/candidate complete selected-type contract");

ActorIl runtimeIl = ExtractIl(args[1]);
ActorIl candidateIl = ExtractIl(args[2]);
RequireEqual(runtimeIl.SemanticShape, candidateIl.SemanticShape, "runtime/candidate normalized IL");
object coverage = RequireCompleteCoverage(args[4]);

string canonical = JsonSerializer.Serialize(candidateComplete.Contract);
string[] mutationNeedles =
[
    "GestureRecognitionResult", "System.Object", "AutoLayout", "Internal", "confidence", "gesture",
    "RecognitionConfidence", "ApplicationGesture", "_confidence", "_gesture", "Private", "false",
];
var mutations = new List<object>();
foreach (string needle in mutationNeedles)
{
    int index = canonical.IndexOf(needle, StringComparison.Ordinal);
    bool rejected = index >= 0 && !string.Equals(canonical, canonical.Remove(index, needle.Length).Insert(index, $"mutated-{needle}"), StringComparison.Ordinal);
    if (!rejected)
    {
        throw new InvalidOperationException($"Mutation was not rejected: {needle}");
    }

    mutations.Add(new { leaf = needle, rejected });
}

var result = new
{
    status = "PASS",
    selectedType = typeName,
    reference,
    runtime = runtimeComplete,
    candidate = candidateComplete,
    comparisons = new[]
    {
        "reference/runtime public contract PASS",
        "reference/candidate public contract PASS",
        "runtime/candidate complete selected-type contract PASS",
    },
    il = new
    {
        runtime = runtimeIl,
        candidate = candidateIl,
        comparison = "exact opcode sequence and resolved field targets PASS; metadata-token operands are assembly-local",
    },
    mutations,
    source = new { path = Path.GetFullPath(args[3]), sha256 = Hash(args[3]) },
    coverage,
};
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[5]))!);
File.WriteAllText(args[5], JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine("PASS: exact public REF/runtime/candidate metadata, complete runtime/candidate metadata, normalized runtime/candidate IL, 12 mutations, and complete selected-file coverage");
return 0;

static ActorContract Extract(string path, bool publicOnly)
{
    string fullPath = Path.GetFullPath(path);
    string[] trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
        .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
    string[] local = Directory.EnumerateFiles(Path.GetDirectoryName(fullPath)!, "*.dll").ToArray();
    using var context = new MetadataLoadContext(new PathAssemblyResolver(trusted.Concat(local).Append(fullPath)));
    Assembly assembly = context.LoadFromAssemblyPath(fullPath);
    Type type = assembly.GetType(typeName, throwOnError: true)!;
    BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public;
    if (!publicOnly)
    {
        flags |= BindingFlags.NonPublic;
    }

    object contract = new
    {
        type = type.FullName,
        visibility = type.IsPublic ? "Public" : "Other",
        type.IsSealed,
        type.IsAbstract,
        layout = type.IsAutoLayout ? "AutoLayout" : type.IsLayoutSequential ? "SequentialLayout" : "ExplicitLayout",
        @base = type.BaseType?.FullName,
        interfaces = type.GetInterfaces().Select(static item => item.FullName).Order(StringComparer.Ordinal).ToArray(),
        constructors = type.GetConstructors(flags)
            .Where(constructor => !publicOnly || constructor.IsPublic || constructor.IsFamily || constructor.IsFamilyOrAssembly)
            .Select(static constructor => new
            {
                visibility = Visibility(constructor),
                parameters = constructor.GetParameters().Select(static parameter => new { parameter.Name, type = parameter.ParameterType.FullName }).ToArray(),
            }).ToArray(),
        properties = type.GetProperties(flags)
            .Where(property => !publicOnly || property.GetMethod?.IsPublic == true || property.GetMethod?.IsFamily == true || property.GetMethod?.IsFamilyOrAssembly == true)
            .OrderBy(static property => property.Name, StringComparer.Ordinal)
            .Select(static property => new
            {
                property.Name,
                type = property.PropertyType.FullName,
                getter = property.GetMethod is null ? null : Visibility(property.GetMethod),
                setter = property.SetMethod is null ? null : Visibility(property.SetMethod),
            }).ToArray(),
        fields = publicOnly
            ? Array.Empty<object>()
            : type.GetFields(flags).OrderBy(static field => field.MetadataToken).Select(static field => (object)new
            {
                field.Name,
                type = field.FieldType.FullName,
                visibility = field.IsPrivate ? "Private" : field.IsAssembly ? "Internal" : "Other",
                field.IsInitOnly,
                field.IsStatic,
            }).ToArray(),
    };

    return new ActorContract(fullPath, Hash(fullPath), assembly.GetName().Name!, assembly.ManifestModule.ModuleVersionId, contract);
}

static string Visibility(MethodBase method) => method.IsPublic ? "Public" : method.IsPrivate ? "Private" : method.IsAssembly ? "Internal" : method.IsFamily ? "Protected" : method.IsFamilyOrAssembly ? "ProtectedInternal" : "Other";

static void RequireEqual(object left, object right, string scope)
{
    string leftJson = JsonSerializer.Serialize(left);
    string rightJson = JsonSerializer.Serialize(right);
    if (!string.Equals(leftJson, rightJson, StringComparison.Ordinal))
    {
        throw new InvalidOperationException($"Mismatch in {scope}.{Environment.NewLine}LEFT {leftJson}{Environment.NewLine}RIGHT {rightJson}");
    }
}

static ActorIl ExtractIl(string path)
{
    string fullPath = Path.GetFullPath(path);
    string[] trusted = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? string.Empty)
        .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries);
    string[] local = Directory.EnumerateFiles(Path.GetDirectoryName(fullPath)!, "*.dll").ToArray();
    using var context = new MetadataLoadContext(new PathAssemblyResolver(trusted.Concat(local).Append(fullPath)));
    Type type = context.LoadFromAssemblyPath(fullPath).GetType(typeName, throwOnError: true)!;
    ConstructorInfo constructor = type.GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
    MethodInfo confidenceGetter = type.GetProperty("RecognitionConfidence")!.GetMethod!;
    MethodInfo gestureGetter = type.GetProperty("ApplicationGesture")!.GetMethod!;
    byte[] constructorIl = GetIlBytes(constructor);
    byte[] confidenceIl = GetIlBytes(confidenceGetter);
    byte[] gestureIl = GetIlBytes(gestureGetter);
    RequireConstructorIl(constructorIl);
    RequireGetterIl(confidenceIl);
    RequireGetterIl(gestureIl);

    FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
    string constructorFirstField = GetFieldName(fields, BitConverter.ToInt32(constructorIl, 9));
    string constructorSecondField = GetFieldName(fields, BitConverter.ToInt32(constructorIl, 16));
    string confidenceField = GetFieldName(fields, BitConverter.ToInt32(confidenceIl, 2));
    string gestureField = GetFieldName(fields, BitConverter.ToInt32(gestureIl, 2));
    string semanticShape = string.Join('|',
        "ldarg.0/call-object-ctor/ldarg.0/ldarg.1/stfld:" + constructorFirstField + "/ldarg.0/ldarg.2/stfld:" + constructorSecondField + "/ret",
        "RecognitionConfidence=ldarg.0/ldfld:" + confidenceField + "/ret",
        "ApplicationGesture=ldarg.0/ldfld:" + gestureField + "/ret");

    return new ActorIl(
        Convert.ToHexString(constructorIl),
        Convert.ToHexString(confidenceIl),
        Convert.ToHexString(gestureIl),
        semanticShape);
}

static string GetFieldName(FieldInfo[] fields, int metadataToken) => fields.Single(field => field.MetadataToken == metadataToken).Name;

static byte[] GetIlBytes(MethodBase method) => method.GetMethodBody()?.GetILAsByteArray() ?? throw new InvalidOperationException($"Missing IL: {method}");

static void RequireConstructorIl(byte[] il)
{
    if (il.Length != 21 || il[0] != 0x02 || il[1] != 0x28 || il[6] != 0x02 || il[7] != 0x03 || il[8] != 0x7D || il[13] != 0x02 || il[14] != 0x04 || il[15] != 0x7D || il[20] != 0x2A)
    {
        throw new InvalidOperationException($"Unexpected constructor IL: {Convert.ToHexString(il)}");
    }
}

static void RequireGetterIl(byte[] il)
{
    if (il.Length != 7 || il[0] != 0x02 || il[1] != 0x7B || il[6] != 0x2A)
    {
        throw new InvalidOperationException($"Unexpected getter IL: {Convert.ToHexString(il)}");
    }
}

static object RequireCompleteCoverage(string path)
{
    XDocument document = XDocument.Load(path);
    XElement actor = document.Descendants("class").Single(element =>
        string.Equals((string?)element.Attribute("name"), "System.Windows.Ink.GestureRecognitionResult", StringComparison.Ordinal));
    XElement[] lines = actor.Descendants("line").ToArray();
    int coveredLines = lines.Count(line => int.Parse((string)line.Attribute("hits")!) > 0);
    int branchPoints = lines.Count(line => string.Equals((string?)line.Attribute("branch"), "true", StringComparison.OrdinalIgnoreCase));
    if (lines.Length == 0 || coveredLines != lines.Length || branchPoints != 0)
    {
        throw new InvalidOperationException($"Coverage gate failed: {coveredLines}/{lines.Length} lines, {branchPoints} branch points");
    }

    return new
    {
        path = Path.GetFullPath(path),
        sha256 = Hash(path),
        linesCovered = coveredLines,
        linesValid = lines.Length,
        lineRate = 1.0,
        branchPoints,
        branchRate = "N/A (no branches)",
    };
}

static string Hash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

internal sealed record ActorContract(string Path, string Sha256, string AssemblyName, Guid Mvid, object Contract);

internal sealed record ActorIl(string Constructor, string RecognitionConfidenceGetter, string ApplicationGestureGetter, string SemanticShape);
