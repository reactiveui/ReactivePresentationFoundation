using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text.Json;
internal static class IdentityTool
{
 public static object FileIdentity(string file) {
 using var pe = new PEReader(File.OpenRead(file)); var md=pe.GetMetadataReader();
 return new {path=Path.GetFullPath(file),bytes=new FileInfo(file).Length,sha256=Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file))),mvid=md.GetGuid(md.GetModuleDefinition().Mvid),assembly=AssemblyName.GetAssemblyName(file).FullName}; }
 public static void Run(string[] files)=>Console.WriteLine(JsonSerializer.Serialize(files.Select(FileIdentity),new JsonSerializerOptions {WriteIndented=true}));
}
