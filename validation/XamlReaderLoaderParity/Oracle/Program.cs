using System.Text.Json;
using Rpf.Xaml.ReaderLoaderParity;
Console.WriteLine(JsonSerializer.Serialize(ReaderLoaderParityCases.Run(), new JsonSerializerOptions { WriteIndented = true }));
