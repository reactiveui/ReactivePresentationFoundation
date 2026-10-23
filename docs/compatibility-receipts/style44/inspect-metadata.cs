using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
foreach (var path in args)
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var reader = pe.GetMetadataReader();
    Console.WriteLine(path);
    foreach (var th in reader.TypeDefinitions)
    {
        var t = reader.GetTypeDefinition(th);
        if (reader.GetString(t.Namespace) != "System.Windows" || reader.GetString(t.Name) != "Style") continue;
        Dump(reader, "Style", t.GetCustomAttributes());
        foreach (var ph in t.GetProperties())
        {
            var p = reader.GetPropertyDefinition(ph);
            if (reader.GetString(p.Name) != "Resources") continue;
            Dump(reader, "Resources", p.GetCustomAttributes());
            var a = p.GetAccessors();
            foreach (var mh in new[] { a.Getter, a.Setter })
            {
                var m = reader.GetMethodDefinition(mh);
                var name = reader.GetString(m.Name);
                Dump(reader, name, m.GetCustomAttributes());
                foreach (var h in m.GetParameters())
                {
                    var parameter = reader.GetParameter(h);
                    Dump(reader, name + " parameter " + parameter.SequenceNumber, parameter.GetCustomAttributes());
                }
            }
        }
    }
}
static void Dump(MetadataReader reader, string label, CustomAttributeHandleCollection attributes)
{
    foreach (var ah in attributes)
    {
        var a = reader.GetCustomAttribute(ah);
        EntityHandle owner = a.Constructor.Kind == HandleKind.MemberReference
            ? reader.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent
            : reader.GetMethodDefinition((MethodDefinitionHandle)a.Constructor).GetDeclaringType();
        var name = owner.Kind == HandleKind.TypeReference
            ? reader.GetString(reader.GetTypeReference((TypeReferenceHandle)owner).Name)
            : reader.GetString(reader.GetTypeDefinition((TypeDefinitionHandle)owner).Name);
        Console.WriteLine(label + ": " + name + " " + Convert.ToHexString(reader.GetBlobBytes(a.Value)));
    }
}
