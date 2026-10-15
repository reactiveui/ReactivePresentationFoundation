using System.Security.Cryptography;
using System.Text.Json;

internal static class AuditFiles
{
    internal static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    internal static string Fingerprint(object value) => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));
    internal static string[] Paths(string path) => File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length != 0 && !l.StartsWith('#')).Distinct(StringComparer.Ordinal).ToArray();
    internal static void Write(string directory, string name, object data) => File.WriteAllText(Path.Combine(directory, name), JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
    internal static void Lines<T>(string directory, string name, IEnumerable<T> values)
    {
        using var writer = File.CreateText(Path.Combine(directory, name));
        foreach (var value in values) writer.WriteLine(JsonSerializer.Serialize(value));
    }
}
internal sealed record AssemblyShape(string Path, string Sha256, long Bytes, string Name, string Version, string PublicKeyToken, List<TypeShape> Types, List<ForwarderShape> Forwarders)
{
    internal List<object> PublicDisposableMappings { get; } = [];
    internal object Input() => new { Path, Sha256, Bytes, Name, Version, PublicKeyToken };
}
internal sealed record TypeShape(string Name, string Owner, string Flags, string Visibility, bool Sealed, bool Abstract, bool Static, string BaseType, string[] Interfaces, GenericShape[] GenericParameters, List<MethodShape> Methods);
internal sealed record MethodShape(string Name, string Signature, string Flags, string Access, bool Virtual, bool Final, bool NewSlot, bool Abstract, bool Static, string ReturnType, string[] ParameterTypes, ParameterShape[] Parameters, GenericShape[] GenericParameters);
internal sealed record ParameterShape(int Sequence, string Name, string Flags, string? DefaultValue);
internal sealed record GenericShape(int Index, string Flags, string[] Constraints);
internal sealed record ForwarderShape(string Name, string Assembly, string Flags, string ImplementationKind, string? DestinationAssembly);
internal sealed record Finding(string Id, string Category, string Type, string Member, string ShapeFingerprint);
internal sealed record HierarchyResult(string Status, string BaseType, MethodShape? Method);
internal sealed record GateBaseline(int FormatVersion, string[] MatchedTypes, string[] ReferenceHashes, string[] FindingIds);
