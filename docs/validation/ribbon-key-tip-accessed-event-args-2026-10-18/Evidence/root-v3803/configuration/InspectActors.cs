using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;

Console.WriteLine("path\tbytes\tsha256\tassemblyIdentity\tmvid");
foreach (var argument in args)
{
    var path = Path.GetFullPath(argument);
    var bytes = File.ReadAllBytes(path);
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    var module = metadata.GetModuleDefinition();
    var mvid = metadata.GetGuid(module.Mvid);
    Console.WriteLine($"{path}\t{bytes.Length}\t{Convert.ToHexStringLower(SHA256.HashData(bytes))}\t{AssemblyName.GetAssemblyName(path).FullName}\t{mvid}");
}
