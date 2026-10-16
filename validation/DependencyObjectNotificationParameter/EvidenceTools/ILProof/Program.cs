using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text.Json;

if (args.Length != 3)
{
    throw new ArgumentException("Use <own-before-WindowsBase.dll> <own-after-WindowsBase.dll> <new-report.json>.");
}

using var beforeStream = File.OpenRead(args[0]);
using var afterStream = File.OpenRead(args[1]);
using var beforePe = new PEReader(beforeStream);
using var afterPe = new PEReader(afterStream);
var before = beforePe.GetMetadataReader();
var after = afterPe.GetMetadataReader();
if (!new[] { "RPF.WindowsBase", "PresentationCore", "PresentationFramework" }.Contains(before.GetString(before.GetAssemblyDefinition().Name)) || before.GetString(before.GetAssemblyDefinition().Name) != after.GetString(after.GetAssemblyDefinition().Name))
{
    throw new InvalidDataException("Body comparison accepts only the own RPF.WindowsBase producer assembly.");
}

var opcodes = typeof(OpCodes).GetFields().Where(f => f.FieldType == typeof(OpCode)).Select(f => (OpCode)f.GetValue(null)!).ToDictionary(o => unchecked((ushort)o.Value));
var oldMethods = ReadMethods(beforePe, before);
var newMethods = ReadMethods(afterPe, after);
var differences = new List<object>();
var approved = new HashSet<string>(["GetValue", "ReadLocalValue", "SetValue", "SetCurrentValue", "ClearValue", "CoerceValue"]);
var approvedStrings = 0;
foreach (var pair in oldMethods)
{
    if (!newMethods.TryGetValue(pair.Key, out var candidate))
    {
        differences.Add(new { method = pair.Key, reason = "Own method header missing or changed" });
        continue;
    }

    var original = pair.Value;
    if (!original.Body.SequenceEqual(candidate.Body))
    {
        var changed = original.Body.Zip(candidate.Body).Where(p => p.First != p.Second).ToArray();
        if (original.Body.Length == candidate.Body.Length && original.Owner == "System.Windows.DependencyObject" && approved.Contains(original.Name) && changed.Length == 1 && changed[0] == ("ldstr \"dependencyProperty\"", "ldstr \"dp\""))
        {
            approvedStrings++;
        }
        else
        {
            differences.Add(new { method = pair.Key, reason = "Instruction or operand difference", original = original.Body, candidate = candidate.Body });
        }
    }
}

foreach (var added in newMethods.Keys.Except(oldMethods.Keys))
{
    differences.Add(new { method = added, reason = "Own method added" });
}

var passed = differences.Count == 0 && approvedStrings == 0 && MetadataTablesMatch(before, after);
using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write);
JsonSerializer.Serialize(output, new { passed, ownMethods = oldMethods.Count, approvedExceptionParameterStrings = approvedStrings, otherInstructionDifferences = differences, tokenHeaderTablesMatch = MetadataTablesMatch(before, after), scope = "Own RPF PE bodies in the selected producer only; decoded instructions preserve token operands and normalize user-string offsets. No execution strings may change. Parameter metadata, assembly attributes and PDB bytes are outside this body comparison." }, new JsonSerializerOptions { WriteIndented = true });
return passed ? 0 : 1;

Dictionary<string, MethodBody> ReadMethods(PEReader pe, MetadataReader reader)
{
    var methods = new Dictionary<string, MethodBody>(StringComparer.Ordinal);
    foreach (var handle in reader.MethodDefinitions)
    {
        var method = reader.GetMethodDefinition(handle);
        var owner = Name(reader, method.GetDeclaringType());
        var name = reader.GetString(method.Name);
        var key = MetadataTokens.GetToken(handle) + ":" + owner + ":" + name + ":" + Convert.ToHexString(reader.GetBlobBytes(method.Signature)) + ":" + method.Attributes + ":" + method.ImplAttributes;
        var instructions = new List<string>();
        if (method.RelativeVirtualAddress != 0)
        {
            var body = pe.GetMethodBody(method.RelativeVirtualAddress);
            instructions.Add($"header {body.MaxStack} {body.LocalVariablesInitialized} {MetadataTokens.GetToken(body.LocalSignature)}");
            instructions.AddRange(body.ExceptionRegions.Select(r => $"eh {r.Kind} {r.TryOffset} {r.TryLength} {r.HandlerOffset} {r.HandlerLength} {r.FilterOffset} {MetadataTokens.GetToken(r.CatchType)}"));
            var il = body.GetILBytes()!;
            var offset = 0;
            while (offset < il.Length)
            {
                ushort code = il[offset++];
                if (code == 0xfe)
                {
                    code = (ushort)(0xfe00 | il[offset++]);
                }

                var op = opcodes[code];
                if (op.OperandType == OperandType.InlineString)
                {
                    var value = reader.GetUserString(MetadataTokens.UserStringHandle(BitConverter.ToInt32(il, offset) & 0xffffff));
                    instructions.Add(op.Name + " " + JsonSerializer.Serialize(value));
                    offset += 4;
                }
                else
                {
                    var length = OperandLength(op.OperandType, il, offset);
                    instructions.Add(op.Name + " " + Convert.ToHexString(il.AsSpan(offset, length)));
                    offset += length;
                }
            }
        }

        methods.Add(key, new(owner, name, instructions.ToArray()));
    }

    return methods;
}

