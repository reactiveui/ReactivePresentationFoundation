using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mono.Cecil;

if (args.Length != 3) throw new ArgumentException("Own before/after implementation paths and canonical public reference path required.");
using var before = AssemblyDefinition.ReadAssembly(args[0]);
using var after = AssemblyDefinition.ReadAssembly(args[1]);
using var reference = AssemblyDefinition.ReadAssembly(args[2]);
if (before.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") || after.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute") || !reference.CustomAttributes.Any(a => a.AttributeType.Name == "ReferenceAssemblyAttribute")) throw new InvalidDataException("Own method bodies and canonical reference declarations only.");
var rows = new[] { "TryFindResource", "FindResource" }.Select(name =>
{
    MethodDefinition Method(AssemblyDefinition assembly) => assembly.MainModule.GetType("System.Windows.FrameworkElement").Methods.Single(m => m.IsPublic && m.Name == name && m.Parameters.Count == 1);
    var old = Method(before); var current = Method(after); var canonical = Method(reference);
    var oldBody = BodyHash(old); var newBody = BodyHash(current);
    var expected = Signature(canonical); var actual = Signature(current);
    return new { name, oldSignature = Signature(old), expected, actual, matches = JsonSerializer.Serialize(expected) == JsonSerializer.Serialize(actual), ownBeforeBodySha256 = oldBody, ownAfterBodySha256 = newBody, unchangedBody = oldBody == newBody };
}).ToArray();
var pass = rows.All(r => r.matches && r.unchangedBody);
Console.WriteLine(JsonSerializer.Serialize(new { passed = pass, scope = "Only two public FrameworkElement wrapper declarations; effective nullable states and parameter names. Own wrapper symbolic IL hashes only; no canonical bodies or private fields inspected. Audit-v2 snapshot PresentationCore predates its subsequent repair; this receipt uses current candidate binaries.", before = FileHash(args[0]), after = FileHash(args[1]), reference = FileHash(args[2]), rows }, new JsonSerializerOptions { WriteIndented = true }));
return pass ? 0 : 1;

static string FileHash(string path) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
static string BodyHash(MethodDefinition method)
{
    var text = string.Join("\n", method.Body.Instructions.Select(i => $"{i.OpCode.Code}:{i.Operand}"));
    return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
static object Signature(MethodDefinition method) => new { method.IsPublic, method.IsStatic, method.IsVirtual, returnType = method.ReturnType.FullName, returnState = State(method, method.MethodReturnType), parameters = method.Parameters.Select(p => new { p.Name, type = p.ParameterType.FullName, state = State(method, p) }).ToArray() };
static string State(MethodDefinition method, ICustomAttributeProvider slot)
{
    static byte? Flag(ICustomAttributeProvider owner, string name)
    {
        var a = owner.CustomAttributes.SingleOrDefault(a => a.AttributeType.FullName == "System.Runtime.CompilerServices." + name);
        if (a is null) return null;
        var value = a.ConstructorArguments[0].Value;
        return value is byte flag ? flag : (byte)((CustomAttributeArgument[])value)[0].Value;
    }
    var state = Flag(slot, "NullableAttribute") ?? Flag(method, "NullableContextAttribute") ?? Flag(method.DeclaringType, "NullableContextAttribute") ?? (byte)0;
    return state switch { 0 => "Unknown", 1 => "NotNull", 2 => "Nullable", _ => throw new InvalidDataException("Unknown nullable flag") };
}
