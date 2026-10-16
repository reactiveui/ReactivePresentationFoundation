using System.Text.Json;
using Rpf.Xaml.InvocationParity;
Console.WriteLine(JsonSerializer.Serialize(InvocationParityCases.Run(), new JsonSerializerOptions { WriteIndented = true }));
