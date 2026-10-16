using System.Security.Cryptography;
using System.Text.Json;
try { Console.WriteLine(FontWeightPublicMatrix.Run(args[0])); }
catch (Exception exception)
{
    Console.WriteLine(JsonSerializer.Serialize(new { status = "blocked", actor = Path.GetFullPath(args[0]), sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(args[0]))), exception = exception.ToString(), rows = Array.Empty<object>() }, new JsonSerializerOptions { WriteIndented = true }));
    Environment.ExitCode = 2;
}
