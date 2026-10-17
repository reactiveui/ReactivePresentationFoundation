using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;

if (args.Length != 2 || Directory.Exists(args[1])) throw new ArgumentException("Require actual DLL and fresh output directory.");
var bytes = File.ReadAllBytes(args[0]);
using var pe = new PEReader(new MemoryStream(bytes));
var metadata = pe.GetMetadataReader();
var outer = metadata.TypeDefinitions.Single(h => metadata.GetString(metadata.GetTypeDefinition(h).Name) == "Manipulations2DExtensions");
var generic = metadata.TypeDefinitions.Single(h => metadata.GetString(metadata.GetTypeDefinition(h).Name).StartsWith("<G>$", StringComparison.Ordinal));
var value = metadata.TypeDefinitions.Single(h => metadata.GetString(metadata.GetTypeDefinition(h).Name) == "Manipulator2D");
Directory.CreateDirectory(args[1]);
Write("hidden-private-ancestor", (generic, TypeAttributes.NestedPrivate));
Write("exposed-public-ancestor", (outer, TypeAttributes.Public));
Write("public-ancestor-private-child", (outer, TypeAttributes.Public), (generic, TypeAttributes.NestedPrivate));
Write("orphan-nested-visibility", (value, TypeAttributes.NestedPublic));
Write("nested-top-level-visibility", (generic, TypeAttributes.Public));

void Write(string name, params (TypeDefinitionHandle Handle, TypeAttributes Visibility)[] edits)
{
    var mutated = bytes.ToArray();
    foreach (var edit in edits)
    {
        var offset = pe.PEHeaders.MetadataStartOffset + metadata.GetTableMetadataOffset(TableIndex.TypeDef)
            + (MetadataTokens.GetRowNumber(edit.Handle) - 1) * metadata.GetTableRowSize(TableIndex.TypeDef);
        var old = BinaryPrimitives.ReadUInt32LittleEndian(mutated.AsSpan(offset, 4));
        BinaryPrimitives.WriteUInt32LittleEndian(mutated.AsSpan(offset, 4), (old & ~(uint)TypeAttributes.VisibilityMask) | (uint)edit.Visibility);
    }
    File.WriteAllBytes(Path.Combine(args[1], name + ".dll"), mutated);
    Console.WriteLine(name);
}