static int OperandLength(OperandType type, byte[] bytes, int offset) => type switch
{
    OperandType.InlineNone => 0,
    OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
    OperandType.InlineVar => 2,
    OperandType.InlineI or OperandType.InlineBrTarget or OperandType.InlineField or OperandType.InlineMethod or OperandType.InlineSig or OperandType.InlineTok or OperandType.InlineType or OperandType.ShortInlineR => 4,
    OperandType.InlineI8 or OperandType.InlineR => 8,
    OperandType.InlineSwitch => 4 + (4 * BitConverter.ToInt32(bytes, offset)),
    _ => throw new InvalidDataException("Unknown IL operand type: " + type),
};

static string Name(MetadataReader reader, TypeDefinitionHandle handle)
{
    var type = reader.GetTypeDefinition(handle);
    var parent = type.GetDeclaringType();
    return parent.IsNil ? reader.GetString(type.Namespace) + "." + reader.GetString(type.Name) : Name(reader, parent) + "+" + reader.GetString(type.Name);
}

static bool MetadataTablesMatch(MetadataReader before, MetadataReader after)
{
    var left = TokenHeaders(before);
    var right = TokenHeaders(after);
    return left.SequenceEqual(right);
}

static IEnumerable<string> TokenHeaders(MetadataReader reader)
{
    foreach (var h in reader.TypeDefinitions)
    {
        var t = reader.GetTypeDefinition(h);
        yield return $"td {MetadataTokens.GetToken(h)} {Name(reader, h)} {t.Attributes} {MetadataTokens.GetToken(t.BaseType)}";
    }

    foreach (var h in reader.TypeReferences)
    {
        var t = reader.GetTypeReference(h);
        yield return $"tr {MetadataTokens.GetToken(h)} {reader.GetString(t.Namespace)} {reader.GetString(t.Name)} {MetadataTokens.GetToken(t.ResolutionScope)}";
    }

    foreach (var h in reader.MemberReferences)
    {
        var m = reader.GetMemberReference(h);
        yield return $"mr {MetadataTokens.GetToken(h)} {MetadataTokens.GetToken(m.Parent)} {reader.GetString(m.Name)} {Convert.ToHexString(reader.GetBlobBytes(m.Signature))}";
    }

    foreach (var h in reader.FieldDefinitions)
    {
        var f = reader.GetFieldDefinition(h);
        yield return $"f {MetadataTokens.GetToken(h)} {reader.GetString(f.Name)} {f.Attributes} {Convert.ToHexString(reader.GetBlobBytes(f.Signature))}";
    }

    foreach (var h in reader.AssemblyReferences)
    {
        var a = reader.GetAssemblyReference(h);
        yield return $"ar {MetadataTokens.GetToken(h)} {reader.GetString(a.Name)} {a.Version} {reader.GetString(a.Culture)} {Convert.ToHexString(reader.GetBlobBytes(a.PublicKeyOrToken))}";
    }

    for (var row = 1; row <= reader.GetTableRowCount(TableIndex.TypeSpec); row++)
    {
        var h = MetadataTokens.TypeSpecificationHandle(row);
        yield return $"ts {MetadataTokens.GetToken(h)} {Convert.ToHexString(reader.GetBlobBytes(reader.GetTypeSpecification(h).Signature))}";
    }

    for (var row = 1; row <= reader.GetTableRowCount(TableIndex.MethodSpec); row++)
    {
        var h = MetadataTokens.MethodSpecificationHandle(row);
        var m = reader.GetMethodSpecification(h);
        yield return $"ms {MetadataTokens.GetToken(h)} {MetadataTokens.GetToken(m.Method)} {Convert.ToHexString(reader.GetBlobBytes(m.Signature))}";
    }

    for (var row = 1; row <= reader.GetTableRowCount(TableIndex.StandAloneSig); row++)
    {
        var h = MetadataTokens.StandaloneSignatureHandle(row);
        yield return $"ss {MetadataTokens.GetToken(h)} {Convert.ToHexString(reader.GetBlobBytes(reader.GetStandaloneSignature(h).Signature))}";
    }
}

internal sealed record MethodBody(string Owner, string Name, string[] Body);
