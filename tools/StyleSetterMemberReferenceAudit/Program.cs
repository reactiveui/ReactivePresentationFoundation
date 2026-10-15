using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;

if (args.Length == 0) throw new ArgumentException("Supply freshly built managed assemblies to inspect.");
var results = new List<object>();
var obsoleteCount = 0;
foreach (var argument in args)
{
    var path = Path.GetFullPath(argument);
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    var names = new MetadataNames();
    var calls = new List<object>();
    foreach (var handle in reader.MemberReferences)
    {
        var member = reader.GetMemberReference(handle);
        var method = reader.GetString(member.Name);
        if (method is not ("Add" or "get_Setters") || member.GetKind() != MemberReferenceKind.Method) continue;
        if (member.Parent.Kind is not (HandleKind.TypeReference or HandleKind.TypeDefinition)) continue;
        var owner = names.EntityName(reader, member.Parent);
        var expected = (owner, method) switch
        {
            ("System.Windows.Controls.UIElementCollection", "Add") => "Int32",
            ("System.Windows.Style" or "System.Windows.TriggerBase" or "System.Windows.Trigger" or
             "System.Windows.DataTrigger" or "System.Windows.MultiTrigger" or "System.Windows.MultiDataTrigger", "get_Setters") => "System.Windows.SetterBaseCollection",
            _ => null,
        };
        if (expected is null) continue;
        var signature = member.DecodeMethodSignature(names, (object?)null);
        var obsolete = signature.ReturnType != expected;
        if (obsolete) obsoleteCount++;
        calls.Add(new { owner, method, returns = signature.ReturnType, parameters = signature.ParameterTypes, expected, obsolete });
    }

    results.Add(new { path, sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), calls });
}

Console.WriteLine(JsonSerializer.Serialize(new
{
    passed = obsoleteCount == 0,
    obsoleteCount,
    scope = "Selected actual MemberRef declaration signatures in explicitly supplied fresh managed assemblies: integer UIElementCollection.Add and SetterBaseCollection Style/trigger getters. No PE method bodies, implementation source or target code execution. This is not a complete API audit.",
    assemblies = results,
}, new JsonSerializerOptions { WriteIndented = true }));
return obsoleteCount == 0 ? 0 : 1;
